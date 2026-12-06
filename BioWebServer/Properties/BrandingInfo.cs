using System.Reflection;

// Edition branding. An edition (a customised build of this server) replaces this file, Res\main.ico,
// app.ico, branding.iss and the installer images; nothing else needs to change.
[assembly: AssemblyCompany(BioWebServer.Branding.Company)]
[assembly: AssemblyProduct(BioWebServer.Branding.Product)]
[assembly: AssemblyCopyright(BioWebServer.Branding.Copyright)]

namespace BioWebServer
{
    internal static class Branding
    {
        public const string Company = "FGTIT";
        public const string Product = "Fingerprint Web Server";
        public const string Copyright = "Copyright FGTIT 2009-2016";

        /// <summary>Text at the bottom of the status window.</summary>
        public const string FooterText = "Copyright FGTIT 2009-2016 (http://www.fgtit.com)";

        /// <summary>
        /// Web pages allowed to connect (see OriginPolicy for the format). "*" keeps the original
        /// behaviour: any page may connect. Set this to your web application's origin(s) in a deployment.
        /// BioWebServer.exe.config appSetting "AllowedOrigins" overrides it without rebuilding.
        /// </summary>
        public static readonly string[] AllowedOrigins = { "*" };

        /// <summary>Web application opened by the "Open web app" button and tray item; null hides them.</summary>
        public const string WebAppUrl = null;
    }
}