using System.IO;

namespace NarouDownloader
{
    /// <summary>URL・ファイル名関連の小さなヘルパー。</summary>
    internal static class UrlUtil
    {
        /// <summary>URL の末尾識別子部分をファイル名用 ID として返す。</summary>
        public static string DeriveNovelId(string url)
        {
            string s = url.Split('#')[0].Split('?')[0].TrimEnd('/');
            int slash = s.LastIndexOf('/');
            string tail = slash >= 0 ? s.Substring(slash + 1) : s;
            foreach (char c in Path.GetInvalidFileNameChars()) tail = tail.Replace(c, '_');
            return string.IsNullOrEmpty(tail) ? "novel" : tail;
        }
    }
}
