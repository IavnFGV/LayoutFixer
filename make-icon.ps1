#Requires -Version 5.1
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$InputPng,

    [Parameter(Position = 1)]
    [string]$OutputIco = "",

    [string[]]$Sizes = @("16", "32", "48", "256")
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$inputPath = (Resolve-Path -LiteralPath $InputPng).Path

if (-not $OutputIco) {
    $baseName = [System.IO.Path]::GetFileNameWithoutExtension($inputPath)
    $dirName = [System.IO.Path]::GetDirectoryName($inputPath)
    $OutputIco = Join-Path $dirName ($baseName + ".ico")
}

$outputPath = [System.IO.Path]::GetFullPath($OutputIco)

$iconSizes = @()
foreach ($sizeText in $Sizes) {
    $size = 0
    if (-not [int]::TryParse($sizeText, [ref]$size)) {
        throw "Invalid size: '$sizeText'"
    }

    if ($size -le 0 -or $size -gt 256) {
        throw "Size must be between 1 and 256: '$sizeText'"
    }

    $iconSizes += $size
}

$iconSizes = $iconSizes | Select-Object -Unique

$original = [System.Drawing.Bitmap]::FromFile($inputPath)

try {
    $fs = [System.IO.File]::Open(
        $outputPath,
        [System.IO.FileMode]::Create,
        [System.IO.FileAccess]::Write
    )

    try {
        $writer = New-Object System.IO.BinaryWriter($fs)

        $writer.Write([UInt16]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]$iconSizes.Count)

        $images = @()

        foreach ($size in $iconSizes) {
            $bmp = New-Object System.Drawing.Bitmap(
                $size,
                $size,
                [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
            )

            try {
                $g = [System.Drawing.Graphics]::FromImage($bmp)
                try {
                    $g.Clear([System.Drawing.Color]::Transparent)
                    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
                    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $g.DrawImage($original, 0, 0, $size, $size)
                }
                finally {
                    $g.Dispose()
                }

                $ms = New-Object System.IO.MemoryStream
                try {
                    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
                    $images += ,([PSCustomObject]@{
                        Size = $size
                        Bytes = $ms.ToArray()
                    })
                }
                finally {
                    $ms.Dispose()
                }
            }
            finally {
                $bmp.Dispose()
            }
        }

        $offset = 6 + (16 * $images.Count)

        foreach ($image in $images) {
            $dim = if ($image.Size -ge 256) { [byte]0 } else { [byte]$image.Size }

            $writer.Write($dim)
            $writer.Write($dim)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]$image.Bytes.Length)
            $writer.Write([UInt32]$offset)

            $offset += $image.Bytes.Length
        }

        foreach ($image in $images) {
            $writer.Write($image.Bytes)
        }

        $writer.Flush()
    }
    finally {
        $fs.Dispose()
    }
}
finally {
    $original.Dispose()
}

Write-Host "Created icon: $outputPath" -ForegroundColor Green
Write-Host "Sizes: $($iconSizes -join ', ')" -ForegroundColor Gray
