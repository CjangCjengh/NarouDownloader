using System.Text.RegularExpressions;
using System.Web;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// Arcadia(www.mai-net.net)アダプタ。
    /// 参考: narou/webnovel/www.mai-net.net.yaml
    /// </summary>
    internal sealed class ArcadiaAdapter : ISiteAdapter
    {
        const string Host = "www.mai-net.net";
        static readonly Regex UrlRe = new Regex(
            @"https?://" + Host + @"/bbs/sst/sst\.php\?.*?all=(?<ncode>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex CategoryRe = new Regex(@"cate=([^&]*)");

        static readonly Regex SubtitlesRe = new Regex(
            @"<tr>\s*<td[^>]*style=[""']font-size:60%[""'][^>]*>\[(?<index>\d+)\]</td>\s*" +
            @"<td[^>]*style=[""']font-size:60%[""'][^>]*><b>\s*<a href=[""'](?<href>.+?)#kiji[""']>(?<subtitle>.+?)</a>\s*</b></td>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        static readonly Regex BodyRe = new Regex(
            @"<blockquote><div style=[""']line-height:1\.5[""']>(?<body>.+?)</div></blockquote>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public string Name => "Arcadia";
        public string Language => "ja";

        public bool Supports(string url) => UrlRe.IsMatch(url ?? "");

        public NovelToc FetchToc(string url)
        {
            var m = UrlRe.Match(url);
            if (!m.Success) return null;
            string ncode = m.Groups["ncode"].Value;
            string category = "";
            var cm = CategoryRe.Match(url);
            if (cm.Success) category = cm.Groups[1].Value;

            var toc = new NovelToc();
            string tocUrl = $"http://{Host}/bbs/sst/sst.php?act=dump&cate={category}&all={ncode}&n=0";
            string html = Http.GetText(tocUrl) ?? "";
            if (html.Length == 0) return toc;

            toc.Title = Match(html, @"<font size=4 color=4444aa>(?<v>.+?)</font>") ?? ncode;
            toc.Author = Match(html, @"<tt>Name: (?:(?<v>.+?)◆|(?<v>.+?) </tt>)");

            foreach (Match sm in SubtitlesRe.Matches(html))
            {
                string href = HttpUtility.HtmlDecode(sm.Groups["href"].Value);
                toc.Episodes.Add(new Episode
                {
                    Index = sm.Groups["index"].Value,
                    Href = Http.ResolveUrl(href + "#kiji", tocUrl),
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
            string html = Http.GetText(ep.Href) ?? "";
            var bm = BodyRe.Match(html);
            if (bm.Success) body.Body = bm.Groups["body"].Value.Trim();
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
