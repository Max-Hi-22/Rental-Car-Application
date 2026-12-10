[CmdletBinding()]
param([string]$Server = '.\SQLEXPRESS', [switch]$PhotosOnly)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Server) -or $Server.Contains(';')) { throw 'Invalid SQL Server instance.' }
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'demo-catalogue-photos.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$manifest = @($manifest)
if ($manifest.Count -ne 20) { throw 'Expected exactly 20 catalogue models.' }
$allTitles = @($manifest | ForEach-Object { $_.files })
if ($allTitles.Count -ne 60 -or @($allTitles | Select-Object -Unique).Count -ne 60) { throw 'Expected 60 distinct photo sources.' }
$cache = Join-Path (Join-Path $HOME '.car-rental') 'demo-catalogue-v2'
New-Item -ItemType Directory -Path $cache -Force | Out-Null
Add-Type -AssemblyName System.Drawing
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$agent = 'MRcar-Local-Educational-Catalogue/2.0 (local student project; Wikimedia Commons attribution retained)'
$credits = [ordered]@{}
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Invoke-PhotoRequest([scriptblock]$Operation) {
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try { return (& $Operation) }
        catch {
            if ($attempt -eq 3) { throw }
            Start-Sleep -Seconds (4 * $attempt)
        }
    }
}
function Text-FromHtml([string]$Value) {
    return [Net.WebUtility]::HtmlDecode(($Value -replace '<[^>]*>', ' ')) -replace '\s+', ' '
}
function Valid-Cache([string]$Image, [string]$Sidecar, [string]$Title) {
    if (-not (Test-Path -LiteralPath $Image) -or -not (Test-Path -LiteralPath $Sidecar)) { return $false }
    try {
        $metadata = Get-Content -LiteralPath $Sidecar -Raw -Encoding UTF8 | ConvertFrom-Json
        return ($metadata.title -ceq $Title -and $metadata.credit -and $metadata.sha256 -eq (Get-FileHash -LiteralPath $Image -Algorithm SHA256).Hash)
    } catch { return $false }
}

# Keep the original source titles and cache each converted PNG independently.
foreach ($entry in $manifest) {
    $number = [int]$entry.number
    if ($number -lt 1 -or $number -gt 20 -or @($entry.files).Count -ne 3) { throw 'Invalid manifest entry.' }
    $pending = @()
    for ($j = 1; $j -le 3; $j++) {
        $name = "catalogue-car-$number-$j"
        if (-not (Valid-Cache (Join-Path $cache "$name.png") (Join-Path $cache "$name.json") ([string]$entry.files[$j-1]))) {
            $pending += [string]$entry.files[$j-1]
        }
    }
    $pages = @()
    if ($pending.Count -gt 0) {
        $query = 'https://commons.wikimedia.org/w/api.php?action=query&format=json&formatversion=2&prop=imageinfo&iiprop=url%7Cmime%7Cextmetadata&iiurlwidth=960&titles=' + [Uri]::EscapeDataString(($pending -join '|'))
        $response = Invoke-PhotoRequest { Invoke-RestMethod -Uri $query -UserAgent $agent -TimeoutSec 60 }
        if ($response.error) { throw "Commons API error: $($response.error.info)" }
        $pages = @($response.query.pages)
    }
    $vehicleCredits = @()
    for ($j = 1; $j -le 3; $j++) {
        $title = [string]$entry.files[$j-1]
        $name = "catalogue-car-$number-$j"
        $imagePath = Join-Path $cache "$name.png"
        $metadataPath = Join-Path $cache "$name.json"
        if (-not (Valid-Cache $imagePath $metadataPath $title)) {
            $page = $pages | Where-Object { $_.title -ceq $title } | Select-Object -First 1
            if (-not $page -or -not $page.imageinfo) { throw "Missing Commons file: $title. No database changes have been made." }
            $info = $page.imageinfo[0]
            $meta = $info.extmetadata
            $license = (Text-FromHtml ([string]$meta.LicenseShortName.value)).Trim()
            $licenseUrl = ([string]$meta.LicenseUrl.value).Trim()
            $author = (Text-FromHtml ([string]$meta.Artist.value)).Trim()
            $attribution = (Text-FromHtml ([string]$meta.Attribution.value)).Trim()
            if ($attribution) { $author = $attribution }
            if (-not $licenseUrl -and $license -match '^CC0') { $licenseUrl = 'https://creativecommons.org/publicdomain/zero/1.0/' }
            if ($licenseUrl -notmatch '^https?://creativecommons\.org/(licenses/by(-sa)?/|publicdomain/(zero|mark)/)') {
                throw "Unapproved or unknown license for $title : $license ($licenseUrl). Review the source before continuing."
            }
            if (-not $author) {
                if ($licenseUrl -match '/publicdomain/') { $author = 'Public domain' }
                else { throw "Missing required attribution for $title." }
            }
            $source = ([string]$info.descriptionurl).Trim()
            if ($source -notmatch '^https://commons\.wikimedia\.org/') { throw "Invalid source URL for $title." }
            $downloadUrl = if ($info.thumburl) { [string]$info.thumburl } else { [string]$info.url }
            $downloadHost = ([Uri]$downloadUrl).Host
            if (([Uri]$downloadUrl).Scheme -ne 'https' -or $downloadHost -notin @('upload.wikimedia.org','thumb.wikimedia.org')) { throw "Invalid image host for $title." }
            if ([string]$info.mime -notin @('image/jpeg','image/png')) { throw "Unexpected image format for $title." }
            Write-Host "[$number/20][$j/3] Downloading $($entry.model) - $title"
            $tmp = Join-Path $cache "$name.download"
            $png = Join-Path $cache "$name.tmp.png"
            try {
                Invoke-PhotoRequest { Invoke-WebRequest -Uri $downloadUrl -UserAgent $agent -UseBasicParsing -TimeoutSec 90 -OutFile $tmp } | Out-Null
                if ((Get-Item -LiteralPath $tmp).Length -gt 30MB) { throw "Image exceeds safe download size: $title" }
                $img = [Drawing.Image]::FromFile($tmp)
                try {
                    if ($img.Width -lt 240 -or $img.Height -lt 160 -or ([long]$img.Width * $img.Height) -gt 100000000) { throw "Invalid image dimensions: $title" }
                    $scale = [Math]::Min(1.0, 960.0 / [Math]::Max($img.Width, $img.Height))
                    $w = [Math]::Max(1, [int][Math]::Round($img.Width * $scale))
                    $h = [Math]::Max(1, [int][Math]::Round($img.Height * $scale))
                    $bitmap = New-Object Drawing.Bitmap($w, $h)
                    try {
                        $graphics = [Drawing.Graphics]::FromImage($bitmap)
                        try {
                            $graphics.Clear([Drawing.Color]::White)
                            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                            $graphics.DrawImage($img, 0, 0, $w, $h)
                        } finally { $graphics.Dispose() }
                        $bitmap.Save($png, [Drawing.Imaging.ImageFormat]::Png)
                    } finally { $bitmap.Dispose() }
                } finally { $img.Dispose() }
                if ((Get-Item -LiteralPath $png).Length -gt 5MB) { throw "Converted image exceeds 5 MB: $title" }
                $hash = (Get-FileHash -LiteralPath $png -Algorithm SHA256).Hash
                $credit = "$author ($license, $licenseUrl), $source"
                $record = [ordered]@{ title = $title; model = [string]$entry.model; source = $source; author = $author; license = $license; licenseUrl = $licenseUrl; changes = 'Resized, converted to PNG, EXIF metadata removed'; credit = $credit; sha256 = $hash }
                Move-Item -LiteralPath $png -Destination $imagePath -Force
                [IO.File]::WriteAllText($metadataPath, ($record | ConvertTo-Json -Depth 4), $utf8)
            } finally {
                Remove-Item -LiteralPath $tmp,$png -ErrorAction SilentlyContinue
            }
            Start-Sleep -Milliseconds 600
        }
        $record = Get-Content -LiteralPath $metadataPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $vehicleCredits += [string]$record.credit
    }
    $creditText = $vehicleCredits -join '; '
    if ($creditText.Length -gt 1700) { throw "Attribution too long for vehicle $number. Review the photo metadata." }
    $credits[[string]$number] = $creditText
}
if ($credits.Count -ne 20) { throw 'Incomplete catalogue; no database changes have been made.' }
$hashes = @(Get-ChildItem -LiteralPath $cache -Filter 'catalogue-car-*.png' | Get-FileHash -Algorithm SHA256 | Select-Object -ExpandProperty Hash)
if ($hashes.Count -ne 60 -or @($hashes | Select-Object -Unique).Count -ne 60) { throw 'Expected 60 distinct cached PNG files. Review duplicate or extra files.' }
[IO.File]::WriteAllText((Join-Path $cache 'credits.json'), ($credits | ConvertTo-Json -Depth 4), $utf8)
Write-Host "60 reference photos and attribution cached locally: $cache" -ForegroundColor Green
# Publish separate attribution for the reference photographs.
$public = Join-Path (Split-Path $PSScriptRoot -Parent) 'frontend\public'
New-Item -ItemType Directory -Path $public -Force | Out-Null
$sections = foreach ($entry in $manifest) {
    $number = [int]$entry.number
    $model = [Net.WebUtility]::HtmlEncode([string]$entry.model)
    $items = foreach ($j in 1..3) {
        $record = Get-Content -LiteralPath (Join-Path $cache "catalogue-car-$number-$j.json") -Raw -Encoding UTF8 | ConvertFrom-Json
        $credit = [Net.WebUtility]::HtmlEncode([string]$record.credit)
        $source = [Net.WebUtility]::HtmlEncode([string]$record.source)
        $license = [Net.WebUtility]::HtmlEncode([string]$record.licenseUrl)
        "<li>$credit <a href=`"$source`">Source</a> | <a href=`"$license`">License</a> (resized and converted to PNG)</li>"
    }
    "<section id=`"car-$number`"><h2>$model</h2><ol>$($items -join '')</ol></section>"
}
$html = '<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>MRcar - Photo credits</title><style>body{font:16px/1.6 system-ui,sans-serif;max-width:900px;margin:32px auto;padding:0 20px;color:#132f40}a{color:#075f7d}li{overflow-wrap:anywhere;margin:8px 0}section{padding:12px 0;border-bottom:1px solid #d9e3e9}</style><h1>Photo credits</h1><p>Model reference photographs, not actual rental vehicles.</p>' + ($sections -join '') + '</html>'
[IO.File]::WriteAllText((Join-Path $public 'catalogue-photo-credits.html'), $html, $utf8)
if ($PhotosOnly) { return }

# Reuse the existing migration and one-shot seed runner; never drop a database.
$old = [Environment]::GetEnvironmentVariable('Demo__CatalogueV2', 'Process')
try {
    $env:Demo__CatalogueV2 = 'true'
    & (Join-Path $PSScriptRoot 'setup-demo-db.ps1') -Server $Server
} finally {
    [Environment]::SetEnvironmentVariable('Demo__CatalogueV2', $old, 'Process')
}
