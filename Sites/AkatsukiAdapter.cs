using System.Text.RegularExpressions;
using System.Web;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// 暁(www.akatsuki-novels.com)アダプタ。
    /// 参考: narou/webnovel/www.akatsuki-novels.com.yaml
    /// ※300話以上の作品は公式の仕様上うまく取得できない場合がある。
    /// </summary>
    internal sealed class AkatsukiAdapter : ISiteAdapter
    {
        const string Host = "www.akatsuki-novels.com";
        const string Cookie = "CakeCookie[ALLOWED_ADULT_NOVEL]=on";
        static readonly Regex UrlRe = new Regex(
            @"https?://" + Host + @"/stories/index/novel_id~(?<ncode>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Regex SubtitlesRe = new Regex(
            @"(?:<tr><td[^>]*colspan=""?2""?[^>]*><b>(?<chapter>.+?)</b></td></tr>\s*)?" +
            @"<tr><td>(?:&nbsp;)*<a href=""(?<href>/stories/view/(?<index>\d+)/[^""]+)"">(?<subtitle>.+?)</a>(?:&nbsp;)*</td>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        static readonly Regex SectionRe = new Regex(
            @"</h2>" +
            @"(?:<div>&nbsp;</div><div><b>前書き</b></div><div class=""body-novel"">(?<introduction>.+?)&nbsp;</div><hr[^>]*><div>&nbsp;</div>)?" +
            @"<div class=""body-novel"">(?<body>.+?)&nbsp;</div>" +
            @"(?:<div>&nbsp;</div><hr[^>]*><div>&nbsp;</div><div><b>後書き</b></div><div class=""body-novel"">(?<postscript>.+?)&nbsp;</div>)?",
            RegexOptions.Singleline | RegexOptions.Compiled);

        const string IllustPattern = @"<img\s+src=""(?<src>.+?)""[^>]*/?>";

        public string Name => "暁";
        public string Language => "ja";

        public bool Supports(string url) => UrlRe.IsMatch(url ?? "");

        string TopUrl => "https://" + Host;

        public NovelToc FetchToc(string url)
        {
            var m = UrlRe.Match(url);
            if (!m.Success) return null;
            string ncode = m.Groups["ncode"].Value;
            string tocUrl = $"{TopUrl}/stories/index/novel_id~{ncode}";

            var toc = new NovelToc();
            string html = Http.GetText(tocUrl, Cookie) ?? "";
            if (html.Length == 0) return toc;

            toc.Title = Match(html, @"id=""LookNovel"">(?<v>.+?)</a>") ?? ncode;
            toc.Author = Match(html, @"作者：<a href=""/users/view/\d+"">(?<v>.+?)</a>");
            toc.Story = Match(html, @"<div class=""\s*body-x1 body-normal body-w\d+"">.+?<div>(?<v>.+?)</div>");

            foreach (Match sm in SubtitlesRe.Matches(html))
            {
                toc.Episodes.Add(new Episode
                {
                    Index = sm.Groups["index"].Value,
                    Href = TopUrl + sm.Groups["href"].Value,
                    Chapter = Clean(sm.Groups["chapter"].Value),
                    Subtitle = Clean(sm.Groups["subtitle"].Value),
                });
            }

            if (toc.Episodes.Count == 0)
            {
                toc.IsShortStory = true;
                toc.Episodes.Add(new Episode { Index = "1", Href = tocUrl, Subtitle = toc.Title });
            }
            return toc;
        }

        public EpisodeBody FetchBody(Episode ep)
        {
            var body = new EpisodeBody();
            string html = Http.GetText(ep.Href, Cookie) ?? "";
            var sm = SectionRe.Match(html);
            if (sm.Success)
            {
                body.Introduction = sm.Groups["introduction"].Success ? sm.Groups["introduction"].Value.Trim() : "";
                body.Body = sm.Groups["body"].Value.Trim();
                body.Postscript = sm.Groups["postscript"].Success ? sm.Groups["postscript"].Value.Trim() : "";
            }
            body.Body = NovelHtml.RewriteIllustrations(body.Body, ep.Href, IllustPattern, body.Images);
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
