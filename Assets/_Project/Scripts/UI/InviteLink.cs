using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Invite links: "https://impocalypse.vercel.app/?room=ABCD". Sending a link is
    /// one tap for the friend; a code has to be read, remembered and typed.
    ///  - <see cref="For"/> builds the link the lobby's COPY button copies.
    ///  - <see cref="TakePendingCode"/> hands the menu the code the page was opened
    ///    with, once - so leaving a game does not send you straight back into it.
    /// Outside a browser there is no page URL: the code itself is used.
    /// </summary>
    public static class InviteLink
    {
        private static bool _taken;

        public static string For(string code)
        {
            if (string.IsNullOrEmpty(code)) return code;
            string page = PageWithoutQuery();
            return string.IsNullOrEmpty(page) ? code : $"{page}?room={code}";
        }

        public static string TakePendingCode()
        {
            if (_taken) return null;
            _taken = true;
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return null;
            int q = url.IndexOf('?');
            if (q < 0) return null;
            string query = url.Substring(q + 1);
            int hash = query.IndexOf('#');
            if (hash >= 0) query = query.Substring(0, hash);
            foreach (var pair in query.Split('&'))
            {
                var kv = pair.Split('=');
                if (kv.Length == 2 && kv[0].Equals("room", StringComparison.OrdinalIgnoreCase))
                {
                    string code = RoomCode.Normalize(Uri.UnescapeDataString(kv[1]));
                    return RoomCode.IsValid(code) ? code : null;
                }
            }
            return null;
        }

        private static string PageWithoutQuery()
        {
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url) || !url.StartsWith("http")) return null;
            int cut = url.IndexOfAny(new[] { '?', '#' });
            return cut >= 0 ? url.Substring(0, cut) : url;
        }
    }
}
