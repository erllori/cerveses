# Arquitectura — visió general

## Estructura de solució

App **.NET MAUI Blazor Hybrid + Web** amb el gruix del codi en una biblioteca compartida (RCL).

- **`AppCerveses.Shared`** (RCL) — pàgines, models, serveis i lògica; compartida per tots els hosts.
- **`AppCerveses.Web`** — host web (Blazor); serveis de plataforma (escaneig web, cau local).
- **`AppCerveses`** — host MAUI (Android/iOS/Windows/Mac); escaneig natiu amb ZXing, cau local en fitxers.

Veure [[0001-maui-blazor-hybrid-mes-web-amb-rcl]].

## Backend

**Supabase** (veure [[0002-supabase-backend]]): autenticació per email, Postgres (taula `beers`
amb RLS per usuari) i Storage (bucket `beer-photos`). Registre de serveis a `AddAppCervesesCore()`.

## Serveis clau (`AppCerveses.Shared/Services`)

- `IBeerRepository` / `SupabaseBeerRepository` — CRUD de la col·lecció.
- `IAuthService` / `SupabaseAuthService` — sessió d'usuari.
- `IPhotoStorage` / `SupabasePhotoStorage` — pujada de fotos.
- `IBeerLookupService` / `OpenFoodFactsService` — metadades per codi de barres (Open Food Facts / Open Beer Facts).
- `IBarcodeScanner` — escaneig; implementació web (JS) i MAUI (ZXing).
- `CollectionCache` + `ILocalStore` — còpia local per treballar offline.

## Domini

La pertinença a la col·lecció és **booleana** i el codi de barres és **opcional**
(veure [[0003-codi-de-barres-opcional]] i [[Glossari]]).

## Flux principal — "que tinc?"

1. **Escaneig** (`Scan.razor`): l'usuari escaneja o escriu un codi EAN.
2. Es consulta el repositori (o el cau si no hi ha connexió): **"ja la tens?"**.
3. Si la té → fitxa (`BeerDetail`). Si no → alta pre-omplerta (`BeerForm`), amb cerca a Open Food Facts.
