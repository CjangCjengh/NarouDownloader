using System.Text.RegularExpressions;
using System.Web;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// ハーメルン(syosetu.org)アダプタ。
    /// 参考: narou/webnovel/syosetu.org.yaml
    /// </summary>
    internal sealed class HamelnAdapter : ISiteAdapter
    {
        const string Domain = "syosetu.org";
        static readonly Regex UrlRe = new Regex(
            @"https?://(novel\.)?syosetu\.org/novel/(?<ncode>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Regex SubtitlesRe = new Regex(
            @"(?:<tr><td colspan=2><strong>(?<chapter>.+?)</strong></td></tr>)?" +
            @"<tr[^>]*class=""bgcolor\d""><td[^>]*><span id=""(?<index>\d+)"">　</span>\s*" +
            @"<a href=[^>]+? style=""text-decoration:none;"">(?<subtitle>.+?)</a>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        static readonly Regex BodyRe = new Regex(
            @"<span style=""font-size:120%"">.+?</span><BR><BR>\s*(?<body>.+?)" +
            @"(?:<div id=""atogaki"">(?<postscript>.+?)</div>)?\s*(?:<div|</td>|$)",
            RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.IgnoreCase);
        static readonly Regex IntroRe = new Regex(
            @"<div id=""maegaki"">(?<introduction>.+?)<br><hr><br></div>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        const string IllustPattern = @"<a href=""(?<src>.+?)"" alt=""挿絵"" name='img'>【挿絵表示】</a>";

        public string Name => "ハーメルン";
        public string Language => "ja";

        public bool Supports(string url) => UrlRe.IsMatch(url ?? "");

        string TocUrl(string ncode) => $"https://{Domain}/novel/{ncode}/";

        public NovelToc FetchToc(string url)
        {
            var m = UrlRe.Match(url);
            if (!m.Success) return null;
            string ncode = m.Groups["ncode"].Value;
            const string cookie = "over18=off";

            var toc = new NovelToc();
            string info = Http.GetText($"https://{Domain}/?mode=ss_detail&nid={ncode}", cookie) ?? "";
            if (info.Length > 0)
            {
                toc.Title = Match(info, @"タイトル</td><td[^>]*><a href=[^>]+?>(?<v>.+?)</a>") ?? ncode;
                toc.Author = Match(info, @"作者</td><td[^>]*>(?:<a href=[^>]+?>)?(?<v>.+?)(?:</a>)?</td>");
                toc.Story = Match(info, @"あらすじ</td><td[^>]*>(?<v>.+?)</td>");
            }
            if (string.IsNullOrEmpty(toc.Title)) toc.Title = ncode;

            string html = Http.GetText(TocUrl(ncode), cookie) ?? "";
            string tocBase = TocUrl(ncode);
            foreach (Match sm in SubtitlesRe.Matches(html))
            {
                string idx = sm.Groups["index"].Value;
                toc.Episodes.Add(new Episode
                {
                    Index = idx,
                    Href = tocBase + idx + ".html",
                    Chapter = Clean(sm.Groups["chapter"].Value),
                    Subtitle = Clean(sm.Groups["subtitle"].Value),
                });
            }

            if (toc.Episodes.Count == 0)
            {
                toc.IsShortStory = true;
                toc.Episodes.Add(new Episode { Index = "1", Href = tocBase, Subtitle = toc.Title });
            }
            return toc;
        }

        public EpisodeBody FetchBody(Episode ep)
        {
            var body = new EpisodeBody();
            string url = ep.Href;
            const string cookie = "over18=off";
            string html = Http.GetText(url, cookie) ?? "";
            if (html.Length == 0) return body;

            var im = IntroRe.Match(html);
            if (im.Success) body.Introduction = im.Groups["introduction"].Value.Trim();
            var bm = BodyRe.Match(html);
            if (bm.Success)
            {
                body.Body = bm.Groups["body"].Value.Trim();
                body.Postscript = bm.Groups["postscript"].Success ? bm.Groups["postscript"].Value.Trim() : "";
            }
            body.Body = NovelHtml.RewriteIllustrations(body.Body, url, IllustPattern, body.Images);
            return body;
        }

        static string Match(string input, string pattern)
        {
            var m = Regex.Match(input, pattern, RegexOptions.Singleline);
            return m.Success ? Clean(m.Groups["v"].Value) : null;
        }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Regex.Replace(s, @"\s+", " ").Trim();
            s = Regex.Replace(s, @"<[^>]+>", "");
            return HttpUtility.HtmlDecode(s).Trim();
        }
    }
}
