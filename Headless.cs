using NarouDownloader.Sites;
using System;
using System.Globalization;
using System.IO;

namespace NarouDownloader
{
    /// <summary>
    /// コンソール(無頭)モード。GUIを起動せずに1作品をダウンロードする。
    /// 使い方: NarouDownloader --url &lt;URL&gt; [options]
    /// </summary>
    internal static class Headless
    {
        public static void PrintUsage()
        {
            Console.WriteLine("NarouDownloader (headless)");
            Console.WriteLine("usage: NarouDownloader --url <NOVEL_URL> [options]");
            Console.WriteLine("options:");
            Console.WriteLine("  --out <path>        出力ファイルパス（省略時は自動）");
            Console.WriteLine("  --dir <path>        出力ディレクトリ（ファイル名は自動）");
            Console.WriteLine("  --epub / --txt      出力形式（既定：epub）");
            Console.WriteLine("  --threads <n>       並列スレッド数（既定：5）");
            Console.WriteLine("  --interval <sec>    バッチ間隔秒（既定：0）");
            Console.WriteLine("  --retry <n>         リトライ回数（既定：3）");
            Console.WriteLine("  --from <n>          開始章");
            Console.WriteLine("  --to <n>            終了章");
            Console.WriteLine("  --no-image          画像をダウンロードしない");
            Console.WriteLine("  --no-compress       EPUBを圧縮しない");
            Console.WriteLine("  --keep-html         HTMLを保持（TXT時）");
            Console.WriteLine("  --strip-blanks      空行を除去（TXT時）");
            Console.WriteLine("  --stop-on-error     エラー時に中断");
            Console.WriteLine("  --lang <code>       表示言語（ja/en/zh-CN/zh-TW/ko/vi/th/id、既定：ja）");
            Console.WriteLine("  --cookie <str>      全リクエストに追加するCookie（例：cf_clearance=...）");
            Console.WriteLine("                        ※ハーメルン等Cloudflare保護下のサイトで必要な場合あり");
            Console.WriteLine("  --vertical          EPUBを縦書きで出力する（既定：有効）");
            Console.WriteLine("  --horizontal        EPUBを横書きで出力する");
            Console.WriteLine("  --gothic            ゴシック体で出力する（既定：無効）");
            Console.WriteLine("  --mincho            明朝体で出力する（既定：有効）");
            Console.WriteLine("  --list-sites        対応サイト一覧を表示");
            Console.WriteLine();
            Console.WriteLine("対応サイト:");
            foreach (var a in SiteRegistry.All)
                Console.WriteLine("  " + a.Name);
        }

        public static bool Run(string[] args)
        {
            var opts = ParseArgs(args);
            if (opts == null) return false;

            if (opts.ListSites)
            {
                Console.WriteLine("対応サイト:");
                foreach (var a in SiteRegistry.All)
                    Console.WriteLine("  " + a.Name);
                return true;
            }

            if (string.IsNullOrEmpty(opts.Url))
            {
                PrintUsage();
                return false;
            }

            // 言語設定
            if (!string.IsNullOrEmpty(opts.LangCode))
            {
                foreach (var c in Lang.Codes)
                    if (c.Equals(opts.LangCode, StringComparison.OrdinalIgnoreCase)) { Lang.Current = c; break; }
            }
            else Lang.Current = Lang.Ja;

            if (!string.IsNullOrEmpty(opts.Cookie))
                Http.ExtraCookie = opts.Cookie;

            var adapter = SiteRegistry.Find(opts.Url);
            if (adapter == null)
            {
                Console.Error.WriteLine("未対応のURL、またはURL形式が違います: " + opts.Url);
                Console.Error.WriteLine("対応サイトは --list-sites で確認してください。");
                return false;
            }

            Console.WriteLine("サイト: " + adapter.Name);
            var sink = new ConsoleProgressSink();
            var engineOpts = new DownloadOptions
            {
                SaveAsEpub = opts.SaveAsEpub,
                RemoveBlank = opts.StripBlanks,
                KeepHtml = opts.KeepHtml,
                Compress = opts.Compress,
                DownloadImage = opts.DownloadImage,
                StopOnError = opts.StopOnError,
                Vertical = opts.Vertical,
                Gothic = opts.Gothic,
                FromChecked = opts.From.HasValue,
                ToChecked = opts.To.HasValue,
                FromN = opts.From ?? 1,
                ToN = opts.To ?? 1,
                Retry = opts.Retry,
                ThreadNum = opts.Threads,
                Interval = opts.Interval,
            };

            // 出力パス解決(目次は後で engine に再利用させる)
            NovelToc preload = null;
            string targetPath = opts.OutPath;
            if (string.IsNullOrEmpty(targetPath))
            {
                preload = adapter.FetchToc(opts.Url);
                string title = string.IsNullOrEmpty(preload?.Title) ? UrlUtil.DeriveNovelId(opts.Url) : preload.Title;
                foreach (char c in Path.GetInvalidFileNameChars()) title = title.Replace(c, '_');
                string dir = string.IsNullOrEmpty(opts.OutDir) ? Directory.GetCurrentDirectory() : opts.OutDir;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string ext = opts.SaveAsEpub ? ".epub" : ".txt";
                targetPath = Path.Combine(dir, title + ext);
            }
            engineOpts.OutputPath = targetPath;
            Console.WriteLine("出力: " + targetPath);

            var engine = new NovelDownloader(adapter, opts.Url, engineOpts, sink);
            if (preload != null) engine.PreloadedToc = preload;
            bool ok = engine.Run();
            Console.WriteLine();
            Console.WriteLine(ok ? "完了しました。" : "失敗しました。");
            return ok;
        }

        class HeadlessOptions
        {
            public string Url;
            public string OutPath;
            public string OutDir;
            public bool SaveAsEpub = true;
            public int Threads = 5;
            public float Interval = 0;
            public int Retry = 3;
            public int? From, To;
            public bool DownloadImage = true;
            public bool Compress = true;
            public bool KeepHtml, StripBlanks, StopOnError;
            public bool ListSites;
            public string LangCode;
            public string Cookie;
            public bool Vertical = true;  // 既定は縦書き
            public bool Gothic = false;   // 既定は明朝体
        }

        static HeadlessOptions ParseArgs(string[] args)
        {
            var o = new HeadlessOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string next() => (i + 1 < args.Length) ? args[++i] : null;
                switch (a)
                {
                    case "-h":
                    case "--help":
                    case "/?":
                        PrintUsage();
                        return null;
                    case "--list-sites":
                        o.ListSites = true; break;
                    case "--url": o.Url = next(); break;
                    case "--out": o.OutPath = next(); break;
                    case "--dir": o.OutDir = next(); break;
                    case "--epub": o.SaveAsEpub = true; break;
                    case "--txt": o.SaveAsEpub = false; break;
                    case "--threads": o.Threads = ParseInt(next(), 5); break;
                    case "--interval": o.Interval = ParseFloat(next(), 0); break;
                    case "--retry": o.Retry = ParseInt(next(), 3); break;
                    case "--from": o.From = ParseInt(next(), 1); break;
                    case "--to": o.To = ParseInt(next(), 1); break;
                    case "--no-image": o.DownloadImage = false; break;
                    case "--no-compress": o.Compress = false; break;
                    case "--compress": o.Compress = true; break;
                    case "--keep-html": o.KeepHtml = true; break;
                    case "--strip-blanks": o.StripBlanks = true; break;
                    case "--stop-on-error": o.StopOnError = true; break;
                    case "--lang": o.LangCode = next(); break;
                    case "--cookie": o.Cookie = next(); break;
                    case "--vertical": o.Vertical = true; break;
                    case "--horizontal": o.Vertical = false; break;
                    case "--gothic": o.Gothic = true; break;
                    case "--mincho": o.Gothic = false; break;
                    default:
                        if (string.IsNullOrEmpty(o.Url) && a.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                            o.Url = a;
                        else
                            Console.Error.WriteLine("不明な引数: " + a);
                        break;
                }
            }
            return o;
        }

        static int ParseInt(string s, int def)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        static float ParseFloat(string s, float def)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        /// <summary>コンソール向け IProgressSink。進捗行を\rで上書き更新。</summary>
        class ConsoleProgressSink : IProgressSink
        {
            volatile bool _cancel;
            string _header;
            int _total, _done, _fail;
            int _progressLineLen;
            bool _inProgress;

            public bool CancelRequested => _cancel;

            public ConsoleProgressSink()
            {
                Console.CancelKeyPress += (s, e) => { _cancel = true; e.Cancel = true; };
            }

            public void Log(string message)
            {
                if (_inProgress) { Console.WriteLine(); _inProgress = false; }
                Console.Write(message);
            }

            public void BeginProgress(string header, int total)
            {
                _header = header; _total = total; _done = 0; _fail = 0;
                Console.WriteLine(header);
                _inProgress = true;
                WriteProgressLine();
            }

            public void UpdateProgress(int done, int fail, int total)
            {
                _done = done; _fail = fail; _total = total;
                if (_inProgress) WriteProgressLine();
            }

            public void InsertAboveProgress(string line)
            {
                if (_inProgress)
                {
                    // 進捗行を消してから挿入行を書き、進捗行を再描画
                    Console.Write("\r" + new string(' ', Math.Max(_progressLineLen, line.Length + 2)) + "\r");
                }
                Console.WriteLine(line);
                if (_inProgress) WriteProgressLine();
            }

            public void EndProgress(string label, int done, int fail, int total, bool cancelled, bool hadError)
            {
                _done = done; _fail = fail; _total = total;
                string summary = cancelled
                    ? Lang.T("progress_summary_cancel", label, done, fail, total)
                    : Lang.T("progress_summary_done", label, done, fail, total);
                if (_inProgress)
                {
                    Console.Write("\r" + new string(' ', _progressLineLen) + "\r");
                    _inProgress = false;
                }
                Console.WriteLine(summary);
            }

            void WriteProgressLine()
            {
                int processed = _done + _fail;
                int width = 20;
                string bar;
                if (_total <= 0) bar = "[" + new string('░', width) + "]";
                else
                {
                    int filled = (int)Math.Round((double)processed / _total * width);
                    if (filled > width) filled = width;
                    bar = "[" + new string('█', filled) + new string('░', width - filled) + "]";
                }
                string line = $"{bar} [{processed}/{_total}] {Lang.T("progress_tail", _done, _fail)}";
                Console.Write("\r" + line);
                _progressLineLen = line.Length;
            }
        }
    }
}
