<p align="center">
  <img src="assets/logo.png" width="112" alt="Logo ReelTuck" />
</p>

<h1 align="center">ReelTuck</h1>

<p align="center">
  <b>Tải video YouTube, Facebook &amp; TikTok thành MP4</b><br/>
  Ứng dụng Windows gọn nhẹ, giao diện tiếng Việt, dành cho cả người không rành công nghệ.
</p>

<p align="center">
  <a href="LICENSE"><img alt="Giấy phép MIT" src="https://img.shields.io/badge/license-MIT-1B263C" /></a>
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-1B263C" />
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-1B263C" />
</p>

<p align="center">
  <img src="docs/screenshot-main.png" width="820" alt="Màn hình Tải video của ReelTuck" />
</p>

## Tính năng

- **Dán là tải.** Dán link, hoặc dán cả đoạn chữ chia sẻ có kèm link. App tự nhận ra YouTube / Facebook / TikTok,
  kể cả link rút gọn `youtu.be/...`, `facebook.com/share/v/...`, `fb.watch/...`, `vt.tiktok.com/...`.
- **Chọn chất lượng MP4:** Tốt nhất · 1080p Full HD · 720p HD · 480p Nhẹ máy · Chỉ âm thanh (MP3/M4A).
- **Tiến trình dễ hiểu:** tên video, từng giai đoạn (lấy thông tin → tải → ghép hình & tiếng), %, tốc độ, dung lượng, thời gian còn lại.
- **Lỗi nói bằng tiếng Việt**, kèm nút xử lý ngay: *Cập nhật yt-dlp*, *Mở hướng dẫn sửa lỗi*, *Thử lại*.
- **Hủy sạch:** dừng toàn bộ cây tiến trình `yt-dlp` / `ffmpeg` (dùng Windows Job Object), kể cả khi đóng cửa sổ giữa chừng.
- **Hướng dẫn tích hợp:** bắt đầu nhanh 3 bước, cách lấy link theo từng nền tảng, bảng so sánh chất lượng,
  *Kiểm tra hệ thống* (yt-dlp, ffmpeg/ffprobe, JS runtime), FAQ có ô tìm kiếm, phím tắt.
- Lịch sử tải, chế độ Sáng / Tối / Theo Windows, hiển thị nét ở mọi mức scale 100–200%.

## Cài đặt (người dùng)

1. Tải `ReelTuck.exe` ở trang [Releases](https://github.com/canona/ReelTuck/releases).
2. Cài các thành phần cần thiết (nếu máy chưa có). Mở **Terminal** hoặc **PowerShell** rồi chạy:

   ```powershell
   winget install Microsoft.DotNet.DesktopRuntime.8   # bắt buộc: .NET 8 Desktop Runtime
   winget install Gyan.FFmpeg                         # nên có: ghép 1080p+ thành MP4, xuất MP3 (gồm ffprobe)
   winget install OpenJS.NodeJS.LTS                   # nên có: YouTube cần JS runtime (Node.js 22+)
   ```

3. Mở `ReelTuck.exe`. Nếu máy chưa có **yt-dlp**, app tự tải bản chính thức ở lần đầu.

> JS runtime: dùng một trong **Node.js 22+**, **Deno 2.3+**, **Bun 1.2.11+** hoặc **QuickJS 2023-12-09+**
> (theo yêu cầu của yt-dlp 2026.12.06). Vào *Hướng dẫn → Kiểm tra hệ thống* và bấm **Kiểm tra ngay** để xem máy đã đủ chưa.

## Phát triển

Yêu cầu: Windows 10/11 và [.NET SDK 8](https://dotnet.microsoft.com/download) trở lên.

```powershell
git clone https://github.com/canona/ReelTuck.git
cd ReelTuck

dotnet build ReelTuck.slnx                  # build toàn bộ
dotnet run --project src/ReelTuck.App       # chạy app
dotnet test ReelTuck.slnx                   # chạy unit test
```

### Build file `.exe`

```powershell
dotnet publish src/ReelTuck.App -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none -o publish
```

Kết quả nằm trong `publish\`: `ReelTuck.exe` (một file, cần .NET 8 Desktop Runtime) và thư mục `assets\` (logo, icon).
Muốn exe chạy được cả trên máy chưa cài .NET thì đổi thành `--self-contained true` (file lớn hơn nhiều).

### Logo & icon

Vector gốc là `assets/logo.svg`. Sau khi sửa, xuất lại `logo.png` và `app.ico`:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/build-icons.ps1
```

Chi tiết xem [assets/README.md](assets/README.md).

### Cấu trúc

```
ReelTuck.slnx
├─ src/ReelTuck.Core/         Lõi xử lý (không phụ thuộc UI): parser tiến độ yt-dlp, dựng tham số,
│                             chạy tiến trình + Job Object, phân loại lỗi, làm sạch tên file, kiểm tra công cụ
├─ src/ReelTuck.App/          Giao diện WPF + WPF-UI (Fluent): Tải video · Lịch sử · Hướng dẫn · Cài đặt
├─ tests/ReelTuck.Core.Tests/ Unit test xUnit cho phần lõi
├─ assets/                    logo.svg (gốc), logo.png, app.ico
├─ scripts/build-icons.ps1    Xuất PNG/ICO từ SVG
└─ docs/                      Ảnh chụp màn hình
```

### Dữ liệu ứng dụng

| Nội dung | Vị trí |
|---|---|
| Cài đặt, lịch sử | `%APPDATA%\ReelTuck\` (`settings.json`, `history.json`) |
| `yt-dlp.exe` tự tải, nhật ký lỗi | `%LOCALAPPDATA%\ReelTuck\` |
| Thư mục lưu video mặc định | Thư mục **Tải về (Downloads)** của tài khoản Windows đang dùng (lấy động, không ghi cứng) |

App tìm công cụ theo thứ tự: cạnh `ReelTuck.exe` → `tools\` cạnh exe → `%LOCALAPPDATA%\ReelTuck\` → `PATH`.

## Ký số (Code signing policy)

Từ các bản phát hành sau 1.0.0, `ReelTuck.exe` được build tự động bằng GitHub Actions và ký số.
Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
Xem [Code signing policy](CODE_SIGNING_POLICY.md): ai được duyệt ký, quyền riêng tư, cách gỡ cài đặt.

### Phát hành bản mới

1. Cập nhật `<Version>` trong `src/ReelTuck.App/ReelTuck.App.csproj` (ví dụ `1.0.1`) và commit.
2. Gắn tag rồi đẩy lên:
   ```powershell
   git tag v1.0.1
   git push origin v1.0.1
   ```
3. Workflow [Build & Release](.github/workflows/build.yml) sẽ test, build, gửi yêu cầu ký lên SignPath
   (người duyệt bấm **Approve** trên SignPath), rồi tự tạo GitHub Release kèm file zip và mã SHA-256.
   Tag có hậu tố như `v1.1.0-beta.1` sẽ được đánh dấu *pre-release*.

## Gỡ cài đặt

ReelTuck chạy trực tiếp, không cài vào hệ thống. Muốn gỡ: xóa thư mục chứa `ReelTuck.exe`,
rồi xóa `%APPDATA%\ReelTuck` và `%LOCALAPPDATA%\ReelTuck`.

## Giấy phép & bản quyền

- Mã nguồn ReelTuck: [MIT](LICENSE).
- Thành phần bên thứ ba (yt-dlp, yt-dlp-ejs, FFmpeg, WPF-UI...): xem [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
  Nếu bạn **đính kèm FFmpeg** trong bản phát hành, hãy kiểm tra kỹ giấy phép của đúng bản build đó (LGPL / GPL / non-free).
- ReelTuck không liên kết với YouTube, Facebook hay TikTok. Chỉ tải nội dung của chính bạn, nội dung được phép,
  hoặc để dùng cá nhân hợp pháp. Hãy tôn trọng bản quyền của người tạo nội dung.
