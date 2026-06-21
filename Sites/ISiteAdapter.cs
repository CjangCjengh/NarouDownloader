namespace NarouDownloader.Sites
{
    /// <summary>
    /// 各小説サイトのスクレイピングを抽象化する。
    /// オーケストレータ(GUI/Headless)はこのインターフェイス越しにサイトを扱い、
    /// サイト固有の差分は各実装に閉じ込める。
    /// </summary>
    internal interface ISiteAdapter
    {
        /// <summary>サイト名(日本語)。</summary>
        string Name { get; }

        /// <summary>EPUBの dc:language 等。</summary>
        string Language { get; }

        /// <summary>このアダプタが対象URLを扱えるか。</summary>
        bool Supports(string url);

        /// <summary>
        /// 目次ページを取得し、書籍メタ情報と各話一覧を返す。
        /// </summary>
        NovelToc FetchToc(string url);

        /// <summary>
        /// 指定話の本文(前書き/本文/後書き)を取得する。
        /// 本文中の挿絵は narou-illust img に正規化し Images に絶対URLを格納する。
        /// </summary>
        EpisodeBody FetchBody(Episode ep);
    }
}
