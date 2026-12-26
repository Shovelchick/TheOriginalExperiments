# Regenerates a text font (Windows, PowerShell 7). By default the one in src/AppData/Game/Fonts/UiFontArt.json;
# for the cards' font, add -ArtFile Game/Fonts/CardFontArt.json:
# one white image per size of the characters listed there, and a JSON file saying where each one is.
param([string]$ArtFile = 'Game/Fonts/UiFontArt.json')

Add-Type -AssemblyName System.Drawing

$appData = Join-Path $PSScriptRoot '../src/AppData'
$art = Get-Content (Join-Path $appData $ArtFile) -Raw | ConvertFrom-Json

# Each character once, in code order. The game draws "?" for any character not listed, so it must be there.
$codes = ($art.characters -join '').ToCharArray() | ForEach-Object { [int]$_ } | Sort-Object -Unique
if ($codes -notcontains 32 -or $codes -notcontains 63) { throw 'The characters must include a space and "?".' }
if ($codes | Where-Object { [char]::IsSurrogate([char]$_) }) { throw 'Characters such as emoji are not supported.' }

$style = if ($art.bold) { [System.Drawing.FontStyle]::Bold } else { [System.Drawing.FontStyle]::Regular }
$format = [System.Drawing.StringFormat]::new([System.Drawing.StringFormat]::GenericTypographic)
$format.FormatFlags = $format.FormatFlags -bor [System.Drawing.StringFormatFlags]::MeasureTrailingSpaces
$pad = 4  # wide enough that a letter that overhangs, such as g, stays out of its neighbour

$atlases = foreach ($size in $art.sizes) {
    $font = [System.Drawing.Font]::new($art.font, $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
    if ($font.Name -ne $art.font) { throw "The font '$($art.font)' is not installed." }

    $probe = [System.Drawing.Bitmap]::new(1, 1)
    $measure = [System.Drawing.Graphics]::FromImage($probe)
    $measure.TextRenderingHint = 'AntiAliasGridFit'
    $lineHeight = [int][Math]::Ceiling($font.GetHeight($measure))

    # Lay the characters out in rows, then draw them.
    $x = 0
    $y = 0
    $glyphs = foreach ($code in $codes) {
        $advance = $measure.MeasureString([string][char]$code, $font, [System.Drawing.PointF]::new(0, 0), $format).Width
        $width = [int][Math]::Ceiling($advance) + 2 * $pad
        if ($x + $width -gt $art.atlasWidth) { $x = 0; $y += $lineHeight + $pad }
        [ordered]@{ code = $code; x = $x; y = $y; width = $width; advance = [Math]::Round($advance, 2) }
        $x += $width
    }

    $bitmap = [System.Drawing.Bitmap]::new([int]$art.atlasWidth, [int]($y + $lineHeight))
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.TextRenderingHint = 'AntiAliasGridFit'
    foreach ($glyph in $glyphs) {
        $graphics.DrawString([string][char]$glyph.code, $font, [System.Drawing.Brushes]::White,
            [System.Drawing.PointF]::new($glyph.x + $pad, $glyph.y), $format)
    }

    $image = $art.file -replace '\.json$', "-$size.png"
    $bitmap.Save((Join-Path $appData $image), [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host "${image}: $($bitmap.Width)x$($bitmap.Height)"
    [ordered]@{ image = $image; size = $size; lineHeight = $lineHeight; padding = $pad; glyphs = @($glyphs) }

    $graphics.Dispose()
    $bitmap.Dispose()
    $measure.Dispose()
    $probe.Dispose()
    $font.Dispose()
}

[ordered]@{ atlases = @($atlases) } | ConvertTo-Json -Depth 5 -Compress |
    Set-Content (Join-Path $appData $art.file)
