using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// カクヨム(kakuyomu.jp)アダプタ。
    /// 目次は __NEXT_DATA__ の Apollo 状態JSONから構築する
    /// (narou/webnovel/kakuyomu.jp.yaml の eval 前処理をC#で直接実装)。
    /// </summary>
    internal sealed class KakuyomuAdapter : ISiteAdapter
    {
        const string Host = "kakuyomu.jp";
        static readonly Regex UrlRe = new Regex(
            @"https?://" + Host + @"/works/(?<ncode>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex NextDataRe = new Regex(
            @"<script id=""__NEXT_DATA__"" type=""application/json"">(.+?)</script>",
            RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex BodyRe = new Regex(
            @"<div class=""widget-episodeBody js-episode-body""[^>]*>(?<body>.+?)</div>",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public string Name => "カクヨム";
        public string Language => "ja";

        public bool Supports(string url) => UrlRe.IsMatch(url ?? "");

        string TopUrl => "https://" + Host;

        public NovelToc FetchToc(string url)
        {
            var m = UrlRe.Match(url);
            if (!m.Success) return null;
            string ncode = m.Groups["ncode"].Value;
            string tocUrl = $"{TopUrl}/works/{ncode}";

            var toc = new NovelToc();
            string html = Http.GetText(tocUrl) ?? "";
            if (html.Length == 0) return toc;

            var nd = NextDataRe.Match(html);
            if (!nd.Success) return toc;

            Dictionary<string, object> root;
            try { root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(nd.Groups[1].Value); }
            catch { return toc; }

            var data = GetDict(GetDict(GetDict(root, "props"), "pageProps"), "__APOLLO_STATE__");
            if (data == null) return toc;

            string workId = ncode;
            var query = GetDict(GetDict(root, "props"), "pageProps");
            // query.workId を優先(あれば)
            var qd = GetDict(root, "query");
            if (qd != null && qd.ContainsKey("workId") && qd["workId"] != null)
                workId = qd["workId"].ToString();

            var work = GetDict(data, "Work:" + workId);
            if (work == null)
            {
                // フォールバック: Work: で始まるキーを探す
                foreach (var k in data.Keys)
                    if (k.StartsWith("Work:", StringComparison.Ordinal)) { work = GetDict(data, k); break; }
                if (work == null) return toc;
            }

            toc.Title = GetStr(work, "title") ?? ncode;
            toc.Author = ResolveAuthor(data, work);
            string intro = GetStr(work, "introduction");
            if (!string.IsNullOrEmpty(intro)) toc.Story = intro.Replace("\n", "<br>");

            string currentChapter = "";
            string currentSubchapter = "";
            // field renamed: tableOfContents -> tableOfContentsV2 (新旧両対応)
            var tocList = (work.ContainsKey("tableOfContentsV2") ? work["tableOfContentsV2"]
                         : (work.ContainsKey("tableOfContents") ? work["tableOfContents"] : null)) as ArrayList;
            if (tocList != null)
            {
                foreach (var entry in tocList)
                {
                    var tocItem = ResolveRef(data, entry);
                    if (tocItem == null) continue;
                    // chapter
                    if (tocItem.ContainsKey("chapter") && tocItem["chapter"] != null)
                    {
                        var ch = ResolveRef(data, tocItem["chapter"]);
                        if (ch != null)
                        {
                            int level = GetInt(ch, "level");
                            string chTitle = GetStr(ch, "title") ?? "";
                            if (level == 1) { currentChapter = chTitle; currentSubchapter = ""; }
                            else if (level == 2) currentSubchapter = chTitle;
                        }
                    }
                    var eps = GetObj(tocItem, "episodeUnions") as ArrayList;
                    if (eps == null) continue;
                    foreach (var epRef in eps)
                    {
                        var ep = ResolveRef(data, epRef);
                        if (ep == null) continue;
                        string id = GetStr(ep, "id") ?? "";
                        toc.Episodes.Add(new Episode
                        {
                            Index = id,
                            Href = $"{tocUrl}/episodes/{id}",
                            Chapter = currentChapter,
                            Subchapter = currentSubchapter,
                            Subtitle = GetStr(ep, "title") ?? "",
                            Subupdate = GetStr(ep, "publishedAt") ?? "",
                        });
                    }
                }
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

        // ---- Apollo JSON helpers ----

        static string ResolveAuthor(Dictionary<string, object> data, Dictionary<string, object> work)
        {
            string name = "";
            if (work.ContainsKey("author"))
            {
                var authorObj = ResolveRef(data, work["author"]);
                if (authorObj != null) name = GetStr(authorObj, "activityName") ?? "";
            }
            string alt = GetStr(work, "alternateAuthorName");
            if (!string.IsNullOrEmpty(alt) && !string.IsNullOrEmpty(name))
                return alt + "／" + name;
            return !string.IsNullOrEmpty(name) ? name : alt;
        }

        static Dictionary<string, object> ResolveRef(Dictionary<string, object> data, object obj)
        {
            var d = obj as Dictionary<string, object>;
            if (d != null && d.ContainsKey("__ref"))
                return GetDict(data, d["__ref"].ToString());
            return d;
        }

        static Dictionary<string, object> GetDict(Dictionary<string, object> d, string key)
            => (d != null && d.ContainsKey(key) && d[key] is Dictionary<string, object>)
               ? (Dictionary<string, object>)d[key] : null;

        static string GetStr(Dictionary<string, object> d, string key)
            => (d != null && d.ContainsKey(key) && d[key] != null) ? Str(d[key]) : null;

        static object GetObj(Dictionary<string, object> d, string key)
            => (d != null && d.ContainsKey(key)) ? d[key] : null;

        static int GetInt(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return 0;
            int v;
            return int.TryParse(Str(d[key]), out v) ? v : 0;
        }

        static string Str(object o)
        {
            if (o == null) return "";
            if (o is bool b) return b ? "true" : "false";
            return o.ToString();
        }
    }
}
