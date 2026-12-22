using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ReelTuck.App.Services;

/// <summary>
/// Logo & icon của ứng dụng. Thứ tự ưu tiên:
/// 1) file assets\logo.png / assets\app.ico đặt cạnh ReelTuck.exe (thay file là app nhận ngay khi mở lại);
/// 2) bản nhúng sẵn trong exe;
/// 3) logo vector vẽ bằng code (luôn có, không phụ thuộc file).
/// </summary>
public static class BrandAssets
{
    private static ImageSource? _logo;
    private static ImageSource? _icon;

    public static ImageSource Logo => _logo ??= FromFile("logo.png") ?? FromResource("logo.png") ?? (ImageSource)VectorLogo();

    public static ImageSource WindowIcon => _icon ??= IconFromFile() ?? FromResource("app.ico") ?? Render(VectorLogo(), 256);

    private static string AssetPath(string name) => Path.Combine(AppContext.BaseDirectory, "assets", name);

    private static BitmapSource? FromFile(string name)
    {
        var path = AssetPath(name);
        if (!File.Exists(path)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad; // không khóa file, thay file thoải mái
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException)
        {
            return null;
        }
    }

    private static BitmapSource? IconFromFile()
    {
        var path = AssetPath("app.ico");
        if (!File.Exists(path)) return null;
        try
        {
            var frame = BitmapFrame.Create(new Uri(path), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            frame.Freeze();
            return frame;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException)
        {
            return null;
        }
    }

    private static BitmapSource? FromResource(string name)
    {
        try
        {
            var info = Application.GetResourceStream(new Uri($"pack://application:,,,/assets/{name}"));
            if (info == null) return null;
            using var stream = info.Stream;
            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            frame.Freeze();
            return frame;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException)
        {
            return null;
        }
    }

    // Đồng bộ với assets\logo.svg (lưới 512): đổi logo thì chép lại path data và mã màu vào đây.
    private const string CardPath =
        "F0 M188,84 L324,84 Q346,84 346,106 L346,218 Q346,228 356,228 L377,228 Q408,228 386.1,249.9 L274.4,361.6 " +
        "Q256,380 237.6,361.6 L125.9,249.9 Q104,228 135,228 L156,228 Q166,228 166,218 L166,106 Q166,84 188,84 Z " +
        "M220,208.1 L220,271.9 Q220,296 240.9,284 L296.7,252.2 Q318,240 296.7,227.8 L240.9,196 Q220,184 220,208.1 Z";

    /// <summary>Logo vector dự phòng — cùng thiết kế với assets\logo.svg.</summary>
    public static DrawingImage VectorLogo()
    {
        var navy = new SolidColorBrush(Color.FromRgb(0x1B, 0x26, 0x3C));
        var ivory = new SolidColorBrush(Color.FromRgb(0xFC, 0xFA, 0xF2));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 512, 512))));
        group.Children.Add(new GeometryDrawing(navy, null, new RectangleGeometry(new Rect(16, 16, 480, 480), 104, 104)));
        group.Children.Add(new GeometryDrawing(ivory, null, Geometry.Parse(CardPath)));
        group.Children.Add(new GeometryDrawing(ivory, null, new RectangleGeometry(new Rect(148, 404, 216, 32), 16, 16)));
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static BitmapSource Render(ImageSource source, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) dc.DrawImage(source, new Rect(0, 0, size, size));
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }
}
