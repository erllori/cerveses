# App Cerveses Local Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Convertir App Cerveses en una app Android 100% local (sense Supabase, login ni internet obligatori), sembrada des de l'Excel original i amb les fotos reals empaquetades.

**Architecture:** El model `Beer` passa a POCO. La col·lecció viu en un JSON a `AppDataDirectory` (`LocalBeerRepository`). Les fotos de sembra viuen read-only dins l'APK (`Resources/Raw/seed/photos/`); les noves a `AppData/photos/`. Un `PhotoResolver` converteix un nom de fitxer en data-URI en pintar (bundle-o-AppData). Un script offline de PowerShell genera el JSON de sembra i les fotos reduïdes.

**Tech Stack:** .NET 10 MAUI Blazor Hybrid, C#, `System.Text.Json`, `Microsoft.Maui.Storage.FileSystem`, PowerShell 5.1 + `System.Drawing` (només per generar la sembra).

## Global Constraints

- **Target de build:** `net10.0-android`. Cal **SDK .NET 10 + workload MAUI Android** a la màquina d'execució. L'entorn de brainstorming tenia SDK 8 i **no pot compilar**; la verificació de build es fa a la màquina de l'usuari.
- **Sense framework de tests:** el projecte no en té. La lògica no-trivial (mapping/dates del generador de sembra) porta un self-check `assert` dins el propi script. La resta es verifica amb `dotnet build` + prova funcional a l'emulador/dispositiu.
- **Idioma:** codi i comentaris en català, com la resta del repo. Missatges de commit amb prefix (`feat:`/`refactor:`/`chore:`).
- **Sense dependències noves:** tot amb el que ja hi ha (`System.Text.Json`, `FileSystem`, `System.Drawing` fora de l'app).
- **Fotos:** costat llarg ~1000px, JPEG qualitat ~80. Referències guardades com a **nom de fitxer**, mai URL (excepte `ImageUrl` d'Open Food Facts).
- **Full de l'Excel:** `Hoja1`, files de dades des de la 2, columnes A–P. Mapping a l'spec §2.

---

## Task 1: Generador de sembra (PowerShell offline)

Genera `collection.json` + fotos reduïdes des de la carpeta de l'Excel. Executable a Windows (PowerShell 5.1 + `System.Drawing`). No entra a l'app.

**Files:**
- Create: `tools/seed/Build-Seed.ps1`
- Output (generat, committejat): `AppCerveses/AppCerveses/Resources/Raw/seed/collection.json`
- Output (generat, committejat): `AppCerveses/AppCerveses/Resources/Raw/seed/photos/*.jpg`

**Interfaces:**
- Produces: `collection.json` = array JSON d'objectes `Beer` (mateixos noms de propietat que `Beer.cs`: `Id`, `SeqNum`, `Name`, `Brand`, `Style`, `Abv`, `Country`, `Container`, `Capacity`, `Color`, `PurchasePlace`, `StorageLocation`, `Description`, `ExpiryDate`, `PurchaseDate`, `ImageUrl`, `Notes`, `FrontPhotoUrl`, `BackPhotoUrl`, `Barcode`, `CreatedAt`). `FrontPhotoUrl`/`BackPhotoUrl` = nom de fitxer (o null). Fotos reduïdes a `seed/photos/` amb el mateix nom que a l'Excel.

- [ ] **Step 1: Escriure el script**

`tools/seed/Build-Seed.ps1`:

```powershell
param(
  [string]$ExcelDir = "C:\Users\marti\Desktop\COL.LECCIÓ CERVESES 11-13-2022",
  [string]$Xlsx     = "CERVESES BONA  121 (AQUESTA ÉS L'EXCEL CORRECTE).xlsx",
  [string]$OutDir   = "$PSScriptRoot\..\..\AppCerveses\AppCerveses\Resources\Raw\seed",
  [int]$MaxSide     = 1000,
  [int]$Quality     = 80
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem

$photosOut = Join-Path $OutDir "photos"
New-Item -ItemType Directory -Force -Path $photosOut | Out-Null

# --- Llegir l'xlsx (zip + XML), full Hoja1 = sheet1.xml ---
$xlsxPath = Join-Path $ExcelDir $Xlsx
$tmp = Join-Path $env:TEMP ("xlsx_" + [guid]::NewGuid().ToString("N"))
[System.IO.Compression.ZipFile]::ExtractToDirectory($xlsxPath, $tmp)
[xml]$ssXml = Get-Content (Join-Path $tmp "xl\sharedStrings.xml") -Raw -Encoding UTF8
$ss = @($ssXml.sst.si | ForEach-Object { -join ($_.SelectNodes(".//*[local-name()='t']") | ForEach-Object { $_.'#text' }) })
[xml]$sheet = Get-Content (Join-Path $tmp "xl\worksheets\sheet1.xml") -Raw -Encoding UTF8

function Get-Col([string]$ref) {
  $c = ($ref -replace '\d','')
  $n = 0; foreach ($ch in $c.ToCharArray()) { $n = $n*26 + ([int][char]$ch - 64) }
  return $n - 1
}
$rows = @()
foreach ($row in $sheet.worksheet.sheetData.row) {
  $cells = @{}
  foreach ($c in $row.c) {
    $ci = Get-Col $c.r
    $v = $c.v
    if ($c.t -eq 's' -and $v -ne $null) { $v = $ss[[int]$v] }
    $cells[$ci] = "$v"
  }
  $rows += ,$cells
}

# --- Parse de dates best-effort → yyyy-MM-dd o text original ---
function Convert-Date([string]$raw) {
  $raw = ($raw ?? "").Trim()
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
  return $raw  # text original tal qual
}

function Reduce-Photo([string]$name) {
  if ([string]::IsNullOrWhiteSpace($name) -or $name -notmatch '\.jpe?g$') { return $null }
  $src = Get-ChildItem -Path $ExcelDir -Recurse -Filter $name -File -ErrorAction SilentlyContinue | Select-Object -First 1
  if (-not $src) { Write-Warning "Foto no trobada: $name"; return $null }
  $dst = Join-Path $photosOut $name
  if (Test-Path $dst) { return $name }
  $img = [System.Drawing.Image]::FromFile($src.FullName)
  try {
    $scale = [math]::Min(1.0, $MaxSide / [math]::Max($img.Width, $img.Height))
    $w = [int]($img.Width * $scale); $h = [int]($img.Height * $scale)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.DrawImage($img, 0, 0, $w, $h)
    $enc = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $ep = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality, [long]$Quality)
    $bmp.Save($dst, $enc, $ep)
    $g.Dispose(); $bmp.Dispose()
  } finally { $img.Dispose() }
  return $name
}

# --- Mapejar files → objectes Beer ---
$beers = @()
$id = 0
foreach ($r in $rows | Select-Object -Skip 1) {  # skip header (row 1)
  $seq = $r[1]
  $name = ($r[5] ?? "").Trim()
  if ($seq -eq $null -and $name -eq "") { continue }  # fila buida
  $id++
  $dNum = ($r[3] ?? "").Trim(); if ($dNum -match '\.jpe?g$') { $dNum = "" }
  $storage = (("$dNum " + ($r[4] ?? "").Trim()).Trim() -replace '\s+',' ')
  $front = if (($r[2] ?? "") -match '\.jpe?g$') { $r[2].Trim() } else { $null }
  $backRaw = ($r[3] ?? "").Trim()
  $back  = if ($backRaw -match '\.jpe?g$') { $backRaw } else { $null }
  $beers += [ordered]@{
    Id            = $id
    SeqNum        = if ($seq -match '^\d+$') { [int]$seq } else { $null }
    Barcode       = $null
    Name          = $name
    Brand         = ($r[10] ?? "").Trim()
    Style         = $null
    Abv           = $null
    Country       = ($r[6] ?? "").Trim()
    Container     = ($r[7] ?? "").Trim()
    Capacity      = ($r[8] ?? "").Trim()
    Color         = ($r[11] ?? "").Trim()
    PurchasePlace = ($r[9] ?? "").Trim()
    StorageLocation = $storage
    Description   = ($r[12] ?? "").Trim()
    ExpiryDate    = Convert-Date $r[13]
    PurchaseDate  = Convert-Date $r[14]
    ImageUrl      = $null
    Notes         = ($r[15] ?? "").Trim()
    FrontPhotoUrl = (Reduce-Photo $front)
    BackPhotoUrl  = (Reduce-Photo $back)
    CreatedAt     = "2022-03-11T00:00:00"
  }
}

# --- Self-check: fila 1 (seq 1) = MYTHOS, GRÈCIA, LLAUNA ---
$m = $beers | Where-Object { $_.SeqNum -eq 1 } | Select-Object -First 1
if (-not $m -or $m.Name -ne "MYTHOS" -or $m.Country -ne "GRÈCIA" -or $m.Container -ne "LLAUNA") {
  throw "Self-check FALLAT: la fila seq=1 no mapa a MYTHOS/GRÈCIA/LLAUNA (mapping de columnes trencat)"
}
Write-Host "Self-check OK. Cerveses: $($beers.Count). Fotos: $((Get-ChildItem $photosOut -File).Count)"

$json = $beers | ConvertTo-Json -Depth 4
[System.IO.File]::WriteAllText((Join-Path $OutDir "collection.json"), $json, [System.Text.UTF8Encoding]::new($false))
Remove-Item -Recurse -Force $tmp
```

- [ ] **Step 2: Executar-lo**

Run: `powershell -ExecutionPolicy Bypass -File tools/seed/Build-Seed.ps1`
Expected: `Self-check OK. Cerveses: 1055. Fotos: ~1586` i cap excepció. (El recompte exacte pot variar lleugerament; ha de ser >1000 cerveses i >1500 fotos.)

- [ ] **Step 3: Verificar la sortida**

Run: `powershell -Command "(Get-Content AppCerveses/AppCerveses/Resources/Raw/seed/collection.json -Raw | ConvertFrom-Json).Count"`
Expected: >1000. Obrir `collection.json` i confirmar que la primera cervesa té `Name=MYTHOS`, `FrontPhotoUrl` apunta a un fitxer existent a `seed/photos/`.

- [ ] **Step 4: Commit**

```bash
git add tools/seed/Build-Seed.ps1 AppCerveses/AppCerveses/Resources/Raw/seed
git commit -m "feat: generador de sembra i dades+fotos sembrades des de l'Excel"
```

---

## Task 2: `Beer` → POCO net

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Models/Beer.cs`

**Interfaces:**
- Produces: `Beer` sense herència ni atributs Supabase. Propietats idèntiques excepte que s'elimina `UserId`. `FrontPhotoUrl`/`BackPhotoUrl` documentats com a **nom de fitxer**.

- [ ] **Step 1: Reescriure `Beer.cs`**

```csharp
namespace AppCerveses.Shared.Models;

/// <summary>Una cervesa del catàleg local.</summary>
public class Beer
{
    public long Id { get; set; }

    /// <summary>Codi de barres EAN. Opcional (el catàleg històric no en té).</summary>
    public string? Barcode { get; set; }

    /// <summary>Núm. de catàleg de l'Excel original.</summary>
    public int? SeqNum { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Style { get; set; }

    /// <summary>Graduació alcohòlica (% vol).</summary>
    public double? Abv { get; set; }

    /// <summary>Origen / país.</summary>
    public string? Country { get; set; }

    /// <summary>Tipus d'envàs: "llauna" o "botella".</summary>
    public string? Container { get; set; }

    /// <summary>Capacitat (cru, p.ex. "330 ML").</summary>
    public string? Capacity { get; set; }

    public string? Color { get; set; }

    /// <summary>Lloc de compra.</summary>
    public string? PurchasePlace { get; set; }

    /// <summary>Ubicació física dins la col·lecció.</summary>
    public string? StorageLocation { get; set; }

    /// <summary>Característiques (text imprès a l'ampolla).</summary>
    public string? Description { get; set; }

    /// <summary>Data de caducitat (text, format heterogeni).</summary>
    public string? ExpiryDate { get; set; }

    /// <summary>Data de compra (text, format heterogeni).</summary>
    public string? PurchaseDate { get; set; }

    /// <summary>Imatge provinent d'Open Food Facts (URL).</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Notes lliures de l'usuari (OBSERVACIONS).</summary>
    public string? Notes { get; set; }

    /// <summary>Nom de fitxer de la foto del davant (resol via IPhotoResolver).</summary>
    public string? FrontPhotoUrl { get; set; }

    /// <summary>Nom de fitxer de la foto del darrere/xapa (resol via IPhotoResolver).</summary>
    public string? BackPhotoUrl { get; set; }

    /// <summary>Referència d'imatge principal (nom de fitxer o URL d'OFF).</summary>
    public string? DisplayImage => FrontPhotoUrl ?? ImageUrl;

    public DateTime CreatedAt { get; set; }
}
```

- [ ] **Step 2: Commit** (el build encara no compila fins la Task 9; es commiteja igualment)

```bash
git add AppCerveses/AppCerveses.Shared/Models/Beer.cs
git commit -m "refactor: Beer passa a POCO net (fora Supabase.Postgrest)"
```

---

## Task 3: `LocalBeerRepository`

**Files:**
- Create: `AppCerveses/AppCerveses.Shared/Services/LocalBeerRepository.cs`

**Interfaces:**
- Consumes: `ILocalStore` (`GetAsync`/`SetAsync`), `IBeerRepository`.
- Produces: `LocalBeerRepository : IBeerRepository`. Clau d'emmagatzematge: `"collection"` (fitxer `collection.json`). Mètode públic addicional `Task<bool> IsEmptyAsync()` per a l'import de sembra (Task 8).

- [ ] **Step 1: Escriure el servei**

```csharp
using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Col·lecció local persistida com un únic JSON via ILocalStore.</summary>
public class LocalBeerRepository : IBeerRepository
{
    internal const string Key = "collection";
    private readonly ILocalStore _store;

    public LocalBeerRepository(ILocalStore store) => _store = store;

    private async Task<List<Beer>> LoadAsync()
    {
        var json = await _store.GetAsync(Key);
        if (string.IsNullOrEmpty(json)) return new();
        return JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
    }

    private Task SaveAsync(List<Beer> beers) =>
        _store.SetAsync(Key, JsonSerializer.Serialize(beers));

    public async Task<bool> IsEmptyAsync() => (await LoadAsync()).Count == 0;

    public Task<List<Beer>> GetAllAsync() => LoadAsync();

    public async Task<Beer?> GetByIdAsync(long id) =>
        (await LoadAsync()).FirstOrDefault(b => b.Id == id);

    public async Task<Beer?> GetByBarcodeAsync(string barcode) =>
        (await LoadAsync()).FirstOrDefault(b => b.Barcode == barcode);

    public async Task<Beer> AddAsync(Beer beer)
    {
        var beers = await LoadAsync();
        beer.Id = beers.Count == 0 ? 1 : beers.Max(b => b.Id) + 1;
        if (beer.CreatedAt == default) beer.CreatedAt = DateTime.Now;
        beers.Add(beer);
        await SaveAsync(beers);
        return beer;
    }

    public async Task<Beer> UpdateAsync(Beer beer)
    {
        var beers = await LoadAsync();
        var i = beers.FindIndex(b => b.Id == beer.Id);
        if (i >= 0) beers[i] = beer; else beers.Add(beer);
        await SaveAsync(beers);
        return beer;
    }

    public async Task DeleteAsync(long id)
    {
        var beers = await LoadAsync();
        beers.RemoveAll(b => b.Id == id);
        await SaveAsync(beers);
    }

    /// <summary>Reemplaça tota la col·lecció (usat per la sembra inicial).</summary>
    public Task ReplaceAllAsync(List<Beer> beers) => SaveAsync(beers);
}
```

- [ ] **Step 2: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/LocalBeerRepository.cs
git commit -m "feat: LocalBeerRepository (col·lecció en JSON local)"
```

---

## Task 4: `LocalPhotoStorage` + reducció

**Files:**
- Create: `AppCerveses/AppCerveses.Shared/Services/ImageResizer.cs`
- Create: `AppCerveses/AppCerveses.Shared/Services/LocalPhotoStorage.cs`

**Interfaces:**
- Consumes: `IPhotoStorage.UploadAsync(byte[] data, string fileExtension, string contentType)`.
- Produces: `LocalPhotoStorage : IPhotoStorage` → desa JPEG reduït a `{AppDataDirectory}/photos/{guid}.jpg`, retorna el **nom de fitxer** (`"{guid}.jpg"`). `ImageResizer.ToJpeg(byte[] data, int maxSide, int quality)` retorna `byte[]`.
- Consumes: la carpeta `photos` sota `FileSystem.AppDataDirectory` (compartida amb `PhotoResolver`, Task 5).

- [ ] **Step 1: `ImageResizer.cs`** (usa `Microsoft.Maui.Graphics`, ja disponible a MAUI)

```csharp
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;

namespace AppCerveses.Shared.Services;

/// <summary>Redueix imatges a un costat màxim i re-codifica a JPEG.</summary>
public static class ImageResizer
{
    public static byte[] ToJpeg(byte[] data, int maxSide = 1000, float quality = 0.8f)
    {
        using var input = new MemoryStream(data);
        var image = PlatformImage.FromStream(input);
        var scale = Math.Min(1f, maxSide / Math.Max(image.Width, image.Height));
        using var resized = scale < 1f
            ? image.Resize(image.Width * scale, image.Height * scale, ResizeMode.Fit, true)
            : image;
        using var output = new MemoryStream();
        resized.Save(output, ImageFormat.Jpeg, quality);
        return output.ToArray();
    }
}
```

- [ ] **Step 2: `LocalPhotoStorage.cs`**

```csharp
namespace AppCerveses.Shared.Services;

/// <summary>Desa fotos pròpies reduïdes a AppData/photos i retorna el nom de fitxer.</summary>
public class LocalPhotoStorage : IPhotoStorage
{
    public static string PhotosDir => Path.Combine(FileSystem.AppDataDirectory, "photos");

    public async Task<string?> UploadAsync(byte[] data, string fileExtension, string contentType)
    {
        try
        {
            Directory.CreateDirectory(PhotosDir);
            var jpeg = ImageResizer.ToJpeg(data);
            var name = $"{Guid.NewGuid():N}.jpg";
            await File.WriteAllBytesAsync(Path.Combine(PhotosDir, name), jpeg);
            return name;
        }
        catch
        {
            return null;
        }
    }
}
```

- [ ] **Step 3: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/ImageResizer.cs AppCerveses/AppCerveses.Shared/Services/LocalPhotoStorage.cs
git commit -m "feat: LocalPhotoStorage (foto reduïda a AppData, retorna nom)"
```

---

## Task 5: `IPhotoResolver` / `PhotoResolver`

**Files:**
- Create: `AppCerveses/AppCerveses.Shared/Services/IPhotoResolver.cs`
- Create: `AppCerveses/AppCerveses.Shared/Services/PhotoResolver.cs`

**Interfaces:**
- Consumes: `LocalPhotoStorage.PhotosDir`, `FileSystem.OpenAppPackageFileAsync`.
- Produces: `IPhotoResolver` amb `Task<string?> ToDataUriAsync(string? reference)`. Retorna `null`, la URL tal qual (si comença per `http`), o `data:image/jpeg;base64,...`.

- [ ] **Step 1: `IPhotoResolver.cs`**

```csharp
namespace AppCerveses.Shared.Services;

/// <summary>Resol una referència de foto (nom de fitxer o URL) a una cadena pintable a &lt;img src&gt;.</summary>
public interface IPhotoResolver
{
    Task<string?> ToDataUriAsync(string? reference);
}
```

- [ ] **Step 2: `PhotoResolver.cs`**

```csharp
namespace AppCerveses.Shared.Services;

public class PhotoResolver : IPhotoResolver
{
    public async Task<string?> ToDataUriAsync(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;
        if (reference.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return reference;

        // 1) Foto pròpia (nova/editada) a AppData
        var local = Path.Combine(LocalPhotoStorage.PhotosDir, reference);
        if (File.Exists(local))
            return ToDataUri(await File.ReadAllBytesAsync(local));

        // 2) Foto de sembra empaquetada a l'APK
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync($"seed/photos/{reference}");
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return ToDataUri(ms.ToArray());
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static string ToDataUri(byte[] bytes) =>
        $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}";
}
```

- [ ] **Step 3: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/IPhotoResolver.cs AppCerveses/AppCerveses.Shared/Services/PhotoResolver.cs
git commit -m "feat: PhotoResolver (nom de fitxer → data-URI, bundle o AppData)"
```

---

## Task 6: Pintar fotos via resolver a les pàgines

Cada pàgina que pinta `beer.DisplayImage`/`FrontPhotoUrl`/`BackPhotoUrl` directament a `<img src>` ha de resoldre'l abans. Patró: guardar el data-URI resolt a un camp del component i pintar-lo.

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Home.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Collection.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/BeerDetail.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/BeerForm.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Scan.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Components/PhotoPicker.razor`

**Interfaces:**
- Consumes: `IPhotoResolver.ToDataUriAsync`.

- [ ] **Step 1: Inspeccionar cada fitxer**

Run: `git grep -n "DisplayImage\|FrontPhotoUrl\|BackPhotoUrl\|<img" AppCerveses/AppCerveses.Shared/Pages AppCerveses/AppCerveses.Shared/Components`
Anotar cada punt on una referència de foto va directa a `src`.

- [ ] **Step 2: Patró de resolució (llistes)**

Per pàgines amb **llista** (Home, Collection): pre-resoldre a un diccionari a `OnInitializedAsync`/després de carregar. Injectar el resolver a dalt del `.razor`:

```razor
@inject IPhotoResolver PhotoResolver
```

Després de carregar `beers`, resoldre les imatges principals:

```csharp
private Dictionary<long, string?> _thumbs = new();

private async Task ResolveThumbsAsync(IEnumerable<Beer> beers)
{
    foreach (var b in beers)
        _thumbs[b.Id] = await PhotoResolver.ToDataUriAsync(b.DisplayImage);
}
```

I al marcatge, substituir `src="@beer.DisplayImage"` per:

```razor
@if (_thumbs.TryGetValue(beer.Id, out var src) && src is not null)
{
    <img src="@src" ... />
}
```

- [ ] **Step 3: Patró de resolució (fitxa individual)**

Per `BeerDetail`/`BeerForm`/`Scan` (un sol beer): camps `_front`/`_back`:

```csharp
private string? _front;
private string? _back;

protected override async Task OnParametersSetAsync()
{
    _front = await PhotoResolver.ToDataUriAsync(_beer?.FrontPhotoUrl ?? _beer?.ImageUrl);
    _back  = await PhotoResolver.ToDataUriAsync(_beer?.BackPhotoUrl);
}
```

Pintar `@_front` / `@_back` a `src`. (Adaptar els noms de variable del beer al que ja usa cada pàgina — inspeccionar-ho al Step 1.)

- [ ] **Step 4: `PhotoPicker.razor`**

`PhotoPicker` mostra una imatge clicable. Rebre com a paràmetre la **referència** (nom de fitxer) i resoldre-la internament per pintar; en editar, cridar `IPhotoStorage.UploadAsync` (ja fa la reducció) i notificar el nou nom cap amunt via `EventCallback`. Inspeccionar la signatura actual al Step 1 i mantenir-la; només canviar que el `src` passa pel resolver.

- [ ] **Step 5: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Pages AppCerveses/AppCerveses.Shared/Components/PhotoPicker.razor
git commit -m "feat: pintar fotos via PhotoResolver (data-URI) a totes les pàgines"
```

---

## Task 7: Eliminar auth i login

**Files:**
- Delete: `AppCerveses/AppCerveses.Shared/Pages/Login.razor`
- Delete: `AppCerveses/AppCerveses.Shared/Services/IAuthService.cs`
- Delete: `AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs`
- Modify: `AppCerveses/AppCerveses.Shared/Layout/MainLayout.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Home.razor`, `Collection.razor`, `BeerDetail.razor`, `BeerForm.razor`, `Scan.razor`

**Interfaces:**
- Removes: `IAuthService`, tota crida `Auth.*`.

- [ ] **Step 1: Localitzar les crides**

Run: `git grep -n "IAuthService\|@inject.*Auth\|Auth\.\|IsSignedIn\|InitializeAsync" AppCerveses/AppCerveses.Shared`

- [ ] **Step 2: Treure de cada pàgina** l'`@inject IAuthService Auth`, els `@if (Auth.IsSignedIn)`/gates de login, i les crides `await Auth.InitializeAsync()`. Nav i contingut queden **sempre visibles**. Substituir qualsevol redirecció a `/login` per res (o navegar a `/`).

- [ ] **Step 3: `MainLayout.razor`** — treure enllaços de login/registre/sortir i qualsevol gate d'auth; deixar nav i tabs sempre visibles.

- [ ] **Step 4: Esborrar fitxers**

```bash
git rm AppCerveses/AppCerveses.Shared/Pages/Login.razor AppCerveses/AppCerveses.Shared/Services/IAuthService.cs AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs
```

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "refactor: eliminar auth, login i gates de sessió (nav sempre visible)"
```

---

## Task 8: Import de sembra al primer arrencada

**Files:**
- Create: `AppCerveses/AppCerveses.Shared/Services/SeedImporter.cs`
- Modify: `AppCerveses/AppCerveses/MauiProgram.cs` (o el punt d'arrencada de l'app; cridar l'import abans de mostrar la col·lecció)

**Interfaces:**
- Consumes: `LocalBeerRepository.IsEmptyAsync()`, `LocalBeerRepository.ReplaceAllAsync(List<Beer>)`, `FileSystem.OpenAppPackageFileAsync("seed/collection.json")`.
- Produces: `SeedImporter.EnsureSeededAsync()`.

- [ ] **Step 1: `SeedImporter.cs`**

```csharp
using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Carrega la col·lecció sembrada del paquet si el magatzem local és buit.</summary>
public class SeedImporter
{
    private readonly LocalBeerRepository _repo;

    public SeedImporter(IBeerRepository repo) => _repo = (LocalBeerRepository)repo;

    public async Task EnsureSeededAsync()
    {
        if (!await _repo.IsEmptyAsync()) return;
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("seed/collection.json");
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            var beers = JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
            if (beers.Count > 0) await _repo.ReplaceAllAsync(beers);
        }
        catch (FileNotFoundException)
        {
            // Sense sembra empaquetada: arrenca buit.
        }
    }
}
```

- [ ] **Step 2: Registrar i invocar** — registrar `SeedImporter` a la DI (Task 9) i cridar `EnsureSeededAsync()` a l'arrencada de l'app. Punt recomanat: al constructor de `MainLayout` o a un `App`-level init abans de la primera navegació. Inspeccionar `MauiProgram.cs`/`App` per triar el punt i cridar-lo un cop.

- [ ] **Step 3: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/SeedImporter.cs AppCerveses/AppCerveses/MauiProgram.cs
git commit -m "feat: import de sembra al primer arrencada"
```

---

## Task 9: DI wiring (fora Supabase, dins local)

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Services/ServiceCollectionExtensions.cs`
- Modify: `AppCerveses/AppCerveses/MauiProgram.cs`

**Interfaces:**
- Produces: `AddAppCervesesCore` registra `IBeerRepository→LocalBeerRepository`, `IPhotoStorage→LocalPhotoStorage`, `IPhotoResolver→PhotoResolver`, `SeedImporter`, i manté Open Food Facts. `LocalBeerRepository` registrat també com a ell mateix (per a `SeedImporter`).

- [ ] **Step 1: Reescriure `ServiceCollectionExtensions.cs`**

```csharp
using Microsoft.Extensions.DependencyInjection;

namespace AppCerveses.Shared.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registra els serveis compartits (magatzem local, fotos, cerca OFF).</summary>
    public static IServiceCollection AddAppCervesesCore(this IServiceCollection services)
    {
        services.AddScoped<LocalBeerRepository>();
        services.AddScoped<IBeerRepository>(sp => sp.GetRequiredService<LocalBeerRepository>());
        services.AddScoped<IPhotoStorage, LocalPhotoStorage>();
        services.AddScoped<IPhotoResolver, PhotoResolver>();
        services.AddScoped<SeedImporter>();

        // Open Food Facts (cerca opcional per codi de barres, via internet)
        services.AddScoped(_ => new HttpClient());
        services.AddScoped<IBeerLookupService, OpenFoodFactsService>();

        services.AddScoped<CollectionCache>();
        return services;
    }
}
```

- [ ] **Step 2: `MauiProgram.cs`** — treure qualsevol registre directe de `Supabase.Client`/auth i `using Supabase;`. Assegurar que `MauiLocalStore` segueix registrat com a `ILocalStore`. Confirmar que `AddAppCervesesCore()` es crida.

- [ ] **Step 3: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/ServiceCollectionExtensions.cs AppCerveses/AppCerveses/MauiProgram.cs
git commit -m "refactor: DI a serveis locals (fora Supabase)"
```

---

## Task 10: Neteja Supabase (projecte Web, supabase/, AppConfig, fitxers morts)

**Files:**
- Delete: `AppCerveses/AppCerveses.Shared/Services/SupabaseBeerRepository.cs`
- Delete: `AppCerveses/AppCerveses.Shared/Services/SupabasePhotoStorage.cs`
- Delete (carpeta): `AppCerveses/supabase/`
- Delete (projecte): `AppCerveses/AppCerveses.Web/` + treure de `AppCerveses.sln`
- Modify: `AppCerveses/AppCerveses.Shared/Config/AppConfig.cs`
- Modify: `AppCerveses/AppCerveses.Shared/AppCerveses.Shared.csproj` (treure paquets `Supabase`/`Postgrest` si hi són)

**Interfaces:**
- Removes: tota referència a Supabase del codi i la solució.

- [ ] **Step 1: Esborrar fitxers Supabase morts**

```bash
git rm AppCerveses/AppCerveses.Shared/Services/SupabaseBeerRepository.cs AppCerveses/AppCerveses.Shared/Services/SupabasePhotoStorage.cs
git rm -r AppCerveses/supabase
```

- [ ] **Step 2: Treure el projecte Web de la solució**

Run: `dotnet sln AppCerveses/AppCerveses.sln remove AppCerveses/AppCerveses.Web/AppCerveses.Web.csproj`
Després: `git rm -r AppCerveses/AppCerveses.Web`

- [ ] **Step 3: Netejar `AppConfig.cs`** — treure `SupabaseUrl`/`SupabaseAnonKey` i qualsevol secret de Supabase. Si el fitxer queda buit, deixar-lo amb un placeholder o esborrar-lo i treure'n les referències. (És gitignored; comprovar amb `git status` que no s'exposa.)

- [ ] **Step 4: Treure paquets NuGet de Supabase** de `AppCerveses.Shared.csproj` (i de `AppCerveses.csproj` si n'hi ha). Run: `git grep -n "Supabase\|Postgrest" -- '*.csproj'` i eliminar aquestes `<PackageReference>`.

- [ ] **Step 5: Confirmar que no queden referències**

Run: `git grep -in "supabase\|postgrest" -- '*.cs' '*.razor' '*.csproj'`
Expected: cap resultat (o només comentaris/docs històrics fora del codi).

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "chore: eliminar Supabase (projecte Web, supabase/, config i paquets)"
```

---

## Task 11: Workload Android + verificació de build i funcional

**Files:**
- Modify (si cal): `AppCerveses/AppCerveses/AppCerveses.csproj` (deixar només/assegurar target `net10.0-android`; la resta de targets es poden mantenir però no es proven).

**Interfaces:** cap nou.

- [ ] **Step 1: Instal·lar workload**

Run: `dotnet workload install maui-android`
Expected: instal·lació correcta (cal .NET 10 SDK).

- [ ] **Step 2: Build**

Run: `dotnet build AppCerveses/AppCerveses/AppCerveses.csproj -f net10.0-android`
Expected: `Build succeeded`, 0 errors. Corregir errors de compilació residuals (usings de Supabase, referències a `IAuthService`, etc.).

- [ ] **Step 3: Prova funcional** (emulador Pixel 7 o dispositiu; veure memòria `android-emulator-testing`)

- Primer arrencada: la col·lecció apareix sembrada (>1000 cerveses).
- Obrir una fitxa amb `FrontPhotoUrl`: es veu la foto de sembra.
- Afegir una foto nova amb la càmera a una cervesa: es desa i té prioritat en tornar a obrir.
- Nav i tabs visibles sense cap login.

- [ ] **Step 4: Commit** (si hi ha hagut ajustos)

```bash
git add -A
git commit -m "chore: build Android verd i ajustos finals"
```

---

## Self-Review (fet)

- **Cobertura de l'spec:** §2 mapping → Task 1. §3 model → Task 2. §4 repo/fotos/resolver → Tasks 3–6. §5 sembra/import/dates → Tasks 1 i 8. §6 eliminacions → Tasks 7,9,10. §7 conservats → intactes (OFF a Task 9). §8 build → Task 11. Tot cobert.
- **Placeholders:** els Steps de pàgines (Task 6/7/8 Step 2) demanen inspeccionar signatures existents perquè el marcatge concret varia per fitxer; el patró de codi es dona complet. No hi ha TODO/TBD de lògica.
- **Consistència de tipus:** `ReplaceAllAsync`/`IsEmptyAsync` definits a Task 3 i consumits a Task 8. `IPhotoResolver.ToDataUriAsync` definit a Task 5 i consumit a Task 6. `ImageResizer.ToJpeg` definit a Task 4 i usat a `LocalPhotoStorage`. Noms coherents.
```
