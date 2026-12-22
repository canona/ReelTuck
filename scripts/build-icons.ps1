<#
.SYNOPSIS
    Xuất assets/logo.png và assets/app.ico từ vector gốc assets/logo.svg.

.DESCRIPTION
    Dùng bộ dựng hình WPF có sẵn trong Windows nên không cần cài thêm gì
    (chạy được bằng Windows PowerShell 5.1 hoặc PowerShell 7).

    Hỗ trợ tập con SVG mà logo dùng: <rect> (x, y, width, height, rx, ry) và <path d="...">
    (M/L/H/V/C/S/Q/T/A/Z) với thuộc tính fill (#RGB, #RRGGBB, none) và fill-rule (nonzero/evenodd).
    Thuộc tính riêng data-min-size="N": chỉ vẽ phần tử khi kích thước xuất >= N px
    (bỏ chi tiết mảnh ở icon 16/24 px). Không hỗ trợ stroke, gradient, transform, <g>.

    app.ico chứa các cỡ 16, 20, 24, 32, 40, 48, 64 (BMP 32-bit có alpha) và 256 (PNG)
    — đủ bộ tối thiểu 16/24/32/48/256 theo khuyến nghị của Microsoft, thêm 20/40/64 cho màn hình scale 125–200%.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/build-icons.ps1
#>
[CmdletBinding()]
param(
    [string]$Svg,
    [string]$OutDir,
    [int]$LogoSize = 512,
    [int[]]$IconSizes = @(16, 20, 24, 32, 40, 48, 64, 256)
)

$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 chưa có $PSScriptRoot trong khối param nên gán mặc định ở đây
$repoRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if (-not $Svg) { $Svg = Join-Path $repoRoot 'assets\logo.svg' }
if (-not $OutDir) { $OutDir = Join-Path $repoRoot 'assets' }
Add-Type -AssemblyName PresentationCore, WindowsBase

$Svg = (Resolve-Path $Svg).Path
New-Item -ItemType Directory -Force $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path
$inv = [System.Globalization.CultureInfo]::InvariantCulture

function Get-Num([System.Xml.XmlElement]$el, [string]$name, [double]$default = 0) {
    $v = $el.GetAttribute($name)
    if ([string]::IsNullOrWhiteSpace($v)) { return $default }
    return [double]::Parse(($v -replace 'px$', ''), $inv)
}

function Get-Brush([string]$fill) {
    if ([string]::IsNullOrWhiteSpace($fill)) { $fill = '#000000' }
    if ($fill -eq 'none') { return $null }
    if ($fill -match '^#([0-9a-fA-F])([0-9a-fA-F])([0-9a-fA-F])$') {
        $fill = '#' + $Matches[1] * 2 + $Matches[2] * 2 + $Matches[3] * 2
    }
    $brush = New-Object System.Windows.Media.SolidColorBrush ([System.Windows.Media.ColorConverter]::ConvertFromString($fill))
    $brush.Freeze()
    return $brush
}

# ---------- Đọc SVG ----------
[xml]$doc = Get-Content -Raw -Encoding UTF8 $Svg
$root = $doc.DocumentElement
$vb = ($root.GetAttribute('viewBox') -split '[\s,]+' | Where-Object { $_ } | ForEach-Object { [double]::Parse($_, $inv) })
if ($vb.Count -ne 4) { throw "logo.svg cần có viewBox, ví dụ viewBox=""0 0 512 512""." }

$shapes = foreach ($el in $root.ChildNodes) {
    if ($el -isnot [System.Xml.XmlElement]) { continue }
    $geometry = switch ($el.LocalName) {
        'rect' {
            $rx = Get-Num $el 'rx'; $ry = Get-Num $el 'ry' $rx
            if (-not $el.HasAttribute('rx')) { $rx = $ry }
            $rect = New-Object System.Windows.Rect (Get-Num $el 'x'), (Get-Num $el 'y'), (Get-Num $el 'width'), (Get-Num $el 'height')
            New-Object System.Windows.Media.RectangleGeometry $rect, $rx, $ry
        }
        'path' {
            # Cú pháp path data của SVG và WPF giống nhau; F0 = evenodd, F1 = nonzero
            $rule = if ($el.GetAttribute('fill-rule') -eq 'evenodd') { 'F0 ' } else { 'F1 ' }
            [System.Windows.Media.Geometry]::Parse($rule + ($el.GetAttribute('d') -replace '\s+', ' ').Trim())
        }
        { $_ -in 'title', 'desc', 'metadata' } { $null }
        default { Write-Warning "Bỏ qua phần tử <$($el.LocalName)> chưa được hỗ trợ."; $null }
    }
    if ($null -eq $geometry) { continue }
    $geometry.Freeze()
    [pscustomobject]@{
        Geometry = $geometry
        Brush    = Get-Brush $el.GetAttribute('fill')
        MinSize  = [int](Get-Num $el 'data-min-size' 0)
    }
}

# ---------- Dựng ảnh ----------
function New-Bitmap([int]$size) {
    $visual = New-Object System.Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $dc.PushTransform((New-Object System.Windows.Media.MatrixTransform ($size / $vb[2]), 0, 0, ($size / $vb[3]), (-$vb[0] * $size / $vb[2]), (-$vb[1] * $size / $vb[3])))
    foreach ($s in $shapes) {
        if ($s.Brush -and $size -ge $s.MinSize) { $dc.DrawGeometry($s.Brush, $null, $s.Geometry) }
    }
    $dc.Pop()
    $dc.Close()
    $rtb = New-Object System.Windows.Media.Imaging.RenderTargetBitmap $size, $size, 96, 96, ([System.Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($visual)
    # ICO/PNG cần alpha thường (không nhân trước)
    $bgra = New-Object System.Windows.Media.Imaging.FormatConvertedBitmap $rtb, ([System.Windows.Media.PixelFormats]::Bgra32), $null, 0
    $bgra.Freeze()
    return $bgra
}

function Get-PngBytes($bitmap) {
    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $ms = New-Object System.IO.MemoryStream
    $encoder.Save($ms)
    return , $ms.ToArray()
}

# DIB 32-bit cho mục ICO cỡ nhỏ: header 40 byte, chiều cao x2, điểm ảnh BGRA từ dưới lên, mặt nạ AND rỗng
function Get-DibBytes($bitmap) {
    $w = $bitmap.PixelWidth; $h = $bitmap.PixelHeight; $stride = $w * 4
    $pixels = New-Object byte[] ($stride * $h)
    $bitmap.CopyPixels($pixels, $stride, 0)
    $maskRow = [int]([Math]::Floor(($w + 31) / 32) * 4)
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([int]40); $bw.Write([int]$w); $bw.Write([int]($h * 2)); $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]0); $bw.Write([int]($stride * $h + $maskRow * $h)); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $h - 1; $y -ge 0; $y--) { $bw.Write($pixels, $y * $stride, $stride) }
    $bw.Write((New-Object byte[] ($maskRow * $h)))
    $bw.Flush()
    return , $ms.ToArray()
}

# ---------- Ghi file ----------
$logoPath = Join-Path $OutDir 'logo.png'
[System.IO.File]::WriteAllBytes($logoPath, (Get-PngBytes (New-Bitmap $LogoSize)))

$sizes = $IconSizes | Sort-Object -Unique
$images = foreach ($size in $sizes) {
    $bmp = New-Bitmap $size
    if ($size -ge 256) { , (Get-PngBytes $bmp) } else { , (Get-DibBytes $bmp) }
}

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([int16]0); $bw.Write([int16]1); $bw.Write([int16]$sizes.Count)   # ICONDIR
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {                                     # ICONDIRENTRY
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([int16]1); $bw.Write([int16]32); $bw.Write([int]$images[$i].Length); $bw.Write([int]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $bw.Write($img) }
$bw.Flush()
$icoPath = Join-Path $OutDir 'app.ico'
[System.IO.File]::WriteAllBytes($icoPath, $ms.ToArray())

Write-Host ("Đã xuất {0} ({1}x{1}) và {2} (cỡ: {3})." -f $logoPath, $LogoSize, $icoPath, ($sizes -join ', '))
