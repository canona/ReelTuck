namespace ReelTuck.App.Pages;

public sealed record PlatformGuide(
    string Name,
    string Anchor,
    string[] DesktopSteps,
    string[] PhoneSteps,
    string[] ValidLinks,
    string[] Notes);

public sealed record QualityRow(string Level, string GoodFor, string Size, string Note);

/// <summary>Một câu hỏi thường gặp. Action/ActionAnchor: nút gợi ý (tùy chọn).</summary>
public sealed record FaqItem(string Anchor, string Question, string Answer, string Keywords, string? ActionText = null, string? ActionAnchor = null);

public sealed record Shortcut(string[] Keys, string Description);

/// <summary>Toàn bộ nội dung chữ của màn Hướng dẫn — sửa nội dung tại đây, không cần đụng XAML.</summary>
public static class GuideContent
{
    public static readonly (string Title, string Description, string Icon)[] QuickSteps =
    [
        ("Sao chép link video",
         "Trên video, bấm Chia sẻ → Sao chép liên kết. Trên máy tính có thể sao chép luôn thanh địa chỉ của trình duyệt.",
         "Copy24"),
        ("Bấm \"Dán\" và chọn chất lượng",
         "Mở ReelTuck, bấm nút Dán — link tự điền vào ô. Chọn 1080p nếu muốn xem nét, 720p nếu muốn file gọn nhẹ.",
         "ClipboardPaste24"),
        ("Bấm \"Tải xuống\" rồi mở video",
         "Chờ thanh tiến độ chạy hết và hiện thông báo Tải xong, sau đó bấm Mở video hoặc Mở thư mục.",
         "ArrowDownload24"),
    ];

    public static readonly PlatformGuide[] Platforms =
    [
        new("YouTube", "getlink-youtube",
            [
                "Mở video trên trình duyệt (Chrome, Edge, Cốc Cốc...).",
                "Bấm vào thanh địa chỉ ở trên cùng để chọn toàn bộ đường dẫn, nhấn Ctrl+C.",
                "Hoặc bấm nút Chia sẻ bên dưới video → Sao chép.",
                "Quay lại ReelTuck và bấm Dán.",
            ],
            [
                "Mở video trong ứng dụng YouTube.",
                "Bấm nút Chia sẻ (mũi tên cong) bên dưới video.",
                "Chọn Sao chép đường liên kết.",
                "Gửi link sang máy tính (qua Zalo, Messenger, email...), sao chép rồi dán vào ReelTuck.",
            ],
            ["youtube.com/watch?v=...", "youtu.be/...", "youtube.com/shorts/..."],
            [
                "Video Riêng tư, video dành cho hội viên hoặc giới hạn độ tuổi sẽ không tải được.",
                "Nếu link nằm trong một danh sách phát, ReelTuck chỉ tải đúng video đang mở, không tải cả danh sách.",
                "Buổi phát trực tiếp đang diễn ra chưa tải được — hãy đợi buổi phát kết thúc.",
            ]),
        new("Facebook", "getlink-facebook",
            [
                "Mở bài đăng có video trên facebook.com.",
                "Bấm nút Chia sẻ dưới video → chọn Sao chép liên kết.",
                "Hoặc bấm vào thời gian đăng bài để mở riêng bài viết, rồi sao chép thanh địa chỉ.",
                "Quay lại ReelTuck và bấm Dán.",
            ],
            [
                "Mở video trong ứng dụng Facebook.",
                "Bấm Chia sẻ → Sao chép liên kết.",
                "Gửi link sang máy tính rồi dán vào ReelTuck.",
            ],
            ["facebook.com/share/v/...", "facebook.com/reel/...", "facebook.com/watch/?v=...", "fb.watch/..."],
            [
                "Chỉ tải được video để chế độ Công khai (biểu tượng quả địa cầu). Video để Bạn bè, Chỉ mình tôi hoặc trong nhóm kín sẽ báo lỗi.",
                "Hãy sao chép link của chính bài video — không dùng link trang cá nhân, trang chủ hay Story.",
                "Link dạng facebook.com/share/... vẫn dùng tốt, ReelTuck tự tìm ra video gốc.",
            ]),
        new("TikTok", "getlink-tiktok",
            [
                "Mở video trên tiktok.com.",
                "Bấm Chia sẻ → Sao chép liên kết, hoặc sao chép thanh địa chỉ.",
                "Quay lại ReelTuck và bấm Dán.",
            ],
            [
                "Mở video trong ứng dụng TikTok.",
                "Bấm nút Chia sẻ (mũi tên) ở cạnh phải → Sao chép liên kết.",
                "Gửi sang máy tính rồi dán vào ReelTuck. Dán cả đoạn chữ chia sẻ cũng được — ReelTuck tự lọc ra link.",
            ],
            ["tiktok.com/@ten-tai-khoan/video/...", "vt.tiktok.com/...", "vm.tiktok.com/..."],
            [
                "Video để chế độ Bạn bè hoặc Riêng tư sẽ không tải được.",
                "Link trang cá nhân (tiktok.com/@ten-tai-khoan) không phải link video — hãy mở đúng video rồi mới sao chép.",
            ]),
    ];

    public static readonly QualityRow[] Qualities =
    [
        new("Tốt nhất (MP4)", "Lưu trữ lâu dài, xem trên TV, máy chiếu", "Lớn", "Lấy mức nét nhất mà video có (có thể 2K–4K), tải lâu hơn."),
        new("1080p Full HD", "Xem nét trên máy tính, dựng phim", "Vừa – Lớn", "Lựa chọn cân bằng cho hầu hết nhu cầu."),
        new("720p HD", "Xem trên điện thoại, gửi Zalo / Messenger", "Vừa", "Gọn nhẹ, tải nhanh, vẫn đủ nét."),
        new("480p Nhẹ máy", "Máy yếu, mạng chậm, cần tiết kiệm dung lượng", "Nhỏ", "Hình hơi mờ khi xem toàn màn hình lớn."),
        new("Chỉ âm thanh", "Nghe nhạc, podcast, bài giảng", "Rất nhỏ", "Lưu thành MP3 (khi có ffmpeg), nếu không sẽ là M4A."),
    ];

    public const string WhyMp4 =
        "Nhiều nền tảng lưu hình và tiếng thành 2 phần riêng biệt. ReelTuck tải cả hai rồi tự ghép thành 1 file .mp4 — " +
        "định dạng mở được trên hầu hết điện thoại, TV, Zalo, PowerPoint và phần mềm dựng phim. " +
        "Nếu video gốc không có mức nét bạn chọn, ReelTuck tự lấy mức gần nhất thấp hơn.";

    public static readonly FaqItem[] Faq =
    [
        new("faq-outdated",
            "Link mở trên trình duyệt vẫn xem được nhưng ReelTuck báo lỗi?",
            "YouTube, Facebook và TikTok thay đổi cách hoạt động khá thường xuyên. Khi đó công cụ tải bên trong (yt-dlp) cần bản mới. " +
            "Bấm \"Cập nhật ngay\" ở mục Kiểm tra hệ thống (hoặc Cài đặt → Công cụ tải), đợi vài giây rồi tải lại.",
            "loi bao loi cap nhat update yt-dlp khong tai duoc xem duoc", "Đến mục Kiểm tra hệ thống", "health"),
        new("faq-facebook",
            "Link Facebook không tải được hoặc báo cần đăng nhập?",
            "ReelTuck chỉ tải được video Công khai. Hãy kiểm tra biểu tượng bên cạnh thời gian đăng bài: quả địa cầu là Công khai; " +
            "hình 2 người (Bạn bè), ổ khóa (Chỉ mình tôi) hoặc video trong nhóm kín sẽ không tải được. " +
            "Ngoài ra, hãy lấy lại link bằng nút Chia sẻ → Sao chép liên kết của chính bài video, không dùng link trang cá nhân.",
            "facebook fb dang nhap login rieng tu cong khai nhom", "Cách lấy link Facebook", "getlink-facebook"),
        new("faq-noaudio",
            "Video tải về không có tiếng, hoặc không đạt được 1080p?",
            "Video chất lượng cao thường được lưu thành 2 phần hình và tiếng riêng, cần công cụ ffmpeg để ghép lại. " +
            "Hãy xem mục Kiểm tra hệ thống: nếu ffmpeg báo \"Thiếu\", cài bằng lệnh \"winget install Gyan.FFmpeg\" " +
            "(hoặc chép ffmpeg.exe vào cạnh ReelTuck.exe) rồi tải lại. Ngoài ra, một số video gốc vốn chỉ có 720p trở xuống.",
            "khong co tieng am thanh mat tieng 1080p mo net ffmpeg ghep", "Kiểm tra ffmpeg", "health"),
        new("faq-jsruntime",
            "YouTube báo lỗi thiếu \"JavaScript runtime\"?",
            "Theo yêu cầu mới của YouTube, công cụ tải cần máy có một \"JS runtime\" để mở khóa video: " +
            "Node.js 22 trở lên, Deno 2.3 trở lên, Bun 1.2.11 trở lên hoặc QuickJS (bản 2023-12-09 trở lên). " +
            "Cách dễ nhất: tải Node.js bản LTS miễn phí tại nodejs.org, cài đặt như phần mềm bình thường, rồi mở lại ReelTuck. " +
            "ReelTuck tự nhận runtime có trên máy, bạn không cần cấu hình gì thêm.",
            "javascript js runtime node nodejs deno bun quickjs qjs youtube", "Kiểm tra JS runtime", "health"),
        new("faq-merging",
            "Ứng dụng đứng yên ở bước \"Đang ghép hình & tiếng thành MP4\"?",
            "Đây là bước bình thường: ffmpeg đang gộp phần hình và phần tiếng thành 1 file. Với video dài hoặc máy yếu, bước này có thể mất vài phút " +
            "và thanh tiến độ sẽ chạy liên tục thay vì hiện phần trăm. Bạn đừng tắt ứng dụng — khi xong, màn hình sẽ báo Tải xong.",
            "dung im treo ghep mp4 merging lau cham", null, null),
        new("faq-filename",
            "Tên file bị rút gọn, mất emoji hoặc ký tự lạ?",
            "Windows không cho phép một số ký tự trong tên file (như | : ? * \" < > / \\) và giới hạn độ dài đường dẫn. ReelTuck tự làm sạch tên: " +
            "bỏ emoji, thay ký tự bị cấm bằng dấu gạch \"-\", rút gọn tiêu đề quá dài nhưng vẫn giữ tiếng Việt có dấu. " +
            "Mã video trong ngoặc vuông [...] ở cuối tên giúp không bị trùng file. Nếu thư mục lưu nằm quá sâu, hãy chọn thư mục ngắn hơn như D:\\Video.",
            "ten file dai emoji ky tu la ngan cat duong dan", null, null),
        new("faq-folder-cancel",
            "Đổi thư mục lưu mặc định, hoặc hủy video đang tải thế nào?",
            "Đổi thư mục: vào Cài đặt → Thư mục lưu mặc định → Chọn..., hoặc bấm \"Chọn...\" ngay ở màn Tải video (ReelTuck sẽ nhớ cho lần sau). " +
            "Hủy tải: bấm nút Hủy màu vàng. ReelTuck sẽ dừng hẳn mọi tiến trình tải; phần tải dở (đuôi .part) có thể xóa an toàn.",
            "doi thu muc luu mac dinh huy dung tai cancel", "Mở Cài đặt", "settings"),
        new("faq-private",
            "Video riêng tư, giới hạn độ tuổi hoặc bị chặn theo khu vực?",
            "Những video này cần đăng nhập tài khoản có quyền xem nên ReelTuck không tải được. ReelTuck chỉ tải video công khai, ai cũng xem được mà không cần đăng nhập.",
            "rieng tu private do tuoi khu vuc quoc gia chan", null, null),
        new("faq-network",
            "Báo lỗi mạng, hoặc nền tảng tạm thời chặn lượt tải?",
            "Kiểm tra lại Wi-Fi / cáp mạng rồi bấm Thử lại. Nếu YouTube báo cần xác minh \"không phải robot\", hãy đợi vài phút hoặc thử đổi mạng " +
            "(ví dụ phát Wi-Fi từ điện thoại). Tải liên tục quá nhiều video trong thời gian ngắn cũng có thể bị chặn tạm thời.",
            "mang internet wifi ket noi robot bot chan 429", null, null),
        new("faq-where",
            "File tải về nằm ở đâu?",
            "Trong thư mục ở ô \"Lưu vào\" (mặc định là thư mục Tải về / Downloads của bạn). Bấm Mở thư mục ngay sau khi tải xong, " +
            "hoặc vào màn Lịch sử để mở lại file bất kỳ lúc nào.",
            "file o dau thu muc downloads tai ve tim", "Mở Lịch sử", "history"),
        new("faq-log",
            "\"Nhật ký kỹ thuật\" dùng để làm gì?",
            "Đây là bản ghi chi tiết quá trình tải, dành cho việc kiểm tra lỗi. Bình thường bạn không cần mở. Khi gặp lỗi lạ, " +
            "hãy mở mục này ở màn Tải video, bấm \"Sao chép log\" rồi dán gửi cho người hỗ trợ qua Zalo, Messenger hoặc email.",
            "nhat ky log ky thuat sao chep gui ho tro", null, null),
    ];

    public static readonly Shortcut[] Shortcuts =
    [
        new(["Ctrl", "V"], "Dán link vào màn Tải video (khi không đang gõ trong ô nhập liệu)"),
        new(["Enter"], "Bắt đầu tải"),
        new(["F1"], "Mở Hướng dẫn"),
        new(["Esc"], "Đóng hộp thoại, xóa ô tìm kiếm"),
    ];

    public static readonly string[] Tips =
    [
        "Dán cả đoạn chữ chia sẻ (ví dụ từ TikTok) cũng được — ReelTuck tự lọc ra đường link.",
        "Màn Lịch sử lưu lại mọi lượt tải: bấm Tải lại để tải lại video bất kỳ lúc nào.",
        "Mạng chậm hoặc video dài? Chọn 720p để tải nhanh hơn mà vẫn đủ nét.",
        "ReelTuck nhớ thư mục lưu và chất lượng bạn chọn lần trước.",
    ];

    public const string Copyright =
        "Hãy tôn trọng bản quyền: chỉ tải video để xem cá nhân hoặc khi bạn có quyền sử dụng. " +
        "Không đăng lại, mua bán hay dùng cho mục đích thương mại nội dung của người khác khi chưa được phép.";
}
