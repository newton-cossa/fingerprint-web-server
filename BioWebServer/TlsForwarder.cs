using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

namespace BioWebServer
{
    /// <summary>
    /// Terminates TLS for wss:// and relays the decrypted stream to the plain ws:// listener.
    ///
    /// SuperSocket 1.6 only creates TLS sessions for the legacy "Tls"/"Ssl3"/"Default" settings, which
    /// limit the handshake to TLS 1.0 (rejected by current browsers); "Tls12" silently falls back to
    /// plain TCP. Doing TLS here with SslStream gives TLS 1.2/1.3 without touching the WebSocket code.
    /// </summary>
    public sealed class TlsForwarder : IDisposable
    {
        private const int HandshakeTimeoutMs = 10000;
        // SslProtocols.Tls13 (12288) exists from .NET Framework 4.8; SChannel ignores it where unsupported.
        private const SslProtocols Protocols = SslProtocols.Tls12 | (SslProtocols)12288;

        private readonly X509Certificate2 certificate;
        private readonly IPEndPoint listenEndPoint;
        private readonly IPEndPoint targetEndPoint;
        private readonly Action<string> log;
        private TcpListener listener;
        private volatile bool stopped;

        public TlsForwarder(X509Certificate2 certificate, IPEndPoint listenEndPoint, IPEndPoint targetEndPoint, Action<string> log)
        {
            this.certificate = certificate;
            this.listenEndPoint = listenEndPoint;
            this.targetEndPoint = targetEndPoint;
            this.log = log ?? (s => { });
        }

        /// <summary>Starts listening; returns false if the port cannot be bound.</summary>
        public bool Start()
        {
            try
            {
                listener = new TcpListener(listenEndPoint);
                listener.Start();
            }
            catch (SocketException ex)
            {
                log("wss listener failed on port " + listenEndPoint.Port + ": " + ex.Message);
                return false;
            }
            Task.Run(() => AcceptLoop());
            return true;
        }

        public void Dispose()
        {
            stopped = true;
            try { if (listener != null) listener.Stop(); } catch { }
        }

        private async Task AcceptLoop()
        {
            while (!stopped)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException) { return; }
                catch (SocketException) { if (stopped) return; continue; }

                var ignored = HandleClient(client);
            }
        }

        private async Task HandleClient(TcpClient client)
        {
            using (client)
            using (var tls = new SslStream(client.GetStream(), false))
            {
                try
                {
                    var handshake = tls.AuthenticateAsServerAsync(certificate, false, Protocols, false);
                    if (await Task.WhenAny(handshake, Task.Delay(HandshakeTimeoutMs)).ConfigureAwait(false) != handshake)
                        return; // client never completed the handshake
                    await handshake.ConfigureAwait(false);

                    using (var target = new TcpClient())
                    {
                        await target.ConnectAsync(targetEndPoint.Address, targetEndPoint.Port).ConfigureAwait(false);
                        using (var plain = target.GetStream())
                        {
                            // Relay until either side closes, then close both.
                            await Task.WhenAny(Pump(tls, plain), Pump(plain, tls)).ConfigureAwait(false);
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is SocketException || ex is AuthenticationException || ex is ObjectDisposedException)
                {
                    // client went away or failed the handshake (e.g. certificate not trusted)
                }
                catch (Exception ex)
                {
                    log("wss connection error: " + ex.Message);
                }
            }
        }

        private static async Task Pump(Stream from, Stream to)
        {
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = await from.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
            {
                await to.WriteAsync(buffer, 0, read).ConfigureAwait(false);
                await to.FlushAsync().ConfigureAwait(false);
            }
        }
    }
}
