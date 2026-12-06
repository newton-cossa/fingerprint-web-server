using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;

namespace BioWebServer
{
    /// <summary>
    /// Decides which web pages may use the server, by the Origin header browsers send with every
    /// WebSocket connection. Without it, any site open in the user's browser could start a capture.
    ///
    /// Entries: "*" (any origin), "scheme://host" (default port) or "scheme://host:port", where port
    /// may be "*" (any port), e.g. "https://pos.example.com", "http://localhost:*".
    /// The list comes from appSettings "AllowedOrigins" in BioWebServer.exe.config (separated by
    /// spaces, commas or semicolons) if present, otherwise from Branding.AllowedOrigins.
    ///
    /// Connections without an Origin header come from local programs, not browsers, and are allowed.
    /// Pages opened from a file send "null"; that is only allowed when listed (or with "*").
    /// </summary>
    internal sealed class OriginPolicy
    {
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly bool _any;

        public string[] Raw { get; private set; }
        public bool AllowsAny { get { return _any; } }

        private OriginPolicy(string[] raw)
        {
            Raw = raw;
            foreach (var r in raw)
            {
                if (r == "*")
                    _any = true;
                else
                {
                    var e = Entry.Parse(r);
                    if (e != null)
                        _entries.Add(e);
                }
            }
        }

        public static OriginPolicy Load()
        {
            string[] raw = null;
            try
            {
                var configured = ConfigurationManager.AppSettings["AllowedOrigins"];
                if (!String.IsNullOrWhiteSpace(configured))
                    raw = configured.Split(new[] { ' ', ',', ';', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch (ConfigurationErrorsException)
            {
                // unreadable config: use the built-in list
            }
            return new OriginPolicy((raw ?? Branding.AllowedOrigins).Select(s => s.Trim()).Where(s => s.Length > 0).ToArray());
        }

        public bool IsAllowed(string origin)
        {
            if (String.IsNullOrEmpty(origin) || _any)
                return true;
            if (origin == "null")
                return _entries.Any(e => e.IsNull);

            Uri u;
            if (!Uri.TryCreate(origin, UriKind.Absolute, out u))
                return false;
            return _entries.Any(e => e.Matches(u));
        }

        private sealed class Entry
        {
            public bool IsNull;
            public string Scheme;
            public string Host;
            public int Port;        // -1 = any port
            private bool _anyPort { get { return Port == -1; } }

            public static Entry Parse(string s)
            {
                if (s == "null")
                    return new Entry { IsNull = true };
                bool anyPort = s.EndsWith(":*", StringComparison.Ordinal);
                if (anyPort)
                    s = s.Substring(0, s.Length - 2);
                Uri u;
                if (!Uri.TryCreate(s.TrimEnd('/'), UriKind.Absolute, out u) || String.IsNullOrEmpty(u.Host))
                    return null;
                return new Entry { Scheme = u.Scheme, Host = u.Host, Port = anyPort ? -1 : u.Port };
            }

            public bool Matches(Uri origin)
            {
                return !IsNull
                    && String.Equals(origin.Scheme, Scheme, StringComparison.OrdinalIgnoreCase)
                    && String.Equals(origin.Host, Host, StringComparison.OrdinalIgnoreCase)
                    && (_anyPort || origin.Port == Port);
            }
        }
    }
}
