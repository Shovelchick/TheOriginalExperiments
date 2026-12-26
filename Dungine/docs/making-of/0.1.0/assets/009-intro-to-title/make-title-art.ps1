# Regenerates The.png, Knight.png and PlayButton.png in src/Content/Title (Windows, PowerShell 7).
# Both words use one font; "THE" is drawn at 30% of the size of "KNIGHT".
# Each image is trimmed to the letters, so the game can size them exactly.
Add-Type -AssemblyName System.Drawing

$out = Join-Path $PSScriptRoot '../../../../src/Content/Title'
New-Item -ItemType Directory -Force $out | Out-Null
$family = [System.Drawing.FontFamily]::new('Arial Black')

function Get-WordPath([string]$text, [float]$size) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddString($text, $family, 0, $size, [System.Drawing.PointF]::new(0, 0),
        [System.Drawing.StringFormat]::GenericTypographic)
    $path
}

# Pick the size that makes KNIGHT 2304 px wide: twice its width in a 1280 px window.
$knightSize = 1000 * 2304 / (Get-WordPath 'KNIGHT' 1000).GetBounds().Width

foreach ($word in @(@{ Text = 'KNIGHT'; File = 'Knight.png'; Size = $knightSize },
                    @{ Text = 'THE'; File = 'The.png'; Size = $knightSize * 0.3 })) {
    $path = Get-WordPath $word.Text $word.Size
    $bounds = $path.GetBounds()
    $width = [int][Math]::Ceiling($bounds.Width)
    $height = [int][Math]::Ceiling($bounds.Height)
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.PixelOffsetMode = 'HighQuality'
    $graphics.TranslateTransform(-$bounds.X, -$bounds.Y)
    $graphics.FillPath([System.Drawing.Brushes]::Black, $path)
    $bitmap.Save((Join-Path $out $word.File), [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    "$($word.File): ${width}x$height"
}

# The Play button: white lettering on a black block, twice its size in a 1280x720 window.
$button = [System.Drawing.Bitmap]::new(432, 172)
$graphics = [System.Drawing.Graphics]::FromImage($button)
$graphics.SmoothingMode = 'AntiAlias'
$graphics.PixelOffsetMode = 'HighQuality'
$graphics.Clear([System.Drawing.Color]::Black)
$path = Get-WordPath 'Play' 96
$bounds = $path.GetBounds()
# Centre on the height of the capital and ascender, so the descender of "y" does not lift the word.
$upper = (Get-WordPath 'Pl' 96).GetBounds()
$graphics.TranslateTransform((432 - $bounds.Width) / 2 - $bounds.X, (172 - $upper.Height) / 2 - $upper.Y)
$graphics.FillPath([System.Drawing.Brushes]::White, $path)
$button.Save((Join-Path $out 'PlayButton.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$button.Dispose()
