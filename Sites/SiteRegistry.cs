using System.Collections.Generic;

namespace NarouDownloader.Sites
{
    /// <summary>
    /// サイトアダプタの登録・選択。
    /// URLから対応アダプタを解決する。
    /// </summary>
    internal static class SiteRegistry
    {
        static readonly ISiteAdapter[] Adapters =
        {
            new SyosetuAdapter("ncode.syosetu.com",  "小説家になろう",   over18: false),
            new SyosetuAdapter("noc.syosetu.com",    "ノクターンノベルズ", over18: true),
            new SyosetuAdapter("mnlt.syosetu.com",   "ムーンライトノベルズ", over18: true),
            new SyosetuAdapter("mid.syosetu.com",    "ミッドナイトノベルズ", over18: true),
            new SyosetuAdapter("novel18.syosetu.com","小説家になろうR18",   over18: true),
            new HamelnAdapter(),
            new ArcadiaAdapter(),
            new AkatsukiAdapter(),
            new KakuyomuAdapter(),
        };

        /// <summary>URLから対応アダプタを返す。無ければ null。</summary>
        public static ISiteAdapter Find(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            foreach (var a in Adapters)
                if (a.Supports(url)) return a;
            return null;
        }

        /// <summary>全アダプタ(README/ヘルプ用)。</summary>
        public static IEnumerable<ISiteAdapter> All => Adapters;
    }
}
