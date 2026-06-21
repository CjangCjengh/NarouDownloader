using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// 小説家になろう系列(ncode / noc / mnlt / mid / novel18)共通のアダプタ。
    /// 目次・本文HTMLの構造は系列共通なので、ドメインと年齢認証のみで切り替える。
    /// 参考: narou/webnovel/ncode.syosetu.com.yaml, novel18.syosetu.com.yaml
    /// </summary>
    internal sealed class SyosetuAdapter : ISiteAdapter
    {
        readonly string _domain;
        readonly bool _over18;
        static readonly Regex UrlRe = new Regex(
            @"https?://(?<domain>[^/]+)/n\d+[a-z]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Regex SubtitlesRe = new Regex(
            @"(?:<div class=""p-eplist__chapter-title"">(?<chapter>.+?)</div>\s*)?" +
            @"<div class=""p-eplist__sublist"">\s*" +
            @"<a href=""(?<href>/[^""]+/(?<index>\d+)/)""[^>]*>\s*" +
            @"(?<subtitle>.+?)\s*</a>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        static readonly Regex NextPageRe = new Regex(
            @"<a href=""/(?<next>[^""]+)""[^>]*class=""c-pager__item c-pager__item--next""",
            RegexOptions.Compiled);

        static readonly Regex IntroRe = new Regex(
            @"<div class=""js-novel-text p-novel__text p-novel__text--preface"">\s*(?<v>.+?)\s*</div>",
            RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex BodyRe = new Regex(
            @"<div class=""js-novel-text p-novel__text"">\s*(?<v>.+?)\s*</div>",
            RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex AfterRe = new Regex(
            @"<div class=""js-novel-text p-novel__text p-novel__text--afterword"">\s*(?<v>.+?)\s*</div>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public SyosetuAdapter(string domain, string name, bool over18)
        {
            _domain = domain;
            _over18 = over18;
            Name = name;
        }

        public string Name { get; }
        public string Language => "ja";

        public bool Supports(string url) =>
            UrlRe.IsMatch(url ?? "") && url.IndexOf(_domain, StringComparison.OrdinalIgnoreCase) >= 0;

        string TopUrl => "https://" + _domain;

        public NovelToc FetchToc(string url)
        {
            var m = UrlRe.Match(url);
            if (!m.Success) return null;
            string ncode = m.Value.Substring(m.Value.LastIndexOf('/')); // not used directly
            ncode = Regex.Match(url, @"n\d+[a-z]+", RegexOptions.IgnoreCase).Value;

            var toc = new NovelToc();
            string cookie = _over18 ? "over18=yes" : null;

            // 書籍情報(タイトル・作者・あらすじ)を infotop から取得
            string infoUrl = $"{TopUrl}/novelview/infotop/ncode/{ncode}/";
            string info = Http.GetText(infoUrl, cookie);
            if (!string.IsNullOrEmpty(info))
            {
                toc.Title = Match(info, @"<h1[^>]*>\s*<a[^>]*>(?<v>.+?)</a>");
                if (string.IsNullOrEmpty(toc.Title))
                {
                    var tm = Regex.Match(info, @"<title>(?<v>.+?)</title>", RegexOptions.Singleline);
                    if (tm.Success)
                    {
                        string t = Clean(tm.Groups["v"].Value);
                        int cut = t.IndexOf("[作品情報]");
                        toc.Title = cut >= 0 ? t.Substring(0, cut).Trim() : t;
                    }
                }
                toc.Author = Match(info, @"作者名</dt>\s*<dd[^>]*>(?:<a[^>]*>)?(?<v>.+?)(?:</a>)?\s*</dd>");
                toc.Story = Match(info, @"あらすじ</dt>\s*<dd[^>]*>(?<v>.+?)</dd>");
            }
            if (string.IsNullOrEmpty(toc.Title))
                toc.Title = ncode;

            // 目次ページを取得(複数ページ対応)
            string tocUrl = $"{TopUrl}/{ncode}/";
            string html = Http.GetText(tocUrl, cookie) ?? "";
            if (html.Length == 0) return toc;

            AddEpisodes(toc.Episodes, html);
            // 複数ページ目次
            int guard = 0;
            string page = html;
            while (guard++ < 200)
            {
                var nm = NextPageRe.Match(page);
                if (!nm.Success) break;
                string nextUrl = $"{TopUrl}/{nm.Groups["next"].Value}";
                page = Http.GetText(nextUrl, cookie) ?? "";
                if (page.Length == 0) break;
                AddEpisodes(toc.Episodes, page);
            }

            // 短編: 話数0なら本文は目次ページそのもの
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
            string url = ep.Href;
            string cookie = _over18 ? "over18=yes" : null;
            string html = Http.GetText(url, cookie) ?? "";
            if (html.Length == 0) return body;

            body.Introduction = Capture(IntroRe, html);
            body.Body = Capture(BodyRe, html);
            body.Postscript = Capture(AfterRe, html);
            return body;
        }

        void AddEpisodes(List<Episode> list, string html)
        {
            foreach (Match sm in SubtitlesRe.Matches(html))
            {
                list.Add(new Episode
                {
                    Index = sm.Groups["index"].Value,
                    Href = TopUrl + sm.Groups["href"].Value,
                    Chapter = Clean(sm.Groups["chapter"].Value),
                    Subtitle = Clean(sm.Groups["subtitle"].Value),
                });
            }
        }

        static string Capture(Regex re, string html)
        {
            var m = re.Match(html);
            return m.Success ? m.Groups["v"].Value.Trim() : "";
        }

        static string Match(string input, string pattern)
        {
            var m = Regex.Match(input, pattern, RegexOptions.Singleline);
            if (!m.Success) return "";
            return Clean(m.Groups["v"].Value);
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
