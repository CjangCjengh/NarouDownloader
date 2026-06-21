using NarouDownloader.Sites;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NarouDownloader
{
    public partial class MainWin : Form, IProgressSink
    {
        public MainWin()
        {
            InitializeComponent();
            this.SizeChanged += (s, e) => Lang.Relayout(this);

            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            string lang = Lang.Ja;
            if (File.Exists("config.json"))
            {
                var cfg = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText("config.json"));
                if (cfg.ContainsKey("language")) lang = cfg["language"] as string ?? Lang.Ja;
                ApplyLanguage(lang);
                if (cfg.ContainsKey("thread_num")) ThreadNum.Value = Convert.ToDecimal(cfg["thread_num"]);
                if (cfg.ContainsKey("interval_num")) IntervalNum.Value = Convert.ToDecimal(cfg["interval_num"]);
                if (cfg.ContainsKey("output_dir")) OutputDirText.Text = cfg["output_dir"] as string ?? "";
                if (cfg.ContainsKey("include_notice")) NoticeCheck.Checked = Convert.ToBoolean(cfg["include_notice"]);
                if (cfg.ContainsKey("remove_blank")) RemoveBlankCheck.Checked = Convert.ToBoolean(cfg["remove_blank"]);
                if (cfg.ContainsKey("keep_html")) KeepHtmlCheck.Checked = Convert.ToBoolean(cfg["keep_html"]);
                if (cfg.ContainsKey("retry_num")) RetryNum.Value = Convert.ToDecimal(cfg["retry_num"]);
                if (cfg.ContainsKey("compress")) CompressCheck.Checked = Convert.ToBoolean(cfg["compress"]);
                if (cfg.ContainsKey("download_image")) DownloadImageCheck.Checked = Convert.ToBoolean(cfg["download_image"]);
                if (cfg.ContainsKey("stop_on_error")) StopOnErrorCheck.Checked = Convert.ToBoolean(cfg["stop_on_error"]);
                if (cfg.ContainsKey("include_novel_no")) IncludeNovelNoCheck.Checked = Convert.ToBoolean(cfg["include_novel_no"]);
                if (cfg.ContainsKey("include_chapter_range")) IncludeChapterRangeCheck.Checked = Convert.ToBoolean(cfg["include_chapter_range"]);
                if (cfg.ContainsKey("vertical")) VerticalCheck.Checked = Convert.ToBoolean(cfg["vertical"]);
                if (cfg.ContainsKey("gothic")) GothicCheck.Checked = Convert.ToBoolean(cfg["gothic"]);
                if (cfg.ContainsKey("cookie")) CookieText.Text = cfg["cookie"] as string ?? "";
            }
            else
                ApplyLanguage(lang);

            Http.ExtraCookie = CookieText.Text.Trim();
        }

        void ApplyLanguage(string lang)
        {
            int idx = System.Array.IndexOf(Lang.Codes, lang);
            LanguageBox.SelectedIndex = idx >= 0 ? idx : 0;
            Lang.Apply(this, idx >= 0 ? lang : Lang.Ja);
        }

        private void LanguageBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idx = LanguageBox.SelectedIndex;
            if (idx < 0 || idx >= Lang.Codes.Length) idx = 0;
            Lang.Apply(this, Lang.Codes[idx]);
        }

        // ---- 状態 ----
        private volatile bool _running;
        private volatile bool _cancelRequested;
        private readonly List<DownloadJob> _queue = new List<DownloadJob>();
        private bool _queueRunning;

        private class DownloadJob
        {
            public string url;
            public ISiteAdapter adapter;
            public string title;
            public string novelId;     // URL末尾の識別子(ファイル名用)
            public bool saveAsEpub, includeNotice, removeBlank, keepHtml, compress, downloadImage, stopOnError;
            public bool includeNovelNoInName, includeChapterRangeInName;
            public bool fromChecked, toChecked;
            public int fromN, toN;
            public int retry, threadNum;
            public float interval;
            public string outputDir;
            public string cookie;
            public bool vertical;
            public bool gothic;
            public string targetPath;
            // 取得済み目次(タイトル解決時に取得したものを本番で再利用)
            public NovelToc preloadedToc;
        }

        // ---- IProgressSink (ConsoleBoxベース、進捗行を1行で更新) ----
        private int _progress_total, _progress_done, _progress_fail;
        private int _lastLineStart = -1;

        public bool CancelRequested => _cancelRequested;

        public void Log(string message)
        {
            if (InvokeRequired) { Invoke(new Action(() => Log(message))); return; }
            ConsoleBox.AppendText(message);
            _lastLineStart = -1;
            ConsoleBox.SelectionStart = ConsoleBox.TextLength;
            ConsoleBox.ScrollToCaret();
        }

        public void BeginProgress(string header, int total)
        {
            if (InvokeRequired) { Invoke(new Action(() => BeginProgress(header, total))); return; }
            _progress_total = total;
            _progress_done = 0;
            _progress_fail = 0;
            ConsoleBox.AppendText(header + "\r\n");
            _lastLineStart = ConsoleBox.TextLength;
            ConsoleBox.AppendText(BuildProgressLine());
            ConsoleBox.SelectionStart = ConsoleBox.TextLength;
            ConsoleBox.ScrollToCaret();
        }

        public void UpdateProgress(int done, int fail, int total)
        {
            _progress_done = done;
            _progress_fail = fail;
            _progress_total = total;
            string line = BuildProgressLine();
            if (InvokeRequired) BeginInvoke(new Action(() => ReplaceLastLine(line)));
            else ReplaceLastLine(line);
        }

        public void InsertAboveProgress(string line)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => InsertAboveProgress(line))); return; }
            if (_lastLineStart < 0)
            {
                ConsoleBox.AppendText(line + "\r\n");
                ConsoleBox.SelectionStart = ConsoleBox.TextLength;
                ConsoleBox.ScrollToCaret();
                return;
            }
            string progressLine = BuildProgressLine();
            int start = _lastLineStart;
            int len = ConsoleBox.TextLength - start;
            ConsoleBox.Select(start, len);
            ConsoleBox.SelectedText = line + "\r\n" + progressLine;
            _lastLineStart = start + line.Length + 2;
            ConsoleBox.SelectionStart = ConsoleBox.TextLength;
            ConsoleBox.ScrollToCaret();
        }

        public void EndProgress(string label, int done, int fail, int total, bool cancelled, bool hadError)
        {
            if (InvokeRequired) { Invoke(new Action(() => EndProgress(label, done, fail, total, cancelled, hadError))); return; }
            _progress_done = done; _progress_fail = fail; _progress_total = total;
            string summary = cancelled
                ? Lang.T("progress_summary_cancel", label, done, fail, total)
                : Lang.T("progress_summary_done", label, done, fail, total);
            ReplaceLastLine(summary);
            ConsoleBox.AppendText("\r\n");
            _lastLineStart = -1;
            ConsoleBox.SelectionStart = ConsoleBox.TextLength;
            ConsoleBox.ScrollToCaret();
        }

        string BuildProgressLine()
        {
            int done = _progress_done, fail = _progress_fail, total = _progress_total;
            int processed = done + fail;
            int width = 20;
            string bar = total <= 0 ? $"[{new string('░', width)}]"
                : $"[{new string('█', Math.Min(width, (int)Math.Round((double)processed / total * width)))}{new string('░', Math.Max(0, width - (int)Math.Round((double)processed / total * width)))}]";
            return $"{bar} [{processed}/{total}] {Lang.T("progress_tail", done, fail)}";
        }

        void ReplaceLastLine(string text)
        {
            int start = _lastLineStart >= 0 ? _lastLineStart : ConsoleBox.TextLength;
            int len = ConsoleBox.TextLength - start;
            ConsoleBox.Select(start, len);
            ConsoleBox.SelectedText = text;
            ConsoleBox.SelectionStart = ConsoleBox.TextLength;
            ConsoleBox.ScrollToCaret();
        }

        // ---- UI → Job ----
        private DownloadJob BuildJobFromUI()
        {
            string url = (NovelNoText.Text ?? "").Trim();
            var adapter = SiteRegistry.Find(url);
            if (adapter == null)
            {
                Log(Lang.T("fetch_fail"));
                return null;
            }
            return new DownloadJob
            {
                url = url,
                adapter = adapter,
                novelId = UrlUtil.DeriveNovelId(url),
                saveAsEpub = EpubButton.Checked,
                includeNotice = NoticeCheck.Checked,
                removeBlank = RemoveBlankCheck.Checked,
                keepHtml = KeepHtmlCheck.Checked,
                compress = CompressCheck.Checked,
                downloadImage = DownloadImageCheck.Checked,
                stopOnError = StopOnErrorCheck.Checked,
                includeNovelNoInName = IncludeNovelNoCheck.Checked,
                includeChapterRangeInName = IncludeChapterRangeCheck.Checked,
                fromChecked = FromCheck.Checked,
                toChecked = ToCheck.Checked,
                fromN = (int)FromNum.Value,
                toN = (int)ToNum.Value,
                retry = (int)RetryNum.Value,
                threadNum = (int)ThreadNum.Value,
                interval = (float)IntervalNum.Value,
                outputDir = OutputDirText.Text.Trim(),
                cookie = CookieText.Text.Trim(),
                vertical = VerticalCheck.Checked,
                gothic = GothicCheck.Checked,
            };
        }

        private bool ResolveTargetPath(DownloadJob job, bool askIfMissing)
        {
            string ext = job.saveAsEpub ? ".epub" : ".txt";
            if (!string.IsNullOrEmpty(job.outputDir) && Directory.Exists(job.outputDir))
            {
                if (job.preloadedToc == null)
                    job.preloadedToc = job.adapter.FetchToc(job.url);
                string title = job.preloadedToc?.Title;
                if (string.IsNullOrEmpty(title)) title = job.novelId;
                foreach (char c in Path.GetInvalidFileNameChars()) title = title.Replace(c, '_');
                job.title = title;
                if (job.includeNovelNoInName) title = $"{job.novelId}_{title}";
                if (job.includeChapterRangeInName && (job.fromChecked || job.toChecked))
                {
                    int fromN = job.fromChecked ? job.fromN : 1;
                    string toN = job.toChecked ? job.toN.ToString() : "end";
                    title = $"{title}_{fromN}-{toN}";
                }
                job.targetPath = Path.Combine(job.outputDir, title + ext);
                return true;
            }
            if (!askIfMissing) return false;
            string targetPath = null;
            using (var sfd = new SaveFileDialog { Filter = job.saveAsEpub ? "|*.epub" : "|*.txt" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                    targetPath = sfd.FileName;
            }
            if (targetPath == null) return false;
            job.targetPath = targetPath;
            if (string.IsNullOrEmpty(job.title))
                job.title = Path.GetFileNameWithoutExtension(targetPath);
            return true;
        }

        // ---- 単体ダウンロード ----
        private void DownloadButton_Click(object sender, EventArgs e)
        {
            if (_running)
            {
                _cancelRequested = true;
                DownloadButton.Enabled = false;
                DownloadButton.Text = Lang.T("btn_stopping");
                return;
            }
            var job = BuildJobFromUI();
            if (job == null) return;
            if (!ResolveTargetPath(job, askIfMissing: true)) return;
            StartSingleJob(job, onAllDone: null);
        }

        private void StartSingleJob(DownloadJob job, Action onAllDone)
        {
            _running = true;
            _cancelRequested = false;
            DownloadButton.Text = Lang.T("btn_stop");
            Task.Run(() =>
            {
                try
                {
                    var opts = JobToOptions(job);
                    var engine = new NovelDownloader(job.adapter, job.url, opts, this);
                    engine.PreloadedToc = job.preloadedToc;
                    engine.Run();
                }
                finally
                {
                    Invoke(new Action(() =>
                    {
                        _running = false;
                        DownloadButton.Enabled = true;
                        DownloadButton.Text = Lang.T("btn_download");
                        onAllDone?.Invoke();
                        _cancelRequested = false;
                    }));
                }
            });
        }

        static DownloadOptions JobToOptions(DownloadJob job)
        {
            Http.ExtraCookie = job.cookie;
            return new DownloadOptions
            {
                SaveAsEpub = job.saveAsEpub,
                RemoveBlank = job.removeBlank,
                KeepHtml = job.keepHtml,
                Compress = job.compress,
                DownloadImage = job.downloadImage,
                StopOnError = job.stopOnError,
                IncludeNovelNoInName = job.includeNovelNoInName,
                IncludeChapterRangeInName = job.includeChapterRangeInName,
                Vertical = job.vertical,
                Gothic = job.gothic,
                FromChecked = job.fromChecked,
                ToChecked = job.toChecked,
                FromN = job.fromN,
                ToN = job.toN,
                Retry = job.retry,
                ThreadNum = job.threadNum,
                Interval = job.interval,
                OutputPath = job.targetPath,
            };
        }

        // ---- フォルダ選択 ----
        private void OutputDirButton_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog
            {
                Description = Lang.T("folder_select"),
                SelectedPath = OutputDirText.Text
            })
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                    OutputDirText.Text = fbd.SelectedPath;
            }
        }

        // ---- キュー ----
        private void AddToListButton_Click(object sender, EventArgs e)
        {
            var job = BuildJobFromUI();
            if (job == null) return;
            foreach (var existing in _queue)
            {
                if (existing.url == job.url &&
                    existing.fromChecked == job.fromChecked && existing.toChecked == job.toChecked &&
                    existing.fromN == job.fromN && existing.toN == job.toN &&
                    existing.saveAsEpub == job.saveAsEpub)
                {
                    Log(Lang.T("queue_dup", FormatJobLabel(job)));
                    return;
                }
            }
            if (string.IsNullOrEmpty(job.title))
            {
                var toc = job.adapter.FetchToc(job.url);
                job.preloadedToc = toc;
                string fetched = toc?.Title;
                job.title = string.IsNullOrEmpty(fetched) ? job.novelId : fetched;
            }
            _queue.Add(job);
            DownloadList.Items.Add(FormatJobLabel(job));
            Log(Lang.T("queue_added", FormatJobLabel(job)));
        }

        static string FormatJobLabel(DownloadJob job)
        {
            string range;
            if (job.fromChecked || job.toChecked)
            {
                string a = job.fromChecked ? job.fromN.ToString() : "1";
                string b = job.toChecked ? job.toN.ToString() : "end";
                range = $"  ({a}-{b})";
            }
            else range = "";
            string ext = job.saveAsEpub ? "epub" : "txt";
            string title = string.IsNullOrEmpty(job.title) ? job.novelId : job.title;
            return $"[{job.adapter.Name}] {title}{range}  ·  {ext}";
        }

        private void QueueDeleteAllButton_Click(object sender, EventArgs e)
        {
            if (_queueRunning || _running) return;
            _queue.Clear();
            DownloadList.Items.Clear();
        }

        private void QueueDeleteSelectedButton_Click(object sender, EventArgs e)
        {
            if (_queueRunning || _running) return;
            var indices = new List<int>();
            foreach (int idx in DownloadList.SelectedIndices) indices.Add(idx);
            indices.Sort();
            for (int i = indices.Count - 1; i >= 0; i--)
            {
                int k = indices[i];
                if (k < 0 || k >= _queue.Count) continue;
                _queue.RemoveAt(k);
                DownloadList.Items.RemoveAt(k);
            }
        }

        private void QueueDownloadButton_Click(object sender, EventArgs e)
        {
            if (_running || _queueRunning) return;
            if (_queue.Count == 0) return;
            _queueRunning = true;
            QueueDownloadButton.Enabled = false;
            QueueDeleteAllButton.Enabled = false;
            QueueDeleteSelectedButton.Enabled = false;
            AddToListButton.Enabled = false;
            var snapshot = new List<DownloadJob>(_queue);
            Log(Lang.T("queue_start", snapshot.Count));
            RunQueueChain(snapshot, 0);
        }

        private void RunQueueChain(List<DownloadJob> jobs, int index)
        {
            if (index >= jobs.Count || _cancelRequested)
            {
                FinishQueue();
                return;
            }
            var job = jobs[index];
            if (!ResolveTargetPath(job, askIfMissing: false))
            {
                Log(Lang.T("queue_skip", FormatJobLabel(job)));
                RunQueueChain(jobs, index + 1);
                return;
            }
            Log(Lang.T("queue_book_header", index + 1, jobs.Count, FormatJobLabel(job)) + "\r\n");
            StartSingleJob(job, onAllDone: () => RunQueueChain(jobs, index + 1));
        }

        private void FinishQueue()
        {
            _queueRunning = false;
            QueueDownloadButton.Enabled = true;
            QueueDeleteAllButton.Enabled = true;
            QueueDeleteSelectedButton.Enabled = true;
            AddToListButton.Enabled = true;
            Log(Lang.T("queue_done"));
        }

        // ---- チェックボックス ----
        private void FromCheck_CheckedChanged(object sender, EventArgs e)
        {
            FromNum.Enabled = FromCheck.Checked;
            FromLabel.Enabled = FromCheck.Checked;
        }

        private void ToCheck_CheckedChanged(object sender, EventArgs e)
        {
            ToNum.Enabled = ToCheck.Checked;
            ToLabel.Enabled = ToCheck.Checked;
        }

        // ---- 設定保存 ----
        private void MainWin_FormClosed(object sender, FormClosedEventArgs e)
        {
            var cfg = new Dictionary<string, object>
            {
                { "language", Lang.Current },
                { "thread_num", ThreadNum.Value },
                { "interval_num", IntervalNum.Value },
                { "output_dir", OutputDirText.Text },
                { "include_notice", NoticeCheck.Checked },
                { "remove_blank", RemoveBlankCheck.Checked },
                { "keep_html", KeepHtmlCheck.Checked },
                { "retry_num", RetryNum.Value },
                { "compress", CompressCheck.Checked },
                { "download_image", DownloadImageCheck.Checked },
                { "stop_on_error", StopOnErrorCheck.Checked },
                { "include_novel_no", IncludeNovelNoCheck.Checked },
                { "include_chapter_range", IncludeChapterRangeCheck.Checked },
                { "vertical", VerticalCheck.Checked },
                { "gothic", GothicCheck.Checked },
                { "cookie", CookieText.Text }
            };
            try
            {
                using (var sw = new StreamWriter("config.json", false, Encoding.UTF8))
                    sw.Write(new JavaScriptSerializer().Serialize(cfg));
            }
            catch { }
        }
    }
}
