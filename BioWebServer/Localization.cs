using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

namespace BioWebServer
{
    /// <summary>
    /// Portuguese / English UI text. The language is, in order: the user's choice in the Language menu
    /// (HKCU), the installer's choice (HKLM, written by setup), the Windows display language.
    /// Values are "pt" or "en".
    /// </summary>
    internal static class L
    {
        private const string RegKey = @"SOFTWARE\FGTIT\BioWebServer";
        private const string RegValue = "Language";

        public static string Lang { get; private set; }

        public static void Init()
        {
            Lang = Normalize(ReadReg(Registry.CurrentUser))
                ?? Normalize(ReadReg(Registry.LocalMachine))
                ?? (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ? "pt" : "en");
        }

        /// <summary>Switches language and remembers it for the current user.</summary>
        public static void Set(string lang)
        {
            Lang = Normalize(lang) ?? "en";
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RegKey))
                    k.SetValue(RegValue, Lang);
            }
            catch (Exception)
            {
                // not remembered; still applied for this session
            }
        }

        public static string T(string key, params object[] args)
        {
            string[] pair;
            if (!Texts.TryGetValue(key, out pair))
                return key;
            string s = Lang == "pt" ? pair[0] : pair[1];
            return args.Length == 0 ? s : String.Format(s, args);
        }

        private static string ReadReg(RegistryKey root)
        {
            try
            {
                using (var k = root.OpenSubKey(RegKey))
                    return k == null ? null : k.GetValue(RegValue) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string Normalize(string s)
        {
            if (String.IsNullOrEmpty(s)) return null;
            s = s.Trim().ToLowerInvariant();
            if (s.StartsWith("pt")) return "pt";
            if (s.StartsWith("en")) return "en";
            return null;
        }

        // key → { Portuguese, English }
        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            // menus
            { "MenuFile",          new[] { "Ficheiro", "File" } },
            { "MenuAutoRun",       new[] { "Iniciar com o Windows", "Start with Windows" } },
            { "MenuExit",          new[] { "Sair", "Exit" } },
            { "MenuDevice",        new[] { "Leitor", "Device" } },
            { "MenuReopenDevice",  new[] { "Reabrir leitor", "Reopen device" } },
            { "MenuCloseDevice",   new[] { "Fechar leitor", "Close device" } },
            { "MenuImageConfig",   new[] { "Configuração de imagem…", "Device image config…" } },
            { "MenuLanguage",      new[] { "Idioma", "Language" } },

            // status panel
            { "StatusReader",      new[] { "Leitor", "Reader" } },
            { "StatusWs",          new[] { "Porta ws {0}", "ws port {0}" } },
            { "StatusWss",         new[] { "Porta wss {0}", "wss port {0}" } },
            { "ReaderReady",       new[] { "Ligado e pronto", "Connected and ready" } },
            { "ReaderNotOpen",     new[] { "Ligado, não aberto", "Connected, not opened" } },
            { "ReaderAbsent",      new[] { "Não ligado", "Not connected" } },
            { "PortOpen",          new[] { "Aberta", "Open" } },
            { "PortClosed",        new[] { "Fechada", "Closed" } },

            // buttons and tray menu
            { "BtnWebApp",         new[] { "Abrir aplicação web", "Open web app" } },
            { "BtnRestart",        new[] { "Reiniciar", "Restart" } },
            { "BtnExit",           new[] { "Sair", "Exit" } },
            { "BtnHide",           new[] { "Ocultar", "Hide" } },
            { "TrayShow",          new[] { "Mostrar janela", "Show window" } },
            { "ConfirmExit",       new[] { "Fechar o servidor de impressões digitais?\n\nAs aplicações web deixam de conseguir usar o leitor até o voltar a abrir.",
                                           "Close the fingerprint server?\n\nWeb applications cannot use the reader until it is started again." } },
            { "TipHidden",         new[] { "O servidor continua a correr aqui. Para sair, use o menu deste ícone.",
                                           "The server keeps running here. To exit, use this icon's menu." } },
            { "TipReader",         new[] { "Leitor: {0}", "Reader: {0}" } },

            // log
            { "LogDeviceReady",    new[] { "Leitor de impressões digitais pronto.", "Fingerprint device ready." } },
            { "LogLinkFail",       new[] { "Falha na comunicação com o leitor.", "Could not link to the fingerprint device." } },
            { "LogOpenFail",       new[] { "Não foi possível abrir o leitor.", "Could not open the fingerprint device." } },
            { "LogOpenFailHint",   new[] { "Se o Windows Defender mostrar \"Acesso a memória protegida bloqueado\", autorize o BioWebServer.exe no Acesso controlado a pastas (o instalador faz isto) e reabra o leitor.", "If Windows Defender reports \"Protected memory access blocked\", allow BioWebServer.exe in Controlled folder access (setup does this) and reopen the device." } },
            { "LogDeviceClosed",   new[] { "Leitor fechado.", "Fingerprint device closed." } },
            { "LogReopenUsb",      new[] { "Mudança de USB detetada: a reabrir o leitor.", "USB change detected: reopening the reader." } },
            { "LogReopenResume",   new[] { "O computador saiu da suspensão: a reabrir o leitor.", "The computer resumed from sleep: reopening the reader." } },
            { "LogReopenClosed",   new[] { "Pedido de leitura com o leitor fechado: a reabrir o leitor.", "Reader closed when a capture was requested: reopening it." } },
            { "LogReopenIdle",     new[] { "Leitor sem uso há mais de {0} min: a reabrir antes de ler.", "Reader idle for over {0} min: reopening it before the capture." } },
            { "LogReopenWatchdog", new[] { "O leitor não respondeu em {0} s: a reabrir o leitor e a enviar tempo esgotado (8) à página.", "The reader did not respond for {0} s: reopening it and sending timeout (8) to the page." } },
            { "LogReopenRequested", new[] { "A aplicação web pediu para reabrir o leitor.", "The web app asked to reopen the reader." } },
            { "LogServerReady",    new[] { "Servidor de impressões digitais pronto.", "Fingerprint server ready." } },
            { "LogWsListening",    new[] { "WebSocket à escuta em {0}", "WebSocket listening on {0}" } },
            { "LogWssListening",   new[] { "WebSocket seguro à escuta em {0}", "Secure WebSocket listening on {0}" } },
            { "LogWsSetupFail",    new[] { "Falha na configuração do servidor WebSocket.", "WebSocket server setup failed." } },
            { "LogWsStartFail",    new[] { "Não foi possível iniciar o servidor WebSocket (porta {0} em uso?).", "WebSocket server could not start (port {0} in use?)." } },
            { "LogWsError",        new[] { "Erro no servidor WebSocket: {0}", "WebSocket server error: {0}" } },
            { "LogWssNoCert",      new[] { "WebSocket seguro (wss) desativado: sem certificado TLS.", "Secure WebSocket (wss) disabled: no TLS certificate." } },
            { "LogWssPortInUse",   new[] { "WebSocket seguro (wss) desativado: porta {0} em uso?", "Secure WebSocket (wss) disabled: port {0} in use?" } },
            { "LogWssListenFail",  new[] { "Falha ao escutar wss na porta {0}: {1}", "wss listener failed on port {0}: {1}" } },
            { "LogWssConnError",   new[] { "Erro numa ligação wss: {0}", "wss connection error: {0}" } },
            { "LogOriginsAny",     new[] { "Páginas web autorizadas: todas (sem restrição).", "Allowed web origins: any (no restriction)." } },
            { "LogOriginsList",    new[] { "Páginas web autorizadas: {0}", "Allowed web origins: {0}" } },
            { "LogRejected",       new[] { "Ligação recusada de {0}", "Rejected connection from {0}" } },
            { "LogLanguage",       new[] { "Idioma: Português", "Language: English" } },
            { "LogRestarting",     new[] { "A reiniciar…", "Restarting…" } },
            { "LogWebAppFail",     new[] { "Não foi possível abrir {0}: {1}", "Could not open {0}: {1}" } },

            // TLS certificate (CertificateManager)
            { "CertCreated",       new[] { "Certificado TLS criado (válido até {0}).", "Created TLS certificate (valid until {0})." } },
            { "CertStoreFail",     new[] { "Não foi possível guardar o certificado TLS.", "Could not store the TLS certificate." } },
            { "CertError",         new[] { "Erro no certificado TLS: {0}", "TLS certificate error: {0}" } },
            { "CertWriteFail",     new[] { "Não é possível gravar o certificado em {0}: {1}", "Cannot write certificate to {0}: {1}" } },
            { "CertRootMissing",   new[] { "Falta o ficheiro do certificado raiz TLS; os browsers não vão confiar no wss://.", "TLS root certificate file missing; browsers will not trust wss://." } },
            { "CertRootMachine",   new[] { "Certificado raiz TLS instalado (computador).", "Installed TLS root certificate (machine)." } },
            { "CertRootNotTrusted", new[] { "Certificado raiz TLS não confiável ({0}); execute o instalador ou BioWebServer.exe /generatecert como administrador.", "TLS root certificate not trusted ({0}); run the installer or BioWebServer.exe /generatecert as administrator." } },
            { "CertRootUser",      new[] { "Certificado raiz TLS instalado (utilizador atual).", "Installed TLS root certificate (current user)." } },
        };
    }
}
