using System;
using System.IO;
using System.Net;
using System.Text;

namespace NarouDownloader
{
    /// <summary>
    /// サイト横断で使う HTTP 取得ヘルパ。
    /// リトライ・クッキー・gzip 自動展開・UTF-8 読み込みをまとめて扱う。
    /// </summary>
    internal static class Http
    {
        public const string UserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36";

        /// <summary>
        /// 全リクエストに追加で付与するクッキー。
        /// Cloudflare保護下のサイト(ハーメルン等)で cf_clearance などを
        /// 手動取得して渡す場合に使う。null なら無視。
        /// </summary>
        public static string ExtraCookie;

        static string MergeCookie(string cookie)
        {
            if (string.IsNullOrEmpty(ExtraCookie)) return cookie;
            if (string.IsNullOrEmpty(cookie)) return ExtraCookie;
            return cookie + "; " + ExtraCookie;
        }

        /// <summary>
        /// 本物のブラウザに近いリクエストヘッダを付ける。
        /// SSR前提のサイト(カクヨム等)がbot扱いして簡易レスポンスを返すのを防ぐ。
        /// </summary>
        public static void ApplyBrowserHeaders(HttpWebRequest req)
        {
            req.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
            req.Headers[HttpRequestHeader.AcceptLanguage] = "ja,en-US;q=0.9,en;q=0.8";
            req.Headers[HttpRequestHeader.AcceptEncoding] = "gzip, deflate";
            try
            {
                req.Headers["Sec-Fetch-Dest"] = "document";
                req.Headers["Sec-Fetch-Mode"] = "navigate";
                req.Headers["Sec-Fetch-Site"] = "none";
                req.Headers["Sec-Fetch-User"] = "?1";
                req.Headers["Upgrade-Insecure-Requests"] = "1";
            }
            catch { }
        }

        /// <summary>
        /// 指定URLのテキストを取得する。失敗時は例外を投げず null を返す(retry回数の上限後)。
        /// </summary>
        public static string GetText(string url, string cookie = null, string referer = null, int retry = 3)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "GET";
                    req.UserAgent = UserAgent;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    ApplyBrowserHeaders(req);
                    string c = MergeCookie(cookie);
                    if (!string.IsNullOrEmpty(c))
                        req.Headers[HttpRequestHeader.Cookie] = c;
                    if (!string.IsNullOrEmpty(referer))
                        req.Referer = referer;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        return sr.ReadToEnd();
                }
                catch (WebException) when (attempt < retry)
                {
                    System.Threading.Thread.Sleep(1500);
                }
                catch (Exception) when (attempt < retry)
                {
                    System.Threading.Thread.Sleep(1500);
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// 指定URLの生バイト列を取得する(画像ダウンロード等)。
        /// </summary>
        public static byte[] GetBytes(string url, string cookie = null, string referer = null, int retry = 3)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "GET";
                    req.UserAgent = UserAgent;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    ApplyBrowserHeaders(req);
                    string c = MergeCookie(cookie);
                    if (!string.IsNullOrEmpty(c))
                        req.Headers[HttpRequestHeader.Cookie] = c;
                    if (!string.IsNullOrEmpty(referer))
                        req.Referer = referer;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var src = resp.GetResponseStream())
                    using (var ms = new MemoryStream())
                    {
                        src.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
                catch (WebException) when (attempt < retry)
                {
                    System.Threading.Thread.Sleep(1500);
                }
                catch (Exception) when (attempt < retry)
                {
                    System.Threading.Thread.Sleep(1500);
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// 相対URLを絶対URLに解決する。解決失敗時は src をそのまま返す。
        /// </summary>
        public static string ResolveUrl(string src, string baseUrl)
        {
            if (string.IsNullOrEmpty(src)) return src;
            if (src.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                src.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return src;
            if (src.StartsWith("//"))
                return "https:" + src;
            try
            {
                var baseUri = new Uri(baseUrl);
                return new Uri(baseUri, src).AbsoluteUri;
            }
            catch
            {
                return src;
            }
        }
    }
}
