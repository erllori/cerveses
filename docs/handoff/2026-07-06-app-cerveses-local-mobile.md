# Handoff — App Cerveses: passar a app mòbil 100% local (sense Supabase)

**Data:** 2026-07-06
**Branca base recomanada:** `master` (aquest doc s'hi commiteja)
**On continuar:** l'ordinador on hi ha l'**Excel** original del catàleg de cerveses.

---

## 1. Objectiu

Convertir App Cerveses en una **app d'Android autònoma** que guarda tota la
col·lecció **al propi telèfon**, sense Supabase, sense login i sense internet
obligatori. La font de dades passa a ser l'**Excel original** del catàleg (que
NO és al repositori; el té l'usuari a un altre ordinador).

## 2. Com hem arribat aquí (context)

1. Petició inicial: treure el login i que les dades no siguin "per usuari",
   conservant les dades existents.
2. Primera direcció triada: **auth-login invisible** (mantenir Supabase, entrar
   sol a l'arrencada). Es va **implementar** a la branca
   `feat/auto-login-invisible` (spec i pla a `docs/superpowers/`).
3. **Gir de 180°:** l'usuari ja no pot fer anar Supabase. Es decideix
   abandonar Supabase del tot i anar a **local al mòbil**.
   → La branca `feat/auto-login-invisible` queda **obsoleta** (tota la capa
   d'auth s'elimina). Es pot esborrar o ignorar. NO continuïs sobre ella.

## 3. Descobriments clau del codi (ja verificats)

- L'app **ja és .NET MAUI multiplataforma**: `AppCerveses/AppCerveses.csproj`
  ja té targets `net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows`.
  Fins ara només s'executava a Windows. **No cal crear cap app nova.**
- Ja porta **escàner de càmera**: `ZXing.Net.Maui.Controls` +
  `AppCerveses/Services/MauiBarcodeScanner.cs` + `AppCerveses/ScanPage.cs`.
- Ja hi ha **magatzem local de fitxers**:
  `AppCerveses/Services/MauiLocalStore.cs` (escriu JSON a
  `FileSystem.AppDataDirectory`), i `AppCerveses.Shared/Services/CollectionCache.cs`
  que ja serialitza `List<Beer>` a JSON via `ILocalStore` (patró reutilitzable).
- La UI (Blazor) viu a `AppCerveses.Shared` (RCL) i es renderitza dins el MAUI
  via BlazorWebView. Les pàgines usen les interfícies
  `IBeerRepository`, `IPhotoStorage`, `IAuthService`.
- El mapping de columnes Beer ↔ Excel està documentat a
  `AppCerveses/supabase/schema.sql` (comentaris de cada columna: `seq_num` =
  "Núm. de catàleg de l'Excel", `barcode`, `name`, `brand`, `style`, `abv`,
  `country`, `container` = llauna/botella, `capacity`, `color`,
  `purchase_place`, `storage_location`, `description`, `expiry_date`,
  `purchase_date`, `notes`, etc.). **Usa'l per fer la sembra des de l'Excel.**

## 4. Decisions de disseny ja acordades amb l'usuari

| Tema | Decisió |
|---|---|
| **Plataforma** | MAUI **Android** només. **Eliminar el projecte `AppCerveses.Web`** i treure'l de `AppCerveses.sln`. |
| **Magatzem de dades** | **Un fitxer JSON** a `FileSystem.AppDataDirectory` amb tota la col·lecció (SQLite descartat: innecessari a escala personal). El model `Beer` passa a POCO net. |
| **Fotos** | Cada foto (reduïda a ~1000px/JPEG) es guarda com a **fitxer propi** al telèfon; la fitxa en guarda **només el nom**. Es mostren **convertint el fitxer a data-URI al vol** en el moment de pintar → així NO cal codi Android especial (res d'interceptar el WebView). Magatzem de dades queda petit. |
| **Sembra** | Convertir l'**Excel** en un fitxer de dades (p. ex. JSON) empaquetat com a **`MauiAsset`** dins l'app; **importar-lo al primer arrencada** si el magatzem és buit. |
| **S'elimina** | Supabase sencer (dades/fotos/**auth**), pantalla de **login**, projecte **Web**, carpeta `AppCerveses/supabase/`, camps Supabase d'`AppConfig`. |
| **Es conserva** | Gruix de la UI, escàner de càmera, cerca a **Open Food Facts** (`OpenFoodFactsService`, opcional, per internet). |
| **Fotos velles de Supabase** | Es donen per **perdudes** (URLs mortes). L'Excel és text → la col·lecció arrenca sense fotos; l'usuari les va afegint. |

## 5. Bloqueig actual / el que falta de l'usuari

**L'Excel original.** No és al repo. Cal que l'usuari el deixi dins la carpeta
del projecte (p. ex. `AppCerveses/`) i digui el nom del fitxer i el nom del
full. Sense ell es pot muntar tota la infraestructura, però la sembra quedarà
buida. Quan hi sigui: inspeccionar-ne les columnes reals, mapar-les segons
`schema.sql`, i generar la llavor.

## 6. Feina d'implementació prevista (esquema, no exhaustiu)

1. `Beer` (`AppCerveses.Shared/Models/Beer.cs`): treure herència `BaseModel` i
   atributs `Supabase.Postgrest` → POCO. Treure `UserId`.
2. Nou `LocalBeerRepository : IBeerRepository` (JSON a `AppDataDirectory`,
   Id autoincremental, cerca per barcode). Reaprofitar patró de `CollectionCache`.
3. Nou `LocalPhotoStorage : IPhotoStorage` (desa fitxer reduït, retorna nom) +
   helper per resoldre nom→data-URI en pintar (tocar `DisplayImage`/les `<img>`
   a Home, Collection, BeerDetail, Scan i `PhotoPicker`).
4. Eliminar `IAuthService`/`SupabaseAuthService` i totes les crides
   `Auth.InitializeAsync()` / `Auth.IsSignedIn` de les pàgines i `MainLayout`
   (nav i tabs sempre visibles; sense login/registre/sortir).
   *(La branca `feat/auto-login-invisible` ja va fer part d'aquesta neteja de UI;
   es pot mirar com a referència però es reimplementa net sobre master.)*
5. `ServiceCollectionExtensions.AddAppCervesesCore`: treure client Supabase +
   auth; registrar repo i photo storage locals.
6. Importador d'Excel → seed asset + import al primer arrencada.
7. Treure el projecte `AppCerveses.Web` de la solució; esborrar `supabase/`;
   netejar `AppConfig`.
8. Afegir workload Android i verificar build:
   `dotnet build AppCerveses/AppCerveses.csproj -f net10.0-android`.

> **Nota d'entorn:** l'entorn on s'ha fet aquest handoff té .NET SDK 8 però el
> projecte és `net10.0` → **no s'hi pot compilar**. Cal fer-ho a la màquina de
> l'usuari (Visual Studio / SDK .NET 10 + workload MAUI Android).

## 7. Artefactes existents (no els dupliquis; referència'ls)

- Mapping de columnes: `AppCerveses/supabase/schema.sql`
- Spec/pla de la direcció **obsoleta** (auto-login), només context històric:
  `docs/superpowers/specs/2026-07-06-auto-login-invisible-design.md`,
  `docs/superpowers/plans/2026-07-06-auto-login-invisible.md`
- Decisions d'arquitectura (Obsidian): `Boveda/Decisions/` (veure
  `0002-supabase-backend.md` — quedarà revertida — i la nota
  `Boveda/Graf/Alternative local storage without sync.md`).

## 8. Suggested skills (per al pròxim agent)

1. **superpowers:brainstorming** — reprèn el disseny quan tinguis l'Excel:
   confirma el mapping de columnes i tanca la sembra. El gruix del disseny ja
   està acordat (secció 4); només queda validar-lo contra l'Excel real.
2. **superpowers:writing-plans** — escriu el pla d'implementació task-by-task.
3. **superpowers:executing-plans** (o subagent-driven-development) — implementa.
4. **superpowers:finishing-a-development-branch** — tanca la feina.

## 9. Notes de seguretat

- `AppConfig.cs` (a `AppCerveses.Shared/Config/`, **gitignored**) conté
  credencials reals de l'usuari. **No el committegis ni n'exposis el contingut.**
  Amb el gir a local, aquest fitxer i tots els secrets de Supabase deixen de
  ser necessaris i s'han d'eliminar de l'app.
