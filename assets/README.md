# Bộ nhận diện ReelTuck

| File | Vai trò | Ghi chú |
|---|---|---|
| `logo.svg` | **Vector gốc**: mọi file khác đều xuất từ đây | Lưới 512×512, chỉ dùng hình đặc. Mã màu ghi trong comment đầu file |
| `logo.png` | Header màn Tải video, thanh điều hướng, title bar, trang Giới thiệu, README | 512×512, nền ngoài góc bo trong suốt |
| `app.ico` | Icon file .exe (Explorer, ghim Taskbar) và icon cửa sổ (Taskbar, Alt+Tab) | Các cỡ 16, 20, 24, 32, 40, 48, 64, 256 |
| `logo_source.png` | Ảnh ý tưởng gốc để lấy mẫu màu | Không dùng trong app |

Bảng màu: xanh mực `#1B263C`, kem ngà `#FCFAF2` (lấy mẫu từ `logo_source.png`).

## Sửa logo

1. Sửa `logo.svg`. Muốn đổi màu thì tìm và thay 2 mã màu ở trên.
2. Xuất lại PNG và ICO (dùng WPF có sẵn trong Windows, không cần cài thêm gì):

   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/build-icons.ps1
   ```

3. Build lại app để icon của file `.exe` được cập nhật (xem README ở gốc repo).
4. Nếu sửa hình (path data), chép path mới vào `CardPath` trong `src/ReelTuck.App/Services/BrandAssets.cs`.
   Đây là logo vector dự phòng, chỉ dùng khi cả file PNG lẫn bản nhúng trong exe đều không đọc được.

Script chỉ hỗ trợ tập con SVG mà logo đang dùng: `<rect>`, `<path>`, `fill`, `fill-rule`. Thuộc tính riêng
`data-min-size="32"` khiến chi tiết đó không được vẽ ở các cỡ icon nhỏ hơn 32 px.

## Đổi nhanh không cần build

Thay `assets\logo.png` và `assets\app.ico` nằm cạnh `ReelTuck.exe` rồi mở lại app. Logo trong app,
title bar, taskbar và Alt+Tab sẽ đổi theo. Riêng icon của chính file `.exe` trong Explorer thì cần build lại.

Thứ tự app tìm logo: file cạnh exe → bản nhúng trong exe → logo vector trong code.
Vì vậy app không bị lỗi khi lỡ xóa file.
