# Imatge clicable a l'edició de cervesa

**Data:** 2026-06-08
**Estat:** Aprovat (pendent d'implementar)

## Problema

Al formulari d'edició (`BeerForm.razor`) les tres fotos (pròpia, davant, darrere) s'editen
amb controls `<InputFile class="form-control">`, és a dir el típic botó "seleccionar arxiu".
És poc visual i no permet veure/canviar la foto d'un sol clic.

## Objectiu

Que cada espai de foto sigui **una imatge clicable**: cliques i la canvies. Sense
afegir-hi un botó separat de selecció de fitxer.

## Decisions (acordades)

- **On:** només al formulari d'edició (`BeerForm.razor`). La pàgina de detall no canvia.
- **Estat buit:** placeholder amb icó de càmera + text "Afegir foto".
- **Estat amb foto:** mostra la imatge; clicar-la reobre el selector per substituir-la.
- **Esborrar:** una "×" a la cantonada permet treure la foto (torna a l'estat buit).
- El camp manual "URL de la imatge" es manté igual.

## Disseny

### Component nou: `Components/PhotoPicker.razor`

Component reutilitzable usat 3 cops (foto pròpia, davant, darrere).

Paràmetres:

- `Url` (`string?`) + `UrlChanged` (`EventCallback<string?>`) → suport `@bind-Url`.
- `Label` (`string`) → text descriptiu de l'espai (ex. "Foto del davant").
- `Disabled` (`bool`) → lligat a `_uploading` del formulari.
- `OnPick` (`Func<InputFileChangeEventArgs, Task<string?>>`) → delega la pujada al
  `BeerForm`, que reté la lògica `UploadAsync` (Supabase Storage). Retorna la URL o `null`.

Comportament intern:

- Sense JS: l'`<InputFile>` va dins un `<label>` amb `style="display:none"` (o equivalent),
  i el requadre clicable **és** aquest `<label>`. Clicar el requadre dispara el selector
  natiu del navegador.
- En seleccionar fitxer → crida `OnPick`; si retorna URL no nul·la →
  `UrlChanged.InvokeAsync(url)`.
- La "×" (visible només quan hi ha `Url`) → `UrlChanged.InvokeAsync(null)`. Només buida
  el camp del model; **no** esborra el fitxer del Storage (mateix comportament que la
  substitució actual). Es consolida en desar.
- Mentre `Disabled`, el requadre no és clicable.

### Canvis a `BeerForm.razor`

- Els tres blocs `<InputFile>` actuals (línies ~118-149) es reemplacen per:
  ```razor
  <PhotoPicker @bind-Url="_beer.PhotoUrl"     Label="Foto pròpia"            Disabled="_uploading" OnPick="UploadAsync" />
  <PhotoPicker @bind-Url="_beer.FrontPhotoUrl" Label="Foto del davant"        Disabled="_uploading" OnPick="UploadAsync" />
  <PhotoPicker @bind-Url="_beer.BackPhotoUrl"  Label="Foto del darrere / xapa" Disabled="_uploading" OnPick="UploadAsync" />
  ```
- `UploadAsync(InputFileChangeEventArgs)` es manté i passa a ser el delegat `OnPick`.
- Els handlers `OnPhotoSelectedAsync`/`OnFrontSelectedAsync`/`OnBackSelectedAsync` ja no
  calen (la lògica d'assignació passa al component via `@bind-Url`).
- L'indicador "Pujant la foto…" (`_uploading`) es manté.

### Estils (`wwwroot/app.css`)

Classes noves seguint les variables existents (radius 1rem, `--ac-line`,
`--ac-surface-2`, accent `--ac-amber` en hover/focus):

- `.photo-picker` — requadre base (igual mida que `.detail-img`-ish, alçada ~160px,
  `object-fit: contain`).
- `.photo-picker--empty` — vora puntejada + icó + text centrats.
- `.photo-picker__remove` — "×" a la cantonada superior dreta.

## Abast — el que NO es toca

- Pàgina de detall (`BeerDetail.razor`).
- Camp "URL de la imatge" manual.
- Lògica de pujada a Supabase Storage (`IPhotoStorage` / `UploadAsync`).
- No s'esborren fitxers del Storage en treure/substituir (igual que ara).

## Criteris d'èxit

1. Al formulari, cada espai sense foto mostra placeholder clicable amb icó + "Afegir foto".
2. Clicar un espai obre el selector natiu de fitxers.
3. En seleccionar, es puja i la imatge apareix al requadre.
4. Clicar una imatge ja posada permet substituir-la.
5. La "×" la treu i torna al placeholder.
6. En desar, els canvis de foto persisteixen com fins ara.
