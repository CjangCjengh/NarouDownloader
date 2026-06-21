using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace NarouDownloader
{
    /// <summary>
    /// 小説本文HTMLの変換ユーティリティ。
    /// narou(lib/html.rb)の挙動をC#向けに簡素化して移植。
    ///   - TXT用: HTML → テキスト(青空文庫風ルビ記法)
    ///   - EPUB用: HTML断片をXHTMLとして整合させる
    ///   - 挿絵: サイト別正規表現で画像を抽出し data-i 属性付き img に正規化
    /// </summary>
    internal static class NovelHtml
    {
        static readonly Regex TagRegex = new Regex(@"<[^>]+>", RegexOptions.Compiled);

        /// <summary>HTMLエンティティをデコード。</summary>
        public static string Decode(string s) => HttpUtility.HtmlDecode(s ?? "");

        /// <summary>余分な空白・改行を整える。</summary>
        public static string Trim(string s) => (s ?? "").Trim().Replace("\t", "");

        /// <summary>
        /// TXT出力用にHTMLをプレーンテキストに変換する。
        /// </summary>
        public static string ToText(string html, bool removeBlank)
        {
            if (string.IsNullOrEmpty(html)) return "";
            var s = html;
            // 挿絵(narou-illust)はTXTでは除外
            s = Regex.Replace(s, @"<img[^>]*class=""narou-illust""[^>]*/?>", "");
            // ルビ → 青空文庫記法 ｜base《text》
            s = RubyToAozora(s);
            // 改行系タグ
            s = Regex.Replace(s, @"</p\s*>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<hr\s*/?>", "\n", RegexOptions.IgnoreCase);
            // 残タグ除去
            s = TagRegex.Replace(s, "");
            s = HttpUtility.HtmlDecode(s);
            // 行整形
            var lines = s.Replace("\r", "").Split('\n');
            var sb = new StringBuilder();
            int blankRun = 0;
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd();
                if (string.IsNullOrWhiteSpace(line))
                {
                    if (removeBlank) continue;
                    blankRun++;
                    if (blankRun <= 1) sb.AppendLine();
                    continue;
                }
                blankRun = 0;
                sb.AppendLine(line);
            }
            var result = sb.ToString().TrimEnd('\r', '\n');
            return result;
        }

        /// <summary>ルビタグを青空文庫記法に変換。</summary>
        static string RubyToAozora(string s)
        {
            s = s.Replace("《", "≪").Replace("》", "≫");
            return Regex.Replace(s, @"<ruby\b[^>]*>(.*?)</ruby>", m =>
            {
                var inner = m.Groups[1].Value;
                var parts = Regex.Split(inner, @"<rt\b[^>]*>", RegexOptions.IgnoreCase);
                if (parts.Length < 2) return StripTags(parts[0]);
                var baseText = StripTags(Regex.Split(parts[0], @"<rp\b[^>]*>", RegexOptions.IgnoreCase)[0]);
                var rubyText = StripTags(Regex.Split(parts[1], @"<rp\b[^>]*>", RegexOptions.IgnoreCase)[0]);
                if (rubyText.Length == 0) return baseText;
                return "｜" + baseText + "《" + rubyText + "》";
            }, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }

        static string StripTags(string s) => TagRegex.Replace(s ?? "", "");

        /// <summary>
        /// EPUB用にHTML断片をXHTMLとして軽く整合させる(br/img/hr の自己閉じ)。
        /// </summary>
        public static string EnsureXhtml(string fragment)
        {
            if (string.IsNullOrEmpty(fragment)) return "";
            var s = fragment;
            // 自己閉じされていない空要素を閉じる
            s = Regex.Replace(s, @"<br\b([^>]*?)(?<!/)>", "<br$1/>", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<hr\b([^>]*?)(?<!/)>", "<hr$1/>", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<img\b([^>]*?)(?<!/)>", "<img$1/>", RegexOptions.IgnoreCase);
            return s;
        }

        /// <summary>
        /// サイト別の挿絵grepパターンで本文中の挿絵を抽出し、
        /// &lt;img class="narou-illust" data-i="N" src="ABSURL"/&gt; に置換する。
        /// 抽出した絶対URLを images に追加順で格納する。
        /// </summary>
        public static string RewriteIllustrations(string html, string baseUrl, string grepPattern, List<string> images)
        {
            if (string.IsNullOrEmpty(html) || string.IsNullOrEmpty(grepPattern)) return html ?? "";
            var re = new Regex(grepPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            int start = 0;
            var sb = new StringBuilder();
            foreach (Match m in re.Matches(html))
            {
                if (m.Index < start) continue;
                sb.Append(html, start, m.Index - start);
                string src = m.Groups["src"].Success ? m.Groups["src"].Value : "";
                string abs = Http.ResolveUrl(src, baseUrl);
                images.Add(abs);
                int n = images.Count;
                sb.Append($"<img class=\"narou-illust\" data-i=\"{n}\" src=\"").Append(HttpUtility.HtmlAttributeEncode(abs)).Append("\" width=\"100%\"/>");
                start = m.Index + m.Length;
            }
            if (start == 0) return html;
            sb.Append(html, start, html.Length - start);
            return sb.ToString();
        }
    }
}
