# 產生 app.ico（多尺寸 PNG-in-ICO）。改圖案後重跑這支，再跑 Build.cmd。
param([string]$Out = (Join-Path $PSScriptRoot '..\app.ico'))

Add-Type -AssemblyName System.Drawing

function New-NoteBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [double]$size
    $m = $s * 0.08          # 外緣留白
    $fold = $s * 0.30       # 折角大小
    $lw = [Math]::Max(1.0, $s * 0.055)

    $paper  = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#FFDE59'))
    $shadow = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#C9A72E'))
    $ink    = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#6B5F22')), $lw
    $edge   = New-Object System.Drawing.Pen ([System.Drawing.ColorTranslator]::FromHtml('#A8891F')), ([Math]::Max(1.0, $s * 0.03))

    # 本體（右下角折起）
    $body = New-Object System.Drawing.Drawing2D.GraphicsPath
    $body.AddLines(@(
        (New-Object System.Drawing.PointF($m, $m)),
        (New-Object System.Drawing.PointF(($s - $m), $m)),
        (New-Object System.Drawing.PointF(($s - $m), ($s - $m - $fold))),
        (New-Object System.Drawing.PointF(($s - $m - $fold), ($s - $m))),
        (New-Object System.Drawing.PointF($m, ($s - $m)))
    ))
    $body.CloseFigure()
    $g.FillPath($paper, $body)
    $g.DrawPath($edge, $body)

    # 折角
    $corner = New-Object System.Drawing.Drawing2D.GraphicsPath
    $corner.AddLines(@(
        (New-Object System.Drawing.PointF(($s - $m - $fold), ($s - $m))),
        (New-Object System.Drawing.PointF(($s - $m), ($s - $m - $fold))),
        (New-Object System.Drawing.PointF(($s - $m - $fold), ($s - $m - $fold)))
    ))
    $corner.CloseFigure()
    $g.FillPath($shadow, $corner)

    # 內文線條
    $x1 = $m + $s * 0.14
    $x2 = $s - $m - $s * 0.14
    foreach ($i in 0, 1, 2) {
        $y = $m + $s * (0.24 + 0.20 * $i)
        $right = $x2
        if ($i -eq 2) { $right = $x2 - $s * 0.22 }
        $g.DrawLine($ink, [single]$x1, [single]$y, [single]$right, [single]$y)
    }

    $g.Dispose(); $paper.Dispose(); $shadow.Dispose(); $ink.Dispose(); $edge.Dispose()
    $body.Dispose(); $corner.Dispose()
    return $bmp
}

# ICO 內的傳統 BMP 圖框（32bpp + AND mask）。
# 不用 PNG-in-ICO：Windows 檔案總管讀得懂，但 .NET 的 Icon 類別畫不出來，
# 系統匣圖示與視窗圖示會掛掉。只有 256 這種大尺寸才值得用 PNG。
function Get-IcoBmpFrame([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width
    $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle -ArgumentList 0, 0, $w, $h
    $data = $bmp.LockBits($rect,
        [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $buf = New-Object byte[] ($stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $buf, 0, $buf.Length)
    $bmp.UnlockBits($data)

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)

    # BITMAPINFOHEADER，高度要寫兩倍（XOR 圖 + AND 遮罩）
    $bw.Write([uint32]40)
    $bw.Write([int32]$w)
    $bw.Write([int32]($h * 2))
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]0)                  # BI_RGB
    $bw.Write([uint32]($w * $h * 4))
    $bw.Write([int32]0)
    $bw.Write([int32]0)
    $bw.Write([uint32]0)
    $bw.Write([uint32]0)

    # 像素由下往上
    for ($y = $h - 1; $y -ge 0; $y--) { $bw.Write($buf, $y * $stride, $w * 4) }

    # AND 遮罩：32bpp 有 alpha 了，整片留 0，但每列仍要補齊到 4 bytes
    $maskRow = [int]([Math]::Floor(($w + 31) / 32) * 4)
    $zeros = New-Object byte[] $maskRow
    for ($y = 0; $y -lt $h; $y++) { $bw.Write($zeros, 0, $maskRow) }

    $bw.Flush()
    $out = $ms.ToArray()
    $bw.Dispose(); $ms.Dispose()
    return $out
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($sz in $sizes) {
    $bmp = New-NoteBitmap $sz
    if ($sz -ge 256) {
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngs += ,@($sz, $ms.ToArray())
        $ms.Dispose()
    } else {
        $pngs += ,@($sz, (Get-IcoBmpFrame $bmp))
    }
    $bmp.Dispose()
}

# 組 ICO：6 bytes 檔頭 + 每張 16 bytes 目錄 + 各張 PNG 資料
$fs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)                 # reserved
$bw.Write([uint16]1)                 # type = icon
$bw.Write([uint16]$pngs.Count)

$offset = 6 + 16 * $pngs.Count
foreach ($p in $pngs) {
    $sz = [int]$p[0]
    $data = [byte[]]$p[1]
    if ($sz -ge 256) { $bw.Write([byte]0); $bw.Write([byte]0) }
    else { $bw.Write([byte]$sz); $bw.Write([byte]$sz) }
    $bw.Write([byte]0)               # colour count
    $bw.Write([byte]0)               # reserved
    $bw.Write([uint16]1)             # planes
    $bw.Write([uint16]32)            # bit count
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($p in $pngs) { $bw.Write([byte[]]$p[1]) }
$bw.Flush()

$full = [System.IO.Path]::GetFullPath($Out)
[System.IO.File]::WriteAllBytes($full, $fs.ToArray())
$bw.Dispose(); $fs.Dispose()
"wrote $full ($((Get-Item $full).Length) bytes, $($pngs.Count) sizes)"
