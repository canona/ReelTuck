# Thông báo thành phần bên thứ ba (Third-party notices)

Mã nguồn của **ReelTuck** phát hành theo giấy phép [MIT](LICENSE). ReelTuck dùng các thành phần
bên thứ ba dưới đây. Mỗi thành phần thuộc quyền của tác giả tương ứng và theo giấy phép riêng của nó.

## 1. Công cụ chạy ngoài (không nằm trong repo)

Repo **không chứa** file binary của các công cụ này (xem `.gitignore`). ReelTuck chỉ gọi chúng như
một tiến trình riêng.

| Thành phần | Giấy phép | Cách ReelTuck lấy về | Trang chủ |
|---|---|---|---|
| **yt-dlp** | [Unlicense](https://github.com/yt-dlp/yt-dlp/blob/master/LICENSE) | Tự tải `yt-dlp.exe` bản chính thức từ GitHub Releases của yt-dlp về `%LOCALAPPDATA%\ReelTuck\` ở lần dùng đầu, hoặc dùng bản có sẵn trên máy | https://github.com/yt-dlp/yt-dlp |
| **yt-dlp-ejs** | [Unlicense](https://github.com/yt-dlp/ejs/blob/main/LICENSE); có kèm các gói thành phần theo giấy phép **MIT** / **ISC** | Đi kèm bên trong `yt-dlp.exe` bản chính thức | https://github.com/yt-dlp/ejs |
| **FFmpeg / ffprobe** | Tùy bản build: **LGPL v2.1+**, **GPL v2+/v3** hoặc **non-free** (không được phân phối lại) | Người dùng tự cài, ví dụ `winget install Gyan.FFmpeg`, hoặc tự chép vào cạnh `ReelTuck.exe` | https://ffmpeg.org/legal.html |
| **JS runtime**: Node.js / Deno / Bun / QuickJS | Node.js: MIT · Deno: MIT · Bun: MIT · QuickJS: MIT | Người dùng tự cài. ReelTuck chỉ tìm trong `PATH` | nodejs.org · deno.com · bun.sh · bellard.org/quickjs |

> **Ghi chú về `yt-dlp.exe`:** bản `.exe` chính thức được đóng gói kèm trình thông dịch Python và một số
> thư viện, mỗi thư viện theo giấy phép riêng. Chi tiết xem mục *Dependencies* trong README
> và trang Releases của yt-dlp.

> ⚠️ **Lưu ý cho người đóng gói bản Release:** nếu bạn **đính kèm** `ffmpeg.exe` / `ffprobe.exe`
> (hoặc `yt-dlp.exe`, `node.exe`...) vào file zip/installer, bạn phải:
> 1. Kiểm tra giấy phép **của đúng bản build** đó. Phần lớn bản FFmpeg cho Windows có bật thành phần GPL
>    (x264, x265...), vì vậy cả gói phát hành phải tuân thủ GPL: kèm văn bản giấy phép, ghi rõ nguồn và cách lấy mã nguồn.
>    Không phân phối lại bản build có cờ `--enable-nonfree`.
> 2. Kèm file giấy phép tương ứng (LICENSE / COPYING) trong gói phát hành.
> 3. Ghi rõ phiên bản và nơi tải.
>
> Cách an toàn nhất: **không** đính kèm FFmpeg, để người dùng tự cài qua `winget`. Màn hình
> *Hướng dẫn → Kiểm tra hệ thống* của ReelTuck đã hướng dẫn việc này.

## 2. Thư viện .NET được biên dịch vào ứng dụng

| Gói NuGet | Phiên bản | Giấy phép | Bản quyền |
|---|---|---|---|
| [WPF-UI](https://github.com/lepoco/wpfui) (`WPF-UI`, `WPF-UI.Abstractions`) | 4.3.0 | MIT | © 2021-2025 Leszek Pomianowski and WPF UI Contributors |
| .NET 8 Runtime / WPF (người dùng cài *.NET Desktop Runtime 8*) | 8.0 | MIT | © .NET Foundation and Contributors |

WPF-UI có dùng lại thành phần từ `sbaeumlisberger/VirtualizingWrapPanel` (MIT), `microsoft/fluentui-system-icons` (MIT),
`dotnet/wpf` (MIT), `microsoft/microsoft-ui-xaml` (MIT) và font *Segoe Fluent Icons*. Xem `ThirdPartyNotices.txt`
trong gói NuGet `WPF-UI`.

## 3. Chỉ dùng khi phát triển / kiểm thử (không nằm trong bản phát hành)

| Gói NuGet | Giấy phép |
|---|---|
| xUnit (`xunit`, `xunit.runner.visualstudio`) | Apache-2.0 |
| Microsoft.NET.Test.Sdk | MIT |

## 4. Nhãn hiệu

YouTube, Facebook và TikTok là nhãn hiệu của các chủ sở hữu tương ứng. ReelTuck là dự án độc lập,
không liên kết và không được các công ty này bảo trợ. Người dùng tự chịu trách nhiệm tuân thủ điều khoản
sử dụng của từng nền tảng và luật bản quyền. Chỉ nên tải nội dung của chính mình, nội dung được phép,
hoặc để dùng cá nhân hợp pháp.
