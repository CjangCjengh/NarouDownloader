using NarouDownloader.Sites;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;

namespace NarouDownloader
{
    /// <summary>GUI/Headless 共通の進捗通知インターフェース。</summary>
    internal interface IProgressSink
    {
        bool CancelRequested { get; }
        void Log(string message);
        void BeginProgress(string header, int total);
        void UpdateProgress(int done, int fail, int total);
        void InsertAboveProgress(string line);
        void EndProgress(string label, int done, int fail, int total, bool cancelled, bool hadError);
    }

    /// <summary>1作品分のダウンロード設定。</summary>
    internal class DownloadOptions
    {
        public bool SaveAsEpub = true;
        public bool RemoveBlank, KeepHtml, Compress, DownloadImage, StopOnError;
        public bool IncludeNovelNoInName, IncludeChapterRangeInName;
        public bool Vertical = true;          // narou デフォルトは縦書き
        public bool Gothic = false;           // デフォルトは明朝体
        public bool FromChecked, ToChecked;
        public int FromN = 1, ToN = 1;
        public int Retry = 3;
        public int ThreadNum = 5;
        public float Interval = 0;
        public string OutputPath;
    }

    /// <summary>
    /// サイト横断のダウンロード/組立エンジン。
    /// TOC取得→各話並列DL→画像DL→EPUB/TXT組立 を一元管理し、
    /// GUI・Headless両方から同じロジックを使う。
    /// </summary>
    internal class NovelDownloader
    {
        readonly ISiteAdapter _adapter;
        readonly string _url;
        readonly DownloadOptions _opts;
        readonly IProgressSink _sink;
        string _workDir;

        /// <summary>外部で先に取得した目次があれば再利用する(二重取得を避ける)。</summary>
        public NovelToc PreloadedToc;

        volatile bool _stopOnError, _hadFatalError;
        int _retryCount;

        public NovelDownloader(ISiteAdapter adapter, string url, DownloadOptions opts, IProgressSink sink)
        {
            _adapter = adapter;
            _url = url;
            _opts = opts;
            _sink = sink;
        }

        public bool HadFatalError => _hadFatalError;
        public bool Cancelled => _sink.CancelRequested;

        /// <summary>タイトルだけ取得(キュー表示用)。</summary>
        public string FetchTitle()
        {
            try
            {
                var toc = _adapter.FetchToc(_url);
                return toc?.Title;
            }
            catch { return null; }
        }

        /// <summary>ダウンロードを実行しEPUB/TXTを生成する。</summary>
        public bool Run()
        {
            _stopOnError = _opts.StopOnError;
            _retryCount = _opts.Retry;
            _hadFatalError = false;

            _sink.Log(Lang.T("sep") + Lang.T("download_start"));

            var toc = PreloadedToc ?? _adapter.FetchToc(_url);
            PreloadedToc = toc;
            if (toc == null || toc.Episodes.Count == 0)
            {
                _sink.Log(Lang.T("fetch_fail") + Lang.T("sep"));
                return false;
            }

            _workDir = Path.Combine(Path.GetDirectoryName(_opts.OutputPath), Path.GetFileNameWithoutExtension(_opts.OutputPath) + "_tmp");
            Directory.CreateDirectory(_workDir);

            int from = _opts.FromChecked ? _opts.FromN : 1;
            int to = _opts.ToChecked ? _opts.ToN : int.MaxValue;

            var selected = new List<Episode>();
            for (int i = 0; i < toc.Episodes.Count; i++)
            {
                int n = i + 1;
                if (n < from) continue;
                if (n > to) break;
                selected.Add(toc.Episodes[i]);
            }

            _sink.Log(Lang.T("fetching_chapters") + "\r\n");
            _sink.BeginProgress(Lang.T("phase_chapters"), selected.Count);
            var bodies = DownloadEpisodes(selected);
            _sink.EndProgress(Lang.T("phase_chapters"),
                bodies.Done, bodies.Fail, selected.Count, _sink.CancelRequested, _hadFatalError);

            if (_sink.CancelRequested) _sink.Log(Lang.T("cancelled"));
            else if (_hadFatalError) _sink.Log(Lang.T("stop_on_error"));

            if (_sink.CancelRequested || _hadFatalError)
            {
                // 途中まででも組立を試みる(Novelpia挙動に準ずる)
            }

            if (_opts.SaveAsEpub)
                BuildEpub(toc, bodies);
            else
                BuildTxt(toc, bodies);

            try { if (Directory.Exists(_workDir)) Directory.Delete(_workDir, true); } catch { }
            _sink.Log(Lang.T("download_done") + Lang.T("sep"));
            return true;
        }

        class DownloadResult
        {
            public Episode[] Episodes;
            public EpisodeBody[] Bodies;
            public int Done, Fail;
        }

        DownloadResult DownloadEpisodes(List<Episode> episodes)
        {
            var result = new DownloadResult
            {
                Episodes = episodes.ToArray(),
                Bodies = new EpisodeBody[episodes.Count],
            };
            int done = 0, fail = 0;

            for (int i = 0; i < episodes.Count; i += _opts.ThreadNum)
            {
                if (_sink.CancelRequested || _hadFatalError) break;
                int remain = episodes.Count - i;
                int limit = Math.Min(_opts.ThreadNum, remain);
                var threads = new Thread[limit];
                for (int j = 0; j < limit; j++)
                {
                    int idx = i + j;
                    int epNo = idx + 1;
                    var ep = episodes[idx];
                    threads[j] = new Thread(() =>
                    {
                        var b = DownloadOne(ep, epNo);
                        if (b != null)
                        {
                            result.Bodies[idx] = b;
                            Interlocked.Increment(ref done);
                            _sink.InsertAboveProgress($"  ✓ EP.{epNo:D4} {ep.Subtitle}");
                        }
                        else
                        {
                            Interlocked.Increment(ref fail);
                            _sink.InsertAboveProgress($"  ✗ EP.{epNo:D4} {ep.Subtitle}");
                            if (_stopOnError) _hadFatalError = true;
                        }
                        UpdateProgressThrottled(done, fail, episodes.Count);
                    });
                    threads[j].Start();
                }
                for (int j = 0; j < limit; j++) threads[j].Join();
                if (_opts.Interval > 0 && !(_sink.CancelRequested || _hadFatalError))
                    Thread.Sleep((int)(_opts.Interval * 1000));
            }
            result.Done = done;
            result.Fail = fail;
            return result;
        }

        EpisodeBody DownloadOne(Episode ep, int epNo)
        {
            if (_sink.CancelRequested || _hadFatalError) return null;
            for (int attempt = 0; attempt <= _retryCount; attempt++)
            {
                if (_sink.CancelRequested || _hadFatalError) return null;
                try
                {
                    var body = _adapter.FetchBody(ep);
                    if (body == null || (string.IsNullOrEmpty(body.Body) && string.IsNullOrEmpty(body.Introduction) && string.IsNullOrEmpty(body.Postscript)))
                        throw new Exception("empty");
                    return body;
                }
                catch
                {
                    if (attempt < _retryCount)
                        _sink.InsertAboveProgress(Lang.T("chapter_retry", attempt + 1, _retryCount).TrimEnd('\r', '\n'));
                    else
                        return null;
                }
            }
            return null;
        }

        long _lastProgressTicks;
        void UpdateProgressThrottled(int done, int fail, int total, bool force = true)
        {
            long now = DateTime.UtcNow.Ticks;
            long last = Interlocked.Read(ref _lastProgressTicks);
            if (!force && now - last < 80 * TimeSpan.TicksPerMillisecond) return;
            if (Interlocked.CompareExchange(ref _lastProgressTicks, now, last) != last) return;
            _sink.UpdateProgress(done, fail, total);
        }

        // ---- EPUB ----

        void BuildEpub(NovelToc toc, DownloadResult result)
        {
            var entries = new List<(string name, byte[] data)>();
            var htmlNames = new List<string>(result.Episodes.Length);
            var imagePaths = new List<string>();     // global
            var imageExts = new List<string>();
            var imageMimes = new List<string>();
            // 各話の data-i → global index マップ
            var epImageMaps = new List<List<int>>(result.Episodes.Length);
            int globalImg = 0;

            for (int ei = 0; ei < result.Episodes.Length; ei++)
            {
                var ep = result.Episodes[ei];
                var body = result.Bodies[ei] ?? new EpisodeBody();
                var localMap = new List<int>();
                epImageMaps.Add(localMap);

                // 本文の挿絵を global 番号に割り当て、一旦 __EXT__ で保持
                string bodyHtml = body.Body;
                if (_opts.DownloadImage && body.Images.Count > 0)
                {
                    bodyHtml = Regex.Replace(bodyHtml, @"<img class=""narou-illust"" data-i=""(\d+)""[^>]*/?>", m =>
                    {
                        int ln = int.Parse(m.Groups[1].Value) - 1;
                        if (ln < 0 || ln >= body.Images.Count)
                            return "";
                        string url = body.Images[ln];
                        int g = ++globalImg;
                        localMap.Add(g);
                        string path = Path.Combine(_workDir, $"img_{g}.bin");
                        imagePaths.Add(path);
                        imageExts.Add("jpg"); imageMimes.Add("image/jpeg");
                        // url は後で使うため一時保持: imagePaths と並行で url を保持したいが簡略化
                        _pendingImageUrls.Add(path, url);
                        return $"<img alt=\"{g}\" src=\"../Images/{g}.__EXT__\" width=\"100%\"/>";
                    });
                }
                else
                {
                    // 画像DLしない場合は挿絵を除去
                    bodyHtml = Regex.Replace(bodyHtml, @"<img class=""narou-illust""[^>]*/?>", "");
                }

                string htmlName = $"{(ei + 1):D4}.html";
                htmlNames.Add(htmlName);

                var sb = new StringBuilder();
                sb.Append(EpubTemplate.chapter);
                sb.Append("<h1>").Append(HttpUtility.HtmlEncode(ep.Subtitle)).Append("</h1>\n");
                if (!string.IsNullOrEmpty(body.Introduction))
                    sb.Append("<div class=\"introduction\">").Append(NovelHtml.EnsureXhtml(body.Introduction)).Append("</div>\n");
                if (!string.IsNullOrEmpty(bodyHtml))
                    sb.Append(NovelHtml.EnsureXhtml(bodyHtml)).Append("\n");
                if (!string.IsNullOrEmpty(body.Postscript))
                    sb.Append("<hr/><div class=\"postscript\">").Append(NovelHtml.EnsureXhtml(body.Postscript)).Append("</div>\n");
                sb.Append("</body>\n</html>\n");

                entries.Add(($"OEBPS/Text/chapter{htmlName}", Encoding.UTF8.GetBytes(sb.ToString())));
            }

            // カバー
            string coverPath = null, coverExt = "jpg", coverMime = "image/jpeg";
            bool hasCover = _opts.DownloadImage && !string.IsNullOrEmpty(toc.CoverUrl);
            if (hasCover)
            {
                coverPath = Path.Combine(_workDir, "cover.bin");
                DownloadImageFile(toc.CoverUrl, coverPath, Lang.T("cover"));
                if (File.Exists(coverPath)) DetectImageType(coverPath, out coverExt, out coverMime);
                else hasCover = false;
            }

            // 挿絵DL
            int imgDone = 0;
            if (imagePaths.Count > 0 && !_sink.CancelRequested && !_hadFatalError)
            {
                _sink.BeginProgress(Lang.T("phase_images"), imagePaths.Count);
                imgDone = DownloadImages(imagePaths, imageExts, imageMimes);
            }
            _sink.EndProgress(Lang.T("phase_images"),
                imgDone, imagePaths.Count - imgDone, imagePaths.Count, _sink.CancelRequested, _hadFatalError);

            // 各話HTMLの __EXT__ を実拡張子に置換
            for (int ei = 0; ei < entries.Count; ei++)
            {
                var (n, d) = entries[ei];
                string s = Encoding.UTF8.GetString(d);
                var map = epImageMaps[ei];
                s = Regex.Replace(s, @"src=""\.\./Images/(\d+)\.__EXT__""", m =>
                {
                    int g = int.Parse(m.Groups[1].Value);
                    int pos = map.IndexOf(g);
                    if (pos < 0 || pos >= imageExts.Count) return $"src=\"../Images/{g}.jpg\"";
                    return $"src=\"../Images/{g}.{imageExts[pos]}\"";
                });
                entries[ei] = (n, Encoding.UTF8.GetBytes(s));
            }

            string titleEnc = HttpUtility.HtmlEncode(toc.Title);
            string authorEnc = HttpUtility.HtmlEncode(toc.Author);

            var ncx = new StringBuilder();
            ncx.Append(EpubTemplate.toc);
            ncx.Append("<text>").Append(titleEnc).Append("</text>\n</docTitle>\n<navMap>\n");
            for (int i = 0; i < result.Episodes.Length; i++)
            {
                string label = result.Episodes[i].Subtitle;
                if (!string.IsNullOrEmpty(result.Episodes[i].Chapter))
                    label = result.Episodes[i].Chapter + " - " + label;
                ncx.Append($"<navPoint id=\"navPoint-{i + 1}\" playOrder=\"{i + 1}\">\n")
                   .Append("<navLabel>\n<text>").Append(HttpUtility.HtmlEncode(label)).Append("</text>\n</navLabel>\n")
                   .Append("<content src=\"Text/chapter").Append(htmlNames[i]).Append("\" />\n</navPoint>\n");
            }
            ncx.Append("</navMap>\n</ncx>\n");

            var opf = new StringBuilder();
            opf.Append(EpubTemplate.content1);
            opf.Append($"<dc:identifier id=\"BookId\" opf:scheme=\"NarouURL\">{HttpUtility.HtmlEncode(_url)}</dc:identifier>\n");
            opf.Append("<dc:title>").Append(titleEnc).Append("</dc:title>\n");
            opf.Append($"<dc:language>{_adapter.Language}</dc:language>\n");
            if (!string.IsNullOrEmpty(toc.Author))
                opf.Append("<dc:creator opf:role=\"aut\">").Append(authorEnc).Append("</dc:creator>\n");
            opf.Append($"<dc:date>{DateTime.UtcNow:yyyy-MM-dd}</dc:date>\n");
            if (hasCover)
                opf.Append("<meta name=\"cover\" content=\"cover-img\"/>\n");
            opf.Append(EpubTemplate.content2_head);
            if (hasCover)
            {
                opf.Append($"<item id=\"cover.html\" href=\"Text/cover.html\" media-type=\"application/xhtml+xml\"/>\n");
                opf.Append($"<item id=\"cover-img\" href=\"Images/cover.{coverExt}\" media-type=\"{coverMime}\"/>\n");
            }
            for (int i = 0; i < htmlNames.Count; i++)
                opf.Append($"<item id=\"chapter{htmlNames[i]}\" href=\"Text/chapter{htmlNames[i]}\" media-type=\"application/xhtml+xml\"/>\n");
            for (int i = 0; i < imagePaths.Count; i++)
                opf.Append($"<item id=\"img{i + 1}\" href=\"Images/{i + 1}.{imageExts[i]}\" media-type=\"{imageMimes[i]}\"/>\n");
            opf.Append("</manifest>\n<spine toc=\"ncx\">\n");
            if (hasCover) opf.Append("<itemref idref=\"cover.html\"/>\n");
            for (int i = 0; i < htmlNames.Count; i++)
                opf.Append($"<itemref idref=\"chapter{htmlNames[i]}\"/>\n");
            opf.Append("</spine>\n");
            if (hasCover)
                opf.Append("<guide>\n<reference type=\"cover\" title=\"Cover\" href=\"Text/cover.html\"/>\n</guide>\n");
            opf.Append("</package>\n");

            if (File.Exists(_opts.OutputPath)) File.Delete(_opts.OutputPath);
            var now = DateTimeOffset.Now;
            using (var fs = new FileStream(_opts.OutputPath, FileMode.Create, FileAccess.Write))
            using (var zip = new EpubZipWriter(fs, _opts.Compress))
            {
                zip.AddEntry("mimetype", "application/epub+zip", now);
                zip.AddEntry("META-INF/container.xml", EpubTemplate.container, now);
                zip.AddEntry("OEBPS/Styles/sgc-toc.css", EpubTemplate.sgctoc, now);
                zip.AddEntry("OEBPS/Styles/Stylesheet.css", EpubTemplate.Stylesheet(_opts.Vertical, _opts.Gothic), now);
                if (hasCover)
                    zip.AddEntry("OEBPS/Text/cover.html", EpubTemplate.cover.Replace("__COVER_EXT__", coverExt), now);
                if (hasCover && File.Exists(coverPath))
                    zip.AddEntry($"OEBPS/Images/cover.{coverExt}", File.ReadAllBytes(coverPath), now);
                for (int i = 0; i < imagePaths.Count; i++)
                    if (File.Exists(imagePaths[i]))
                        zip.AddEntry($"OEBPS/Images/{i + 1}.{imageExts[i]}", File.ReadAllBytes(imagePaths[i]), now);
                foreach (var entry in entries)
                    zip.AddEntry(entry.name, entry.data, now);
                zip.AddEntry("OEBPS/toc.ncx", ncx.ToString(), now);
                zip.AddEntry("OEBPS/content.opf", opf.ToString(), now);
            }
        }

        readonly Dictionary<string, string> _pendingImageUrls = new Dictionary<string, string>();

        int DownloadImages(List<string> paths, List<string> exts, List<string> mimes)
        {
            int done = 0;
            for (int i = 0; i < paths.Count; i += _opts.ThreadNum)
            {
                if (_sink.CancelRequested || _hadFatalError) break;
                int remain = paths.Count - i;
                int limit = Math.Min(_opts.ThreadNum, remain);
                var threads = new Thread[limit];
                for (int j = 0; j < limit; j++)
                {
                    int idx = i + j;
                    string path = paths[idx];
                    threads[j] = new Thread(() =>
                    {
                        string url = _pendingImageUrls[path];
                        if (DownloadImageFile(url, path, Lang.T("illustration")))
                        {
                            if (DetectImageType(path, out string e, out string m)) { exts[idx] = e; mimes[idx] = m; }
                            Interlocked.Increment(ref done);
                            _sink.InsertAboveProgress($"  ✓ {Lang.T("illustration")} {Path.GetFileNameWithoutExtension(path)}");
                        }
                        else
                        {
                            _sink.InsertAboveProgress($"  ✗ {Lang.T("illustration")} {Path.GetFileNameWithoutExtension(path)}");
                            if (_stopOnError) _hadFatalError = true;
                        }
                        UpdateProgressThrottled(done, paths.Count - done, paths.Count);
                    });
                    threads[j].Start();
                }
                for (int j = 0; j < limit; j++) threads[j].Join();
                if (_opts.Interval > 0 && !(_sink.CancelRequested || _hadFatalError))
                    Thread.Sleep((int)(_opts.Interval * 1000));
            }
            return done;
        }

        bool DownloadImageFile(string url, string path, string label)
        {
            if (string.IsNullOrEmpty(url)) return false;
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                url = "https:" + url;
            for (int attempt = 0; attempt <= _retryCount; attempt++)
            {
                if (_sink.CancelRequested || _hadFatalError) return false;
                try
                {
                    byte[] data = Http.GetBytes(url);
                    if (data == null || data.Length == 0) throw new Exception();
                    File.WriteAllBytes(path, data);
                    return true;
                }
                catch
                {
                    try { if (File.Exists(path)) File.Delete(path); } catch { }
                    if (attempt >= _retryCount) return false;
                    _sink.InsertAboveProgress(Lang.T("chapter_retry", attempt + 1, _retryCount).TrimEnd('\r', '\n'));
                }
            }
            return false;
        }

        // ---- TXT ----

        void BuildTxt(NovelToc toc, DownloadResult result)
        {
            using (var file = new StreamWriter(_opts.OutputPath, false, Encoding.UTF8))
            {
                file.WriteLine(toc.Title);
                file.WriteLine();
                for (int ei = 0; ei < result.Episodes.Length; ei++)
                {
                    var ep = result.Episodes[ei];
                    var body = result.Bodies[ei];
                    file.WriteLine(ep.Subtitle);
                    file.WriteLine();
                    if (body == null) { file.WriteLine(); continue; }
                    WriteSection(file, body.Introduction, _opts.RemoveBlank, _opts.KeepHtml);
                    WriteSection(file, body.Body, _opts.RemoveBlank, _opts.KeepHtml);
                    WriteSection(file, body.Postscript, _opts.RemoveBlank, _opts.KeepHtml);
                    file.WriteLine();
                }
            }
        }

        static void WriteSection(StreamWriter file, string html, bool removeBlank, bool keepHtml)
        {
            if (string.IsNullOrEmpty(html)) return;
            if (!keepHtml)
            {
                file.WriteLine(NovelHtml.ToText(html, removeBlank));
            }
            else
            {
                // HTML維持: タグは残しつつ改行だけ整える
                var s = Regex.Replace(html, @"</p\s*>", "\n", RegexOptions.IgnoreCase);
                s = Regex.Replace(s, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
                file.WriteLine(s.Trim());
            }
            file.WriteLine();
        }

        internal static bool DetectImageType(string path, out string ext, out string mime)
        {
            ext = "jpg"; mime = "image/jpeg";
            try
            {
                byte[] head = new byte[16];
                int n;
                using (var fs = File.OpenRead(path))
                    n = fs.Read(head, 0, head.Length);
                if (n >= 8 && head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47
                    && head[4] == 0x0D && head[5] == 0x0A && head[6] == 0x1A && head[7] == 0x0A)
                { ext = "png"; mime = "image/png"; return true; }
                if (n >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
                { ext = "jpg"; mime = "image/jpeg"; return true; }
                if (n >= 6 && head[0] == 0x47 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x38
                    && (head[4] == 0x37 || head[4] == 0x39) && head[5] == 0x61)
                { ext = "gif"; mime = "image/gif"; return true; }
                if (n >= 12 && head[0] == 0x52 && head[1] == 0x49 && head[2] == 0x46 && head[3] == 0x46
                    && head[8] == 0x57 && head[9] == 0x45 && head[10] == 0x42 && head[11] == 0x50)
                { ext = "webp"; mime = "image/webp"; return true; }
                return false;
            }
            catch { return false; }
        }
    }
}
