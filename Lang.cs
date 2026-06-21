using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NarouDownloader
{
    /// <summary>
    /// 多言語UI文字列とレイアウト。
    /// 日本語を先頭・既定とする。NovelpiaDownloader の Lang を元に
    /// ログイン/文字置換関連を削除しURL入力・Narou向けに調整。
    /// </summary>
    public static class Lang
    {
        public const string Ja = "ja";
        public const string En = "en";
        public const string ZhCn = "zh-CN";
        public const string ZhTw = "zh-TW";
        public const string Ko = "ko";
        public const string Vi = "vi";
        public const string Th = "th";
        public const string Id = "id";

        // 日本語を先頭・既定にする
        public static readonly string[] Codes = { Ja, En, ZhCn, ZhTw, Ko, Vi, Th, Id };
        public static readonly string[] DisplayNames =
            { "日本語", "English", "简体中文", "繁體中文", "한국어", "Tiếng Việt", "ภาษาไทย", "Bahasa Indonesia" };

        public static string Current = Ja;

        static readonly Dictionary<string, Dictionary<string, string>> texts = new Dictionary<string, Dictionary<string, string>>
        {
            { "download_start", D(
                "ダウンロード開始。\r\n", "Download started.\r\n", "开始下载。\r\n", "開始下載。\r\n",
                "다운로드 시작!\r\n", "Bắt đầu tải xuống.\r\n", "เริ่มดาวน์โหลด\r\n", "Mulai mengunduh.\r\n") },
            { "download_done", D(
                "ダウンロード完了。\r\n", "Download finished.\r\n", "下载完成。\r\n", "下載完成。\r\n",
                "다운로드 완료!\r\n", "Hoàn tất tải xuống.\r\n", "ดาวน์โหลดเสร็จสิ้น\r\n", "Unduhan selesai.\r\n") },
            { "fetch_fail", D(
                "目次の取得に失敗しました。\r\n", "Failed to fetch episode list.\r\n", "获取章节列表失败。\r\n", "取得章節列表失敗。\r\n",
                "챕터 목록 가져오기 실패!\r\n", "Không tải được danh sách tập.\r\n", "ดึงรายการตอนไม่สำเร็จ\r\n", "Gagal mengambil daftar episode.\r\n") },
            { "cover", D(
                "表紙", "Cover", "封面", "封面", "표지", "Bìa", "ปก", "Sampul") },
            { "illustration", D(
                "挿絵", "Illustration", "插图", "插圖", "삽화", "Tranh minh họa", "ภาพประกอบ", "Ilustrasi") },
            { "folder_select", D(
                "保存フォルダを選択", "Select output folder", "选择保存文件夹", "選擇儲存資料夾",
                "저장 폴더를 선택하세요", "Chọn thư mục lưu", "เลือกโฟลเดอร์บันทึก", "Pilih folder penyimpanan") },
            { "chapter_retry", D(
                "    ↻ 再試行 {0}/{1}\r\n", "    retry {0}/{1}\r\n", "    ↻ 重试 {0}/{1}\r\n", "    ↻ 重試 {0}/{1}\r\n",
                "    ↻ 재시도 {0}/{1}\r\n", "    thử lại {0}/{1}\r\n", "    ลองใหม่ {0}/{1}\r\n", "    coba ulang {0}/{1}\r\n") },
            { "sep", D(
                "--------------------------------\r\n", "--------------------------------\r\n",
                "--------------------------------\r\n", "--------------------------------\r\n",
                "--------------------------------\r\n", "--------------------------------\r\n",
                "--------------------------------\r\n", "--------------------------------\r\n") },
            { "compress", D(
                "EPUB 圧縮", "Compress EPUB", "EPUB 压缩", "EPUB 壓縮",
                "EPUB 압축", "Nén EPUB", "บีบอัด EPUB", "Kompres EPUB") },
            { "download_image", D(
                "画像をダウンロード", "Download images", "下载图片", "下載圖片",
                "이미지 다운로드", "Tải ảnh", "ดาวน์โหลดรูป", "Unduh gambar") },
            { "btn_download", D(
                "開始", "Start", "下载", "下載", "다운로드", "Tải", "เริ่ม", "Mulai") },
            { "btn_stop", D(
                "停止", "Stop", "停止", "停止", "중지", "Dừng", "หยุด", "Berhenti") },
            { "btn_stopping", D(
                "停止中...", "Stopping...", "停止中...", "停止中...", "중지 중...", "Đang dừng...", "กำลังหยุด...", "Menghentikan...") },
            { "btn_add_to_list", D(
                "キューに追加", "Add to queue", "添加到队列", "加入佇列",
                "목록에 추가", "Thêm vào hàng đợi", "เพิ่มในคิว", "Tambah ke antrian") },
            { "btn_queue_delete_all", D(
                "すべて削除", "Clear all", "全部删除", "全部刪除",
                "전체 삭제", "Xoá tất cả", "ลบทั้งหมด", "Hapus semua") },
            { "btn_queue_delete_selected", D(
                "選択削除", "Delete selected", "删除选中", "刪除選取",
                "선택 삭제", "Xoá đã chọn", "ลบที่เลือก", "Hapus pilihan") },
            { "btn_queue_download", D(
                "ダウンロード", "Download", "下载", "下載", "다운로드", "Tải", "ดาวน์โหลด", "Unduh") },
            { "queue_added", D(
                "  ➜ キューに追加: {0}\r\n", "  ➜ Added to queue: {0}\r\n", "  ➜ 已加入队列: {0}\r\n", "  ➜ 已加入佇列: {0}\r\n",
                "  ➜ 목록에 추가됨: {0}\r\n", "  ➜ Đã thêm vào hàng đợi: {0}\r\n", "  ➜ เพิ่มเข้าคิวแล้ว: {0}\r\n", "  ➜ Ditambahkan ke antrian: {0}\r\n") },
            { "queue_dup", D(
                "  ⚠ 既にキューにあります: {0}\r\n", "  ⚠ Already in queue: {0}\r\n", "  ⚠ 已在队列中: {0}\r\n", "  ⚠ 已在佇列中: {0}\r\n",
                "  ⚠ 이미 목록에 있음: {0}\r\n", "  ⚠ Đã có trong hàng đợi: {0}\r\n", "  ⚠ มีในคิวอยู่แล้ว: {0}\r\n", "  ⚠ Sudah ada di antrian: {0}\r\n") },
            { "queue_skip", D(
                "  ⚠ 保存先未指定、スキップ: {0}\r\n", "  ⚠ No save path, skipped: {0}\r\n", "  ⚠ 无保存路径,已跳过: {0}\r\n", "  ⚠ 無儲存路徑,已跳過: {0}\r\n",
                "  ⚠ 저장 경로 없음, 건너뜀: {0}\r\n", "  ⚠ Chưa đặt đường dẫn, bỏ qua: {0}\r\n", "  ⚠ ไม่มีพาธ ข้ามไป: {0}\r\n", "  ⚠ Tanpa jalur simpan, dilewati: {0}\r\n") },
            { "queue_start", D(
                "📚 一括ダウンロード開始! (計 {0}冊)\r\n", "📚 Batch download start! (total {0})\r\n", "📚 批量下载开始! (共 {0} 本)\r\n", "📚 批次下載開始! (共 {0} 本)\r\n",
                "📚 일괄 다운로드 시작! (총 {0}권)\r\n", "📚 Bắt đầu tải hàng loạt! (tổng {0})\r\n", "📚 เริ่มดาวน์โหลดชุด! (ทั้งหมด {0})\r\n", "📚 Mulai unduh massal! (total {0})\r\n") },
            { "queue_done", D(
                "🎉 一括ダウンロード完了!\r\n", "🎉 Batch download finished!\r\n", "🎉 批量下载完成!\r\n", "🎉 批次下載完成!\r\n",
                "🎉 일괄 다운로드 완료!\r\n", "🎉 Hoàn tất tải hàng loạt!\r\n", "🎉 ดาวน์โหลดชุดเสร็จสิ้น!\r\n", "🎉 Unduh massal selesai!\r\n") },
            { "queue_book_header", D(
                "[{0}/{1}] {2}", "[{0}/{1}] {2}", "[{0}/{1}] {2}", "[{0}/{1}] {2}",
                "[{0}/{1}] {2}", "[{0}/{1}] {2}", "[{0}/{1}] {2}", "[{0}/{1}] {2}") },
            { "fetching_chapters", D(
                "📖 エピソード一覧を取得中...", "📖 Fetching episode list...", "📖 正在获取章节列表...", "📖 正在取得章節列表...",
                "📖 챕터 목록 가져오는 중...", "📖 Đang tải danh sách tập...", "📖 กำลังดึงรายการตอน...", "📖 Mengambil daftar episode...") },
            { "chapter_list_done", D(
                "  ✓ エピソード一覧取得完了、計 {0} 章", "  ✓ Chapter list ready, total {0} chapters", "  ✓ 章节列表完成,共 {0} 章", "  ✓ 章節列表完成,共 {0} 章",
                "  ✓ 장 목록 준비 완료, 총 {0}장", "  ✓ Đã tải danh sách chương, tổng {0} chương", "  ✓ รายการบทพร้อมแล้ว ทั้งหมด {0} บท", "  ✓ Daftar bab siap, total {0} bab") },
            { "phase_chapters", D(
                "📥 エピソードをダウンロード", "📥 Downloading episodes", "📥 下载章节", "📥 下載章節",
                "📥 챕터 다운로드", "📥 Tải các tập", "📥 ดาวน์โหลดตอน", "📥 Mengunduh episode") },
            { "phase_images", D(
                "🖼 画像をダウンロード", "🖼 Downloading images", "🖼 下载图片", "🖼 下載圖片",
                "🖼 이미지 다운로드", "🖼 Tải ảnh minh hoạ", "🖼 ดาวน์โหลดภาพ", "🖼 Mengunduh gambar") },
            { "progress_tail", D(
                "完了: {0} | 失敗: {1}", "done: {0} | fail: {1}", "完成: {0} | 失败: {1}", "完成: {0} | 失敗: {1}",
                "완료: {0} | 실패: {1}", "xong: {0} | lỗi: {1}", "เสร็จ: {0} | พลาด: {1}", "selesai: {0} | gagal: {1}") },
            { "progress_summary_done", D(
                "✅ {0} 完了! 成功: {1} | 失敗: {2} / 計 {3}", "✅ {0} finished. ok: {1} | fail: {2} / total {3}", "✅ {0} 完成! 成功: {1} | 失败: {2} / 共 {3}", "✅ {0} 完成! 成功: {1} | 失敗: {2} / 共 {3}",
                "✅ {0} 완료! 성공: {1} | 실패: {2} / 총 {3}", "✅ {0} xong! ok: {1} | lỗi: {2} / tổng {3}", "✅ {0} เสร็จ! สำเร็จ: {1} | พลาด: {2} / ทั้งหมด {3}", "✅ {0} selesai! ok: {1} | gagal: {2} / total {3}") },
            { "progress_summary_cancel", D(
                "⏹ {0} 停止. 成功: {1} | 失敗: {2} / 計 {3}", "⏹ {0} stopped. ok: {1} | fail: {2} / total {3}", "⏹ {0} 已停止. 成功: {1} | 失败: {2} / 共 {3}", "⏹ {0} 已停止. 成功: {1} | 失敗: {2} / 共 {3}",
                "⏹ {0} 중지됨. 성공: {1} | 실패: {2} / 총 {3}", "⏹ {0} đã dừng. ok: {1} | lỗi: {2} / tổng {3}", "⏹ {0} หยุดแล้ว สำเร็จ: {1} | พลาด: {2} / ทั้งหมด {3}", "⏹ {0} dihentikan. ok: {1} | gagal: {2} / total {3}") },
            { "cancelled", D(
                "ユーザー停止。現在の進捗でパッケージ化します\r\n", "Stopped by user, packaging current progress\r\n", "用户已停止,按当前进度组装\r\n", "使用者已停止,按目前進度組裝\r\n",
                "사용자 중지! 지금까지의 진행으로 조립\r\n", "Đã dừng theo yêu cầu, đóng gói phần đã tải\r\n", "ผู้ใช้หยุดเอง กำลังประกอบจากที่ดาวน์โหลดแล้ว\r\n", "Dihentikan pengguna, mengemas progres saat ini\r\n") },
            { "stop_on_error", D(
                "エラーで停止。現在の進捗でパッケージ化します\r\n", "Stopping on error, packaging current progress\r\n", "出错已停止,按当前进度组装\r\n", "出錯已停止,按目前進度組裝\r\n",
                "오류 발생으로 중단! 지금까지의 진행으로 조립\r\n", "Dừng do lỗi, đóng gói phần đã tải\r\n", "หยุดเพราะข้อผิดพลาด กำลังประกอบจากที่ดาวน์โหลดแล้ว\r\n", "Berhenti karena error, mengemas progres saat ini\r\n") },

            // UI ラベル
            { "ui_download_group", D(
                "ダウンロード", "Download", "下载", "下載", "다운로드", "Tải xuống", "ดาวน์โหลด", "Unduh") },
            { "ui_novel_no", D(
                "小説URL", "Novel URL", "小说URL", "小說URL", "소설 URL", "URL truyện", "URL นิยาย", "URL novel") },
            { "ui_extension", D(
                "形式", "Format", "格式", "格式", "형식", "Định dạng", "รูปแบบ", "Format") },
            { "ui_from_ep", D(
                "開始章", "From Chapter", "起始章", "起始章", "시작 장", "Từ chương", "เริ่มจากบทที่", "Dari Bab") },
            { "ui_to_ep", D(
                "終了章", "To Chapter", "结束章", "結束章", "종료 장", "Đến chương", "ถึงบทที่", "Sampai Bab") },
            { "ui_notice_check", D(
                "お知らせを含む", "Include notices", "包含公告", "包含公告", "공지 포함", "Bao gồm thông báo", "รวมประกาศ", "Sertakan pengumuman") },
            { "ui_save_to", D(
                "保存先", "Save to", "保存路径", "儲存路徑", "저장 경로", "Lưu vào", "ตำแหน่งบันทึก", "Simpan ke") },
            { "ui_browse", D(
                "参照...", "Browse...", "浏览...", "瀏覽...", "찾아보기", "Duyệt...", "เรียกดู...", "Telusuri...") },
            { "ui_strip_blanks", D(
                "空行を除去", "Strip blanks", "去除空行", "去除空行", "빈 줄 제거", "Xóa dòng trống", "ลบบรรทัดว่าง", "Hapus baris kosong") },
            { "ui_keep_html", D(
                "HTMLを保持", "Keep HTML", "保留HTML", "保留HTML", "HTML 유지", "Giữ HTML", "เก็บ HTML", "Simpan HTML") },
            { "ui_retry", D(
                "再試行", "Retry", "重试", "重試", "재시도", "Thử lại", "ลองใหม่", "Coba ulang") },
            { "ui_threads", D(
                "スレッド", "threads", "线程", "執行緒", "스레드", "luồng", "เธรด", "utas") },
            { "ui_interval", D(
                "間隔 (秒)", "Interval (s)", "间隔 (秒)", "間隔 (秒)", "간격 (초)", "Giãn cách (giây)", "ระยะ (วิ)", "Jeda (dtk)") },
            { "ui_second", D("", "", "", "", "", "", "", "") },
            { "ui_stop_on_error", D(
                "エラー時中断", "Stop on error", "出错时中断", "出錯時中斷", "오류 시 중단", "Dừng khi lỗi", "หยุดเมื่อเกิดข้อผิดพลาด", "Berhenti saat error") },
            { "ui_include_novel_no", D(
                "ファイル名に番号追加", "Add novel ID to filename", "文件名添加小说ID", "檔名加編號", "파일명에 소설 번호 추가", "Thêm ID vào tên file", "เพิ่มรหัสในชื่อไฟล์", "Tambah ID ke nama file") },
            { "ui_include_chapter_range", D(
                "ファイル名に章数追加", "Add chapter range to filename", "文件名加章数", "檔名加章數", "파일명에 장 범위 추가", "Thêm phạm vi chương vào tên", "เพิ่มช่วงบทในชื่อ", "Tambah rentang Bab ke nama") },
            { "ui_vertical", D(
                "縦書き", "Vertical", "竖排", "直排", "세로 쓰기", "Dọc", "แนวตั้ง", "Vertikal") },
            { "ui_gothic", D(
                "ゴシック体（既定：明朝）", "Gothic (default Mincho)", "黑体（默认明朝）", "黑體（預設明朝）", "고딕체 (기본값 명조)", "Font Gothic (mặc định Mincho)", "ฟอนต์ Gothic (ค่าเริ่มต้น Mincho)", "Font Gothic (default Mincho)") },
            { "ui_cookie", D(
                "Cookie（オプション）", "Cookie (optional)", "Cookie（可选）", "Cookie（可選）", "Cookie (선택)", "Cookie (tùy chọn)", "Cookie (ไม่บังคับ)", "Cookie (opsional)") },
        };

        // 8言語分を一括で辞書にするヘルパ (順序は Codes に合わせる)
        static Dictionary<string, string> D(string ja, string en, string zhCn, string zhTw, string ko, string vi, string th, string id)
            => new Dictionary<string, string>
            {
                { Ja, ja }, { En, en }, { ZhCn, zhCn }, { ZhTw, zhTw },
                { Ko, ko }, { Vi, vi }, { Th, th }, { Id, id },
            };

        public static string T(string key)
        {
            if (texts.TryGetValue(key, out var d) && d.TryGetValue(Current, out var s))
                return s;
            if (texts.TryGetValue(key, out d))
            {
                if (d.TryGetValue(Ja, out s)) return s;
                if (d.TryGetValue(En, out s)) return s;
            }
            return key;
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        static string FontFor(string lang)
        {
            switch (lang)
            {
                case Ja: return "Yu Gothic UI";
                case Ko: return "Malgun Gothic";
                case ZhCn: return "Microsoft YaHei UI";
                case ZhTw: return "Microsoft JhengHei UI";
                case Th: return "Leelawadee UI";
                default: return "Segoe UI";
            }
        }

        static int MeasureWidth(Control c, string text, int padding)
        {
            if (string.IsNullOrEmpty(text)) return padding;
            return TextRenderer.MeasureText(text, c.Font).Width + padding;
        }

        public static void Apply(MainWin f, string lang)
        {
            bool known = false;
            foreach (var c in Codes) if (c == lang) { known = true; break; }
            Current = known ? lang : Ja;

            var newFont = new Font(FontFor(Current), f.Font.Size, FontStyle.Regular, GraphicsUnit.Point);
            f.Font = newFont;
            f.ConsoleBox.Font = newFont;

            f.DownloadGroup.Text = T("ui_download_group");
            f.NovelNoLable.Text = T("ui_novel_no");
            f.ExtensionLabel.Text = T("ui_extension");
            f.DownloadButton.Text = T("btn_download");
            f.AddToListButton.Text = T("btn_add_to_list");
            f.QueueDeleteAllButton.Text = T("btn_queue_delete_all");
            f.QueueDeleteSelectedButton.Text = T("btn_queue_delete_selected");
            f.QueueDownloadButton.Text = T("btn_queue_download");

            f.NoticeCheck.Text = T("ui_notice_check");
            f.OutputDirLabel.Text = T("ui_save_to");
            f.OutputDirButton.Text = T("ui_browse");

            f.RemoveBlankCheck.Text = T("ui_strip_blanks");
            f.KeepHtmlCheck.Text = T("ui_keep_html");
            f.RetryLabel.Text = T("ui_retry");
            f.CompressCheck.Text = T("compress");
            f.DownloadImageCheck.Text = T("download_image");
            f.StopOnErrorCheck.Text = T("ui_stop_on_error");
            f.IncludeNovelNoCheck.Text = T("ui_include_novel_no");
            f.IncludeChapterRangeCheck.Text = T("ui_include_chapter_range");
            f.VerticalCheck.Text = T("ui_vertical");
            f.GothicCheck.Text = T("ui_gothic");
            f.CookieLabel.Text = T("ui_cookie");

            f.ThreadLabel.Text = T("ui_threads");
            f.IntervalLabel.Text = T("ui_interval");
            f.SecondLabel.Text = T("ui_second");

            Relayout(f);
            f.Height = RequiredHeight(f);
        }

        public static void Relayout(MainWin f)
        {
            const int outerPad = 12;
            const int gap = 12;
            int totalW = f.ClientSize.Width;

            int thrLabW = MeasureWidth(f.ThreadLabel, f.ThreadLabel.Text, 8);
            int intLabW = MeasureWidth(f.IntervalLabel, f.IntervalLabel.Text, 8);
            int retLabW = MeasureWidth(f.RetryLabel, f.RetryLabel.Text, 8);
            int threadRowMinW = 18 + thrLabW + 4 + 70 + 16 + intLabW + 4 + 70 + 16 + retLabW + 4 + 70 + 18;

            int leftHalf = (totalW - outerPad * 2 - gap) / 2;
            if (leftHalf < threadRowMinW) leftHalf = threadRowMinW;
            if (leftHalf < 360) leftHalf = 360;
            int rightX = outerPad + leftHalf + gap;
            int rightW = leftHalf;

            int langTop = outerPad;
            int langBottom = langTop + f.LanguageBox.Height;
            f.LanguageBox.Location = new Point(outerPad, langTop);
            f.LanguageBox.Size = new Size(leftHalf, f.LanguageBox.Size.Height);

            // Cookie row (LanguageBox の下)
            int cookieY = langBottom + 8;
            f.CookieLabel.AutoSize = true;
            f.CookieLabel.Location = new Point(outerPad, cookieY + 3);
            int cookieLabelRight = f.CookieLabel.Location.X + MeasureWidth(f.CookieLabel, f.CookieLabel.Text, 8);
            f.CookieText.Location = new Point(cookieLabelRight + 4, cookieY);
            f.CookieText.Size = new Size(outerPad + leftHalf - f.CookieText.Location.X, 31);

            // Thread / Interval / Retry row (Cookie row の下)
            int threadRowY = cookieY + 31 + 10;
            int extraW = leftHalf - threadRowMinW;
            if (extraW < 0) extraW = 0;
            int shift1 = extraW / 6;
            int shift2 = extraW / 3;

            f.ThreadLabel.Location = new Point(18, threadRowY + 3);
            int thrLabRight = 18 + MeasureWidth(f.ThreadLabel, f.ThreadLabel.Text, 8);
            f.ThreadNum.Location = new Point(thrLabRight + 4, threadRowY);
            f.ThreadNum.Size = new Size(70, 31);
            int thrNumRight = f.ThreadNum.Location.X + f.ThreadNum.Size.Width;

            f.IntervalLabel.Visible = true;
            f.IntervalLabel.Location = new Point(thrNumRight + 16 + shift1, threadRowY + 3);
            int intervalLabRight = f.IntervalLabel.Location.X + MeasureWidth(f.IntervalLabel, f.IntervalLabel.Text, 8);
            f.IntervalNum.Location = new Point(intervalLabRight + 4, threadRowY);
            f.IntervalNum.Size = new Size(70, 31);
            int intervalNumRight = f.IntervalNum.Location.X + f.IntervalNum.Size.Width;

            f.SecondLabel.Visible = false;
            f.RetryLabel.Location = new Point(intervalNumRight + 16 + (shift2 - shift1), threadRowY + 3);
            int retryLabRight = f.RetryLabel.Location.X + MeasureWidth(f.RetryLabel, f.RetryLabel.Text, 8);
            f.RetryNum.Location = new Point(retryLabRight + 4, threadRowY);
            f.RetryNum.Size = new Size(70, 31);

            int threadBottom = threadRowY + 31;

            // Download group (Thread row の下)
            int dlGroupY = threadBottom + 10;
            f.DownloadGroup.Location = new Point(outerPad, dlGroupY);
            f.DownloadGroup.Size = new Size(leftHalf, f.DownloadGroup.Size.Height);

            int dlInnerW = f.DownloadGroup.ClientSize.Width;
            int col2X = dlInnerW / 2;
            int outputRightEdge = dlInnerW - 12;

            f.FromCheck.AutoSize = true;
            f.FromCheck.Text = T("ui_from_ep");
            f.FromCheck.Location = new Point(15, 33);
            int fromCheckRight = f.FromCheck.Location.X + MeasureWidth(f.FromCheck, f.FromCheck.Text, 24);
            f.FromNum.Location = new Point(fromCheckRight + 4, 30);
            f.FromNum.Size = new Size(70, 31);
            f.FromLabel.Visible = false;

            f.ToCheck.AutoSize = true;
            f.ToCheck.Text = T("ui_to_ep");
            f.ToCheck.Location = new Point(col2X, 33);
            int toCheckRight = f.ToCheck.Location.X + MeasureWidth(f.ToCheck, f.ToCheck.Text, 24);
            f.ToNum.Location = new Point(toCheckRight + 4, 30);
            f.ToNum.Size = new Size(70, 31);
            f.ToLabel.Visible = false;

            f.NoticeCheck.AutoSize = true;
            f.RemoveBlankCheck.AutoSize = true;
            f.KeepHtmlCheck.AutoSize = true;
            f.CompressCheck.AutoSize = true;
            f.DownloadImageCheck.AutoSize = true;
            f.StopOnErrorCheck.AutoSize = true;
            f.IncludeNovelNoCheck.AutoSize = true;
            f.IncludeChapterRangeCheck.AutoSize = true;

            f.NoticeCheck.Location = new Point(15, 68);
            f.RemoveBlankCheck.Location = new Point(col2X, 68);
            f.KeepHtmlCheck.Location = new Point(15, 97);
            f.CompressCheck.Location = new Point(col2X, 97);
            f.DownloadImageCheck.Location = new Point(15, 126);
            f.StopOnErrorCheck.Location = new Point(col2X, 126);
            f.IncludeNovelNoCheck.Location = new Point(15, 155);
            f.IncludeChapterRangeCheck.Location = new Point(col2X, 155);

            f.VerticalCheck.AutoSize = true;
            f.GothicCheck.AutoSize = true;
            f.VerticalCheck.Location = new Point(15, 184);
            int verticalRight = f.VerticalCheck.Location.X + MeasureWidth(f.VerticalCheck, f.VerticalCheck.Text, 24);
            f.GothicCheck.Location = new Point(Math.Max(col2X, verticalRight + 16), 184);

            f.OutputDirLabel.Location = new Point(15, 217);
            int saveLabelRight = f.OutputDirLabel.Location.X + MeasureWidth(f.OutputDirLabel, f.OutputDirLabel.Text, 8);
            int browseBtnW = MeasureWidth(f.OutputDirButton, f.OutputDirButton.Text, 26);
            if (browseBtnW < 70) browseBtnW = 70;
            f.OutputDirButton.Size = new Size(browseBtnW, 32);
            f.OutputDirButton.Location = new Point(outputRightEdge - browseBtnW, 214);
            f.OutputDirText.Location = new Point(saveLabelRight + 4, 214);
            f.OutputDirText.Size = new Size(f.OutputDirButton.Location.X - 6 - f.OutputDirText.Location.X, 31);

            f.NovelNoLable.Location = new Point(15, 253);
            int novelLabelRight = f.NovelNoLable.Location.X + MeasureWidth(f.NovelNoLable, f.NovelNoLable.Text, 8);
            f.NovelNoText.Location = new Point(novelLabelRight + 4, 250);
            f.NovelNoText.Size = new Size(outputRightEdge - f.NovelNoText.Location.X, 31);

            f.ExtensionLabel.Location = new Point(15, 290);
            int extLabelRight = f.ExtensionLabel.Location.X + MeasureWidth(f.ExtensionLabel, f.ExtensionLabel.Text, 8);
            f.EpubButton.Location = new Point(extLabelRight + 4, 287);
            int epubRight = f.EpubButton.Location.X + MeasureWidth(f.EpubButton, f.EpubButton.Text, 28);
            f.TxtButton.Location = new Point(epubRight + 8, 287);

            int dlBtnW = MeasureWidth(f.DownloadButton, f.DownloadButton.Text, 28);
            if (dlBtnW < 80) dlBtnW = 80;
            f.DownloadButton.Size = new Size(dlBtnW, 36);
            f.DownloadButton.Location = new Point(outputRightEdge - dlBtnW, 285);

            int addBtnW = MeasureWidth(f.AddToListButton, f.AddToListButton.Text, 28);
            if (addBtnW < 80) addBtnW = 80;
            f.AddToListButton.Size = new Size(addBtnW, 36);
            f.AddToListButton.Location = new Point(f.DownloadButton.Location.X - 8 - addBtnW, 285);

            int dlGroupBottomInner = f.DownloadButton.Location.Y + f.DownloadButton.Size.Height + 12;
            int dlGroupAvailableH = f.ClientSize.Height - dlGroupY - outerPad;
            int dlGroupH = dlGroupBottomInner > dlGroupAvailableH ? dlGroupBottomInner : dlGroupAvailableH;
            f.DownloadGroup.Size = new Size(f.DownloadGroup.Size.Width, dlGroupH);

            // 右側: キューボタン + リスト + コンソール（グループ下端まで自動伸縮）
            int rightTop = langTop;
            int rightBottom = dlGroupY + dlGroupH;
            int rightTotalH = rightBottom - rightTop;
            const int rightSplitGap = 8;
            const int queueBtnH = 32;
            int qBtn1W = MeasureWidth(f.QueueDeleteAllButton, f.QueueDeleteAllButton.Text, 28);
            int qBtn2W = MeasureWidth(f.QueueDeleteSelectedButton, f.QueueDeleteSelectedButton.Text, 28);
            int qBtn3W = MeasureWidth(f.QueueDownloadButton, f.QueueDownloadButton.Text, 28);
            if (qBtn1W < 80) qBtn1W = 80;
            if (qBtn2W < 80) qBtn2W = 80;
            if (qBtn3W < 80) qBtn3W = 80;
            f.QueueDeleteAllButton.Size = new Size(qBtn1W, queueBtnH);
            f.QueueDeleteSelectedButton.Size = new Size(qBtn2W, queueBtnH);
            f.QueueDownloadButton.Size = new Size(qBtn3W, queueBtnH);
            f.QueueDeleteAllButton.Location = new Point(rightX, rightTop);
            f.QueueDeleteSelectedButton.Location = new Point(rightX + qBtn1W + 6, rightTop);
            f.QueueDownloadButton.Location = new Point(rightX + qBtn1W + 6 + qBtn2W + 6, rightTop);
            int halfH = (rightTotalH - rightSplitGap) / 2;
            int listTop = rightTop + queueBtnH + 6;
            int listH = halfH - queueBtnH - 6;
            if (listH < 60) listH = 60;
            f.DownloadList.Location = new Point(rightX, listTop);
            f.DownloadList.Size = new Size(rightW, listH);
            int consoleTop = rightTop + halfH + rightSplitGap;
            int consoleH = rightBottom - consoleTop;
            if (consoleH < 60) consoleH = 60;
            f.ConsoleBox.Location = new Point(rightX, consoleTop);
            f.ConsoleBox.Size = new Size(rightW, consoleH);

            int desiredClientH = dlGroupY + dlGroupBottomInner + outerPad;
            int formExtraH = f.Height - f.ClientSize.Height;
            int desiredH = desiredClientH + formExtraH;
            int desiredMinW = outerPad + threadRowMinW + gap + threadRowMinW + outerPad + (f.Width - f.ClientSize.Width);
            if (desiredMinW < 906) desiredMinW = 906;
            f.MinimumSize = new Size(desiredMinW, desiredH);
        }

        public static int RequiredHeight(MainWin f) => f.MinimumSize.Height;
    }
}
