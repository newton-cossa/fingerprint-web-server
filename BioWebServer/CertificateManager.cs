using System;
using System.IO;
using System.Net;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;

namespace BioWebServer
{
    /// <summary>
    /// TLS certificate for wss://localhost.
    ///
    /// A throw-away root CA is generated, used once to sign the localhost server certificate, and its
    /// private key is then discarded. Only the root's public certificate is placed in Trusted Root, so
    /// it can never be used to sign anything else. The server certificate itself is only valid for
    /// localhost / 127.0.0.1 / ::1 and is not a CA.
    ///
    /// Files:  %ProgramData%\BioWebServer\Certificates  (created by the installer, readable by Users)
    ///         %LocalAppData%\BioWebServer\Certificates (fallback when the app runs without the installer)
    /// </summary>
    public static class CertificateManager
    {
        private const string RootSubject = "CN=BioWebServer Local Root";
        private const string ServerSubject = "CN=localhost, O=BioWebServer";
        private const string LegacySubject = "CN=BioWebServer-Fingerprint-LocalHost"; // older builds put this in Root
        // The PFX is protected by its file ACL; the password only satisfies the PFX format.
        private const string PfxPassword = "BioWebServer";
        private const string PfxFileName = "biowebserver.pfx";
        private const string RootFileName = "biowebserver-root.cer";
        private const int ValidityYears = 5;
        private const int RenewDaysBeforeExpiry = 30;

        public static string MachineFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BioWebServer", "Certificates"); }
        }

        public static string UserFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BioWebServer", "Certificates"); }
        }

        /// <summary>Kept for callers of the old API: the machine-wide PFX path.</summary>
        public static string CertificatePath
        {
            get { return Path.Combine(MachineFolder, PfxFileName); }
        }

        /// <summary>
        /// Used by the app at startup (normally not elevated). Loads a valid certificate, creating one if
        /// needed, and makes sure its root is trusted. Never throws: returns null if TLS cannot be set up.
        /// </summary>
        public static X509Certificate2 GetServerCertificate(Action<string> log)
        {
            log = log ?? (s => { });
            try
            {
                foreach (var folder in new[] { MachineFolder, UserFolder })
                {
                    var cert = TryLoadValid(folder);
                    if (cert != null)
                    {
                        EnsureRootTrusted(cert, folder, log);
                        return cert;
                    }
                }

                // Nothing usable: create a new pair, machine-wide if we may write there, else per user.
                byte[] pfx, rootCer;
                CreateCertificates(out pfx, out rootCer);
                foreach (var folder in new[] { MachineFolder, UserFolder })
                {
                    if (TrySave(folder, pfx, rootCer, folder == MachineFolder, log))
                    {
                        var cert = TryLoadValid(folder);
                        if (cert != null)
                        {
                            log("Created TLS certificate (valid until " + cert.NotAfter.ToShortDateString() + ")");
                            EnsureRootTrusted(cert, folder, log);
                            return cert;
                        }
                    }
                }
                log("Could not store the TLS certificate");
                return null;
            }
            catch (Exception ex)
            {
                log("TLS certificate error: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Used by the installer (/generatecert, elevated): creates the machine-wide certificate if it is
        /// missing or expiring and installs its root in LocalMachine\Root. Throws on failure.
        /// </summary>
        public static X509Certificate2 EnsureCertificate()
        {
            var cert = TryLoadValid(MachineFolder);
            if (cert == null)
            {
                byte[] pfx, rootCer;
                CreateCertificates(out pfx, out rootCer);
                if (!TrySave(MachineFolder, pfx, rootCer, true, Console.WriteLine))
                    throw new IOException("Could not write the certificate to " + MachineFolder);
                cert = TryLoadValid(MachineFolder);
                if (cert == null)
                    throw new CryptographicException("The certificate that was just created could not be loaded");
            }

            using (var root = new X509Certificate2(Path.Combine(MachineFolder, RootFileName)))
            {
                InstallRoot(root, StoreLocation.LocalMachine); // throws if not elevated
            }
            return cert;
        }

        /// <summary>Removes the trusted roots and certificate files (uninstall). Best effort.</summary>
        public static void RemoveCertificate()
        {
            foreach (var location in new[] { StoreLocation.LocalMachine, StoreLocation.CurrentUser })
            {
                try
                {
                    using (var store = new X509Store(StoreName.Root, location))
                    {
                        store.Open(OpenFlags.ReadWrite);
                        foreach (var subject in new[] { RootSubject, LegacySubject })
                        {
                            foreach (var cert in store.Certificates.Find(X509FindType.FindBySubjectDistinguishedName, subject, false))
                            {
                                store.Remove(cert);
                                Console.WriteLine("Removed " + location + "\\Root certificate " + cert.Thumbprint);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Could not clean " + location + "\\Root: " + ex.Message);
                }
            }

            foreach (var folder in new[] { MachineFolder, UserFolder })
            {
                foreach (var name in new[] { PfxFileName, RootFileName })
                {
                    try
                    {
                        string path = Path.Combine(folder, name);
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                            Console.WriteLine("Deleted " + path);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Could not delete " + name + ": " + ex.Message);
                    }
                }
            }
        }

        private static X509Certificate2 TryLoadValid(string folder)
        {
            string path = Path.Combine(folder, PfxFileName);
            if (!File.Exists(path))
                return null;
            try
            {
                // UserKeySet: the key is imported into the current user's (temporary) key container, which
                // works for a non-elevated process even when the PFX was created by the installer.
                var cert = new X509Certificate2(path, PfxPassword, X509KeyStorageFlags.UserKeySet);
                bool valid = cert.HasPrivateKey
                    && cert.Subject == ServerSubject
                    && cert.NotBefore <= DateTime.Now
                    && cert.NotAfter > DateTime.Now.AddDays(RenewDaysBeforeExpiry);
                if (valid)
                    return cert;
                cert.Dispose();
            }
            catch (CryptographicException)
            {
                // unreadable / wrong password / corrupt: treat as missing
            }
            catch (UnauthorizedAccessException)
            {
            }
            return null;
        }

        private static void CreateCertificates(out byte[] serverPfx, out byte[] rootCer)
        {
            var notBefore = DateTimeOffset.UtcNow.AddDays(-1);
            var notAfter = DateTimeOffset.UtcNow.AddYears(ValidityYears);

            using (var rootKey = new RSACng(2048))
            using (var serverKey = new RSACng(2048))
            {
                var rootReq = new CertificateRequest(RootSubject, rootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                rootReq.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
                rootReq.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
                rootReq.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(rootReq.PublicKey, false));

                using (var root = rootReq.CreateSelfSigned(notBefore, notAfter.AddDays(1)))
                {
                    var serverReq = new CertificateRequest(ServerSubject, serverKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    serverReq.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
                    serverReq.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
                    serverReq.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                        new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false)); // Server Authentication
                    serverReq.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(serverReq.PublicKey, false));
                    var san = new SubjectAlternativeNameBuilder();
                    san.AddDnsName("localhost");
                    san.AddIpAddress(IPAddress.Loopback);
                    san.AddIpAddress(IPAddress.IPv6Loopback);
                    serverReq.CertificateExtensions.Add(san.Build());

                    byte[] serial = new byte[16];
                    using (var rng = RandomNumberGenerator.Create())
                        rng.GetBytes(serial);
                    serial[0] &= 0x7F; // keep it positive

                    using (var serverPublic = serverReq.Create(root, notBefore, notAfter, serial))
                    using (var server = serverPublic.CopyWithPrivateKey(serverKey))
                    {
                        serverPfx = server.Export(X509ContentType.Pfx, PfxPassword);
                    }
                    // Public part only: the root's private key goes away with rootKey.
                    rootCer = root.Export(X509ContentType.Cert);
                }
            }
        }

        private static bool TrySave(string folder, byte[] pfx, byte[] rootCer, bool machineWide, Action<string> log)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string pfxPath = Path.Combine(folder, PfxFileName);
                File.WriteAllBytes(pfxPath, pfx);
                File.WriteAllBytes(Path.Combine(folder, RootFileName), rootCer);
                if (machineWide)
                    RestrictPfxAccess(pfxPath);
                return true;
            }
            catch (Exception ex)
            {
                if (log != null)
                    log("Cannot write certificate to " + folder + ": " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// SYSTEM and Administrators: full control. Users: read, because the app runs as a normal user and
        /// must load the key. The certificate only covers localhost, so reading it cannot be used to
        /// impersonate any other site.
        /// </summary>
        private static void RestrictPfxAccess(string path)
        {
            var security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.Read, AccessControlType.Allow));
            File.SetAccessControl(path, security);
        }

        private static void EnsureRootTrusted(X509Certificate2 serverCert, string folder, Action<string> log)
        {
            if (IsTrusted(serverCert))
                return;

            string cerPath = Path.Combine(folder, RootFileName);
            if (!File.Exists(cerPath))
            {
                log("TLS root certificate file missing; browsers will not trust wss://");
                return;
            }

            using (var root = new X509Certificate2(cerPath))
            {
                try
                {
                    InstallRoot(root, StoreLocation.LocalMachine);
                    log("Installed TLS root certificate (machine)");
                    return;
                }
                catch (CryptographicException)
                {
                    // not elevated
                }

                try
                {
                    // Windows asks the user to confirm adding a root to the current user's store.
                    InstallRoot(root, StoreLocation.CurrentUser);
                    log("Installed TLS root certificate (current user)");
                }
                catch (CryptographicException ex)
                {
                    log("TLS root certificate not trusted (" + ex.Message + "); run the installer or BioWebServer.exe /generatecert as administrator");
                }
            }
        }

        private static bool IsTrusted(X509Certificate2 cert)
        {
            using (var chain = new X509Chain())
            {
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                return chain.Build(cert);
            }
        }

        private static void InstallRoot(X509Certificate2 root, StoreLocation location)
        {
            using (var store = new X509Store(StoreName.Root, location))
            {
                store.Open(OpenFlags.ReadWrite);
                foreach (var subject in new[] { RootSubject, LegacySubject })
                {
                    foreach (var old in store.Certificates.Find(X509FindType.FindBySubjectDistinguishedName, subject, false))
                    {
                        if (old.Thumbprint != root.Thumbprint)
                            store.Remove(old);
                    }
                }
                if (store.Certificates.Find(X509FindType.FindByThumbprint, root.Thumbprint, false).Count == 0)
                    store.Add(root);
            }
        }
    }
}
