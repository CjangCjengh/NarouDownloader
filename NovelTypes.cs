using System.Collections.Generic;

namespace NarouDownloader
{
    /// <summary>
    /// 目次ページから取得した小説のメタ情報と各話一覧。
    /// </summary>
    public class NovelToc
    {
        public string Title = "";
        public string Author = "";
        public string Story = "";
        public string CoverUrl = "";
        public bool IsShortStory;
        public List<Episode> Episodes = new List<Episode>();
    }

    /// <summary>
    /// 各話の目次情報。
    /// </summary>
    public class Episode
    {
        public string Index = "";      // 話番号(サイトによってはURLの一部)
        public string Href = "";        // 本文URL(絶対またはルート相対)
        public string Chapter = "";     // 章タイトル
        public string Subchapter = "";
        public string Subtitle = "";    // 話タイトル
        public string Subdate = "";
        public string Subupdate = "";
    }

    /// <summary>
    /// 本文1話分。Introduction/Body/Postscript は HTML 断片。
    /// Images は本文中に現れる挿絵の絶対URL(出現順)。
    /// 本文中の挿絵は &lt;img class="narou-illust" data-i="N" src="URL"/&gt; に正規化済み。
    /// </summary>
    public class EpisodeBody
    {
        public string Introduction = "";
        public string Body = "";
        public string Postscript = "";
        public List<string> Images = new List<string>();
    }
}
