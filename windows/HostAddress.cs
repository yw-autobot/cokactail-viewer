using System;
using System.Text.RegularExpressions;

namespace CokacRemoteViewer
{
    static class HostAddress
    {
        /// <summary>Accepts "my-pc.tailnet.ts.net", "my-pc.tailnet.ts.net:7443" or a full URL. Null if it is none of them.</summary>
        public static Uri? Parse(string raw)
        {
            var text = raw.Trim();
            if (text.Length == 0) return null;
            if (!text.Contains("://")) text = "https://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out var url) || url.Host.Length == 0) return null;
            if (!IsWeb(url)) return null;
            bool portGiven = Regex.IsMatch(text, @"^[a-z]+://[^/]*:\d+(/|$)", RegexOptions.IgnoreCase);
            return url.Scheme == Uri.UriSchemeHttps && !portGiven ? new UriBuilder(url) { Port = 7443 }.Uri : url;
        }

        public static bool IsWeb(Uri url) => url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp;

        public static bool SameOrigin(Uri a, Uri b) =>
            Uri.Compare(a, b, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
    }
}
