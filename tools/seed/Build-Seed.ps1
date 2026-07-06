param(
  [string]$ExcelDir = "C:\Users\marti\Desktop\COL.LECCIÓ CERVESES 11-13-2022",
  [string]$Xlsx     = "CERVESES BONA  121 (AQUESTA ÉS L'EXCEL CORRECTE).xlsx",
  [string]$OutDir   = "$PSScriptRoot\..\..\AppCerveses\AppCerveses\Resources\Raw\seed",
  [int]$MaxSide     = 1000,
  [int]$Quality     = 80
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$photosOut = Join-Path $OutDir "photos"
New-Item -ItemType Directory -Force -Path $photosOut | Out-Null

# --- Índex de fotos al disc: nom (minúscula) -> ruta completa ---
Write-Host "Indexant fotos..."
$photoIndex = @{}
Get-ChildItem -Path $ExcelDir -Recurse -File -Include *.jpg,*.jpeg -ErrorAction SilentlyContinue | ForEach-Object {
  $k = $_.Name.ToLowerInvariant()
  if (-not $photoIndex.ContainsKey($k)) { $photoIndex[$k] = $_.FullName }
}
Write-Host "  $($photoIndex.Count) fotos indexades."

# --- Llegir l'xlsx (zip + XML), full Hoja1 = sheet1.xml ---
$xlsxPath = Join-Path $ExcelDir $Xlsx
# Obrir amb accés compartit (l'Excel pot estar obert)
$fs = [System.IO.File]::Open($xlsxPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
$zip = New-Object System.IO.Compression.ZipArchive($fs)
function Read-ZipEntry($archive, $path) {
  $e = $archive.GetEntry($path)
  $r = New-Object System.IO.StreamReader($e.Open(), [System.Text.Encoding]::UTF8)
  $t = $r.ReadToEnd(); $r.Dispose(); return $t
}
[xml]$ssXml = Read-ZipEntry $zip "xl/sharedStrings.xml"
$ss = @($ssXml.sst.si | ForEach-Object { -join ($_.SelectNodes(".//*[local-name()='t']") | ForEach-Object { $_.'#text' }) })
[xml]$sheet = Read-ZipEntry $zip "xl/worksheets/sheet1.xml"
$zip.Dispose(); $fs.Dispose()

function Get-Col([string]$ref) {
  $c = ($ref -replace '\d','')
  $n = 0; foreach ($ch in $c.ToCharArray()) { $n = $n*26 + ([int][char]$ch - 64) }
  return $n - 1
}
# cel·la d'una fila com a string (buit si no existeix)
function C($h, $i) { if ($h.ContainsKey($i)) { "$($h[$i])" } else { "" } }

$rows = @()
foreach ($row in $sheet.worksheet.sheetData.row) {
  $cells = @{}
  foreach ($c in $row.c) {
    $ci = Get-Col $c.r
    $v = $c.v
    if ($c.t -eq 's' -and $null -ne $v) { $v = $ss[[int]$v] }
    $cells[$ci] = "$v"
  }
  $rows += ,$cells
}

# --- Parse de dates best-effort → yyyy-MM-dd o text original ---
function Convert-Date([string]$raw) {
  $raw = "$raw".Trim()
  if ($raw -eq "") { return $null }
  if ($raw -match '^\d+(\.\d+)?$') {
    $n = [double]$raw
    if ($n -ge 30000 -and $n -le 60000) {
      return ([datetime]"1899-12-30").AddDays([math]::Floor($n)).ToString("yyyy-MM-dd")
    }
  }
  if ($raw -match '^(\d{1,2})/(\d{1,2})/(\d{4})$') {
    return ("{0:D4}-{1:D2}-{2:D2}" -f [int]$Matches[3],[int]$Matches[2],[int]$Matches[1])
  }
  if ($raw -match '^(\d{1,2})/(\d{4})$') {
    return ("{0:D4}-{1:D2}-01" -f [int]$Matches[2],[int]$Matches[1])
  }
  return $raw
}

$encJpeg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
function Reduce-Photo([string]$name) {
  if ([string]::IsNullOrWhiteSpace($name) -or $name -notmatch '\.jpe?g$') { return $null }
  $key = $name.ToLowerInvariant()
  if (-not $photoIndex.ContainsKey($key)) { Write-Warning "Foto no trobada: $name"; return $null }
  $dst = Join-Path $photosOut $name
  if (Test-Path $dst) { return $name }
  $img = [System.Drawing.Image]::FromFile($photoIndex[$key])
  try {
    $scale = [math]::Min(1.0, $MaxSide / [math]::Max($img.Width, $img.Height))
    $w = [int]($img.Width * $scale); $h = [int]($img.Height * $scale)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.DrawImage($img, 0, 0, $w, $h)
    $ep = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality, [long]$Quality)
    $bmp.Save($dst, $encJpeg, $ep)
    $g.Dispose(); $bmp.Dispose()
  } finally { $img.Dispose() }
  return $name
}

# --- Mapejar files → objectes Beer ---
$beers = @()
$id = 0
foreach ($r in ($rows | Select-Object -Skip 1)) {   # skip header (fila 1)
  $seq  = (C $r 1).Trim()
  $name = (C $r 5).Trim()
  if ($seq -eq "" -and $name -eq "") { continue }    # fila buida
  $id++

  $cCol = (C $r 2).Trim()
  $dCol = (C $r 3).Trim()
  $front = if ($cCol -match '\.jpe?g$') { $cCol } else { $null }
  $back  = if ($dCol -match '\.jpe?g$') { $dCol } else { $null }
  $dNum  = if ($dCol -match '\.jpe?g$') { "" } else { $dCol }
  $storage = (("$dNum " + (C $r 4).Trim()).Trim() -replace '\s+',' ')

  $beers += [ordered]@{
    Id              = $id
    SeqNum          = if ($seq -match '^\d+$') { [int]$seq } else { $null }
    Barcode         = $null
    Name            = $name
    Brand           = (C $r 10).Trim()
    Style           = $null
    Abv             = $null
    Country         = (C $r 6).Trim()
    Container       = (C $r 7).Trim()
    Capacity        = (C $r 8).Trim()
    Color           = (C $r 11).Trim()
    PurchasePlace   = (C $r 9).Trim()
    StorageLocation = $storage
    Description     = (C $r 12).Trim()
    ExpiryDate      = Convert-Date (C $r 13)
    PurchaseDate    = Convert-Date (C $r 14)
    ImageUrl        = $null
    Notes           = (C $r 15).Trim()
    FrontPhotoUrl   = (Reduce-Photo $front)
    BackPhotoUrl    = (Reduce-Photo $back)
    CreatedAt       = "2022-03-11T00:00:00"
  }
}

# --- Self-check: seq=1 → MYTHOS / GRÈCIA / LLAUNA ---
$m = $beers | Where-Object { $_.SeqNum -eq 1 } | Select-Object -First 1
if (-not $m -or $m.Name -ne "MYTHOS" -or $m.Country -ne "GRÈCIA" -or $m.Container -ne "LLAUNA") {
  throw "Self-check FALLAT: la fila seq=1 no mapa a MYTHOS/GRÈCIA/LLAUNA (mapping trencat)"
}
Write-Host "Self-check OK. Cerveses: $($beers.Count). Fotos generades: $((Get-ChildItem $photosOut -File).Count)"

$json = $beers | ConvertTo-Json -Depth 4
[System.IO.File]::WriteAllText((Join-Path $OutDir "collection.json"), $json, [System.Text.UTF8Encoding]::new($false))
Write-Host "Escrit: $(Join-Path $OutDir 'collection.json')"
