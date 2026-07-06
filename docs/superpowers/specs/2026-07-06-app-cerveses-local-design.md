# Spec — App Cerveses: app Android 100% local, sembrada des de l'Excel + fotos reals

**Data:** 2026-07-06
**Branca:** `feat/app-local-sense-supabase`
**Supera:** el handoff `docs/handoff/2026-07-06-app-cerveses-local-mobile.md` (que donava
les fotos per perdudes; **no ho estan**).

---

## 1. Objectiu

Convertir App Cerveses en una **app d'Android autònoma i 100% local**: tota la
col·lecció al telèfon, **sense Supabase, sense login, sense internet obligatori**.
La col·lecció arrenca **sembrada des de l'Excel original** i **amb les fotos reals**
del catàleg (ja reduïdes i empaquetades dins l'app).

## 2. Font de dades (verificada)

Excel: `CERVESES BONA  121 (AQUESTA ÉS L'EXCEL CORRECTE).xlsx`, full **`Hoja1`**,
**1131 files de dades**, columnes **A–P**. Fotos: ~1.586 fitxers JPG referenciats
(1.092 davant + 494 darrere/xapa), a mida completa (~2 GB en cru, mitjana 1,3 MB),
al nivell superior de la mateixa carpeta. Coincidència nom↔fitxer verificada: 99,9%.

### Mapping de columnes Excel → `Beer`

| Excel | Camp `Beer` | Nota |
|---|---|---|
| B | `SeqNum` | Número de catàleg (int) |
| F | `Name` | |
| G (ORIGEN) | `Country` | |
| H (TIPUS) | `Container` | llauna/botella |
| I (CAPACITAT) | `Capacity` | text cru (p.ex. "330 ML") |
| J (LLOC COMPRA) | `PurchasePlace` | |
| K (MARCA) | `Brand` | |
| L (COLOR) | `Color` | |
| M (CARACTERÍSTIQUES) | `Description` | |
| N (DATA CADUCITAT) | `ExpiryDate` | parse best-effort (§5.3) |
| O (DATA COMPRA) | `PurchaseDate` | parse best-effort (§5.3) |
| P (OBSERVACIONS) | `Notes` | |
| E | `StorageLocation` | localització física (p.ex. "4 x 3a Dalt", "CAIXA 10", "B3") |
| C | `FrontPhotoUrl` | nom de fitxer de la foto del davant (no URL) |
| D | `BackPhotoUrl` | nom de fitxer de la foto del darrere/xapa (buit si no n'hi ha) |
| A | — | **ignorada** (numeració secundària parcial) |

No hi ha `Barcode`, `Style` ni `Abv` a l'Excel → queden buits/null a la sembra.
La col·lecció real: 1093 cerveses, 1092 amb foto davant, 494 amb foto darrere,
1081 amb localització. Verificat contra l'Excel amb parser DOM (`[xml]`).
`ImageUrl` (Open Food Facts) es manté buit a la sembra.

## 3. Model

`Beer` (`AppCerveses.Shared/Models/Beer.cs`) passa a **POCO net**:

- Treure herència `BaseModel` i tots els atributs `Supabase.Postgrest`
  (`[Table]`, `[Column]`, `[PrimaryKey]`) i els `using` de Supabase.
- Treure `UserId`. `CreatedAt` es manté com a `DateTime` local simple.
- Es conserven tots els altres camps.
- `FrontPhotoUrl` i `BackPhotoUrl` **canvien de semàntica**: ara contenen un **nom
  de fitxer** (p.ex. `"P1120772.JPG"`), no una URL. Es manté el nom de la propietat
  per minimitzar el diff; s'actualitza el comentari XML.
- `DisplayImage` es manté (`FrontPhotoUrl ?? ImageUrl`) però el seu valor és una
  **referència a resoldre** (§4), no una URL directa.

## 4. Emmagatzematge i fotos (local)

Dos artefactes viuen a `FileSystem.AppDataDirectory`:

- **`collection.json`** — tota la col·lecció (`List<Beer>` serialitzat).
- **`photos/`** — només fotos **noves o editades** per l'usuari.

Les **fotos de sembra** NO es copien a `AppData`: viuen read-only dins l'APK
(§5.1) i es llegeixen per nom quan cal.

Serveis:

- **`LocalBeerRepository : IBeerRepository`** — carrega/desa `collection.json`.
  `Id` autoincremental (màxim actual + 1). `GetByBarcodeAsync` cerca dins la llista.
  Reaprofita el patró de serialització de `CollectionCache` / `ILocalStore`.
- **`LocalPhotoStorage : IPhotoStorage`** — `UploadAsync(bytes, ext, contentType)`
  redueix la imatge a ~1000px JPEG, la desa a `AppData/photos/<guid>.jpg` i retorna
  el **nom de fitxer** (que s'assigna a `FrontPhotoUrl`/`BackPhotoUrl`). Manté la
  signatura de la interfície; el "retorn" ara és un nom, no una URL.
- **`IPhotoResolver` / `PhotoResolver`** (nou) — `Task<string?> ToDataUriAsync(string? reference)`:
  1. Si `reference` és buida → `null`.
  2. Si és una URL (`http…`, cas `ImageUrl`) → retornar-la tal qual.
  3. Si existeix `AppData/photos/<reference>` → llegir bytes → data-URI.
  4. Si no, provar el paquet: `FileSystem.OpenAppPackageFileAsync("seed/photos/<reference>")`
     → data-URI.
  5. Si res → `null`.

  Les pàgines que pinten imatges (Home, Collection, BeerDetail, Scan, `PhotoPicker`)
  criden el resolutor en comptes de posar la referència directament a `<img src>`.
  Cap codi Android específic (res d'interceptar el WebView).

## 5. Sembra

### 5.1 Generació (offline, a la màquina de l'usuari)

Un **script de PowerShell** (no entra a l'app; eina de build única) llegeix la
carpeta de l'Excel i genera, dins el repo, sota `AppCerveses/AppCerveses/Resources/Raw/seed/`:

- **`collection.json`** — els `Beer` mapejats segons §2 (Id assignat seqüencialment).
- **`photos/<nom>.jpg`** — cada foto referenciada, **reduïda a ~1000px (costat llarg),
  JPEG qualitat ~80**, amb `System.Drawing` (ja disponible a Windows PowerShell 5.1;
  cap eina nova).

Ambdós es **committegen al repo** (decisió de l'usuari; ~240 MB de binaris —
compromís conegut, es podrien treure del git més endavant si molesta).
`Resources/Raw/**` s'empaqueta com a `MauiAsset` per defecte.

### 5.2 Import al primer arrencada

A l'arrencada, si `AppData/collection.json` **no existeix o és buit**:
llegir `seed/collection.json` del paquet (`OpenAppPackageFileAsync`) i escriure'l a
`AppData/collection.json` via `LocalBeerRepository`. Les fotos **no** es copien.

### 5.3 Parse de dates (best-effort)

Per `ExpiryDate` i `PurchaseDate` (camps `string`), en generar la sembra:

- Número serial d'Excel (30000–60000) → data (epoch 1899-12-30) → `yyyy-MM-dd`.
- `DD/MM/YYYY` → `yyyy-MM-dd`.
- `MM/YYYY` → `yyyy-MM-01`.
- Qualsevol altra cosa → es desa el **text original tal qual**.

## 6. Eliminacions

- Supabase sencer: client, `IAuthService`, `SupabaseAuthService`,
  `SupabasePhotoStorage`, i totes les crides `Auth.*` de pàgines i `MainLayout`.
- Pantalla de **login**/registre/sortir. Nav i tabs **sempre visibles**.
- Projecte **`AppCerveses.Web`** tret de `AppCerveses.sln`.
- Carpeta `AppCerveses/supabase/`.
- Camps de Supabase a `AppConfig` (i secrets associats).
- `ServiceCollectionExtensions.AddAppCervesesCore`: treure client Supabase + auth;
  registrar `LocalBeerRepository`, `LocalPhotoStorage`, `PhotoResolver`.

## 7. Es conserva

- Gruix de la UI Blazor (RCL `AppCerveses.Shared`).
- Escàner de càmera (`ZXing.Net.Maui.Controls`, `MauiBarcodeScanner`, `ScanPage`).
- Cerca a Open Food Facts (`OpenFoodFactsService`), **opcional**, via internet.

## 8. Build i verificació

- Afegir workload Android; `dotnet build AppCerveses/AppCerveses.csproj -f net10.0-android`.
- Cal **SDK .NET 10 + workload MAUI Android** a la màquina de l'usuari.
- Verificació funcional: primer arrencada sembra la col·lecció; una fitxa mostra la
  foto de sembra; afegir una foto nova amb la càmera la desa a `AppData` i té prioritat.

## 9. Fora d'abast

- Sincronització entre dispositius (era Supabase; descartat).
- iOS / Windows / MacCatalyst (només Android; la resta de targets es poden deixar
  al csproj però no es proven).
- Recuperar fotos velles de Supabase (URLs mortes; irrellevant, tenim les locals).
