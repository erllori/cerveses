# Imatge clicable a l'edició de cervesa — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Substituir els tres controls "seleccionar arxiu" del formulari d'edició de cervesa per una imatge clicable (placeholder quan és buida, foto quan n'hi ha, amb "×" per treure-la).

**Architecture:** Un component Blazor reutilitzable `PhotoPicker.razor` embolcalla un `<InputFile>` ocult dins un `<label>` clicable (sense JS). S'usa 3 cops al `BeerForm.razor`. La lògica de pujada a Supabase Storage es queda al `BeerForm` i s'injecta al component via un delegat `OnPick`.

**Tech Stack:** .NET MAUI Blazor Hybrid + Web, Razor components, CSS amb variables `--ac-*`.

**Nota sobre tests:** El repo no té projecte de test ni bUnit. Muntar-ne un per a aquesta feature de UI seria YAGNI. La verificació de cada tasca és **`dotnet build`** (compilació neta) i, al final, **execució manual** de l'app.

---

### Task 1: Crear el component `PhotoPicker`

**Files:**
- Create: `AppCerveses/AppCerveses.Shared/Components/PhotoPicker.razor`

- [ ] **Step 1: Escriure el component**

Crea `AppCerveses/AppCerveses.Shared/Components/PhotoPicker.razor` amb aquest contingut exacte:

```razor
@namespace AppCerveses.Shared.Components

<label class="photo-picker @(string.IsNullOrEmpty(Url) ? "photo-picker--empty" : "") @(Disabled ? "disabled" : "")">
    @if (string.IsNullOrEmpty(Url))
    {
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
            <path d="M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3Z" />
            <circle cx="12" cy="13" r="3.5" />
        </svg>
        <span>Afegir foto</span>
    }
    else
    {
        <img src="@Url" alt="@Label" />
        <button type="button" class="photo-picker__remove" title="Treure la foto"
                @onclick="RemoveAsync" @onclick:stopPropagation="true" @onclick:preventDefault="true"
                disabled="@Disabled">×</button>
    }
    <InputFile OnChange="HandleChangeAsync" accept="image/*" disabled="@Disabled" style="display:none" />
</label>

@code {
    [Parameter] public string? Url { get; set; }
    [Parameter] public EventCallback<string?> UrlChanged { get; set; }
    [Parameter] public string Label { get; set; } = "Foto";
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public Func<InputFileChangeEventArgs, Task<string?>>? OnPick { get; set; }

    private async Task HandleChangeAsync(InputFileChangeEventArgs e)
    {
        if (OnPick is null) return;
        var url = await OnPick(e);
        if (!string.IsNullOrEmpty(url))
        {
            Url = url;
            await UrlChanged.InvokeAsync(url);
        }
    }

    private async Task RemoveAsync()
    {
        if (Disabled) return;
        Url = null;
        await UrlChanged.InvokeAsync(null);
    }
}
```

Notes de disseny (per si cal raonar-hi):
- `Microsoft.AspNetCore.Components.Forms` (per `InputFile`/`InputFileChangeEventArgs`) i el namespace `AppCerveses.Shared.Components` ja estan a `_Imports.razor`, així que el component és usable sense `@using` addicionals.
- L'`<InputFile>` ocult dins el `<label>` fa que clicar qualsevol punt del requadre obri el selector natiu — sense JS.
- La "×" és un `<button type="button">` amb `@onclick:stopPropagation` i `@onclick:preventDefault` perquè treure la foto no dispari també el selector de fitxers ni enviï el formulari.

- [ ] **Step 2: Compilar per verificar que no trenca res**

Run: `dotnet build AppCerveses/AppCerveses.Web -c Debug`
Expected: `Build succeeded`, 0 errors. (El component encara no s'usa enlloc, però ha de compilar.)

- [ ] **Step 3: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Components/PhotoPicker.razor
git commit -m "feat: component PhotoPicker (imatge clicable per editar foto)"
```

---

### Task 2: Estils del `PhotoPicker`

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/wwwroot/app.css` (afegir al final)

- [ ] **Step 1: Afegir els estils**

Afegeix aquest bloc al final de `AppCerveses/AppCerveses.Shared/wwwroot/app.css`:

```css
/* ============================================================================
   PhotoPicker — imatge clicable per editar fotos al formulari
   ============================================================================ */
.photo-picker {
    display: block;
    position: relative;
    width: 100%;
    min-height: 160px;
    border-radius: 1rem;
    background: var(--ac-surface-2);
    border: 1px solid var(--ac-line);
    cursor: pointer;
    overflow: hidden;
    transition: border-color .15s ease, box-shadow .15s ease;
}
.photo-picker:hover { border-color: var(--ac-amber); }
.photo-picker:focus-within { border-color: var(--ac-amber); box-shadow: 0 0 0 .22rem var(--ac-amber-soft); }

.photo-picker img {
    display: block;
    width: 100%;
    height: 160px;
    object-fit: contain;
    padding: .75rem;
}

.photo-picker--empty {
    border-style: dashed;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    gap: .4rem;
    color: var(--ac-ink-soft);
}
.photo-picker--empty svg { width: 32px; height: 32px; opacity: .7; }
.photo-picker--empty span { font-size: .85rem; font-weight: 600; }

.photo-picker__remove {
    position: absolute;
    top: .5rem; right: .5rem;
    width: 28px; height: 28px;
    border-radius: 50%;
    border: none;
    background: color-mix(in srgb, var(--ac-ink) 55%, transparent);
    color: #fff;
    display: flex; align-items: center; justify-content: center;
    font-size: 1.25rem; line-height: 1;
    cursor: pointer;
}
.photo-picker__remove:hover { background: color-mix(in srgb, var(--ac-ink) 78%, transparent); }

.photo-picker.disabled { opacity: .6; pointer-events: none; }
```

Notes: totes les variables (`--ac-surface-2`, `--ac-line`, `--ac-amber`, `--ac-amber-soft`, `--ac-ink`, `--ac-ink-soft`) ja existeixen a `app.css`.

- [ ] **Step 2: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/wwwroot/app.css
git commit -m "style: estils del PhotoPicker"
```

---

### Task 3: Connectar el `PhotoPicker` al formulari

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Pages/BeerForm.razor` (markup ~118-153 i codi ~181-228)

- [ ] **Step 1: Reemplaçar els tres blocs `<InputFile>` pel `PhotoPicker`**

Substitueix tot el bloc del markup que va des de `<div class="mb-3">` amb el label "Foto pròpia" fins al tancament de l'indicador `_uploading` (actualment línies ~118-153, és a dir des de:

```razor
        <div class="mb-3">
            <label class="form-label">Foto pròpia</label>
            <InputFile class="form-control" OnChange="OnPhotoSelectedAsync" accept="image/*" disabled="@_uploading" />
```

…fins a…

```razor
        @if (_uploading)
        {
            <small class="text-muted">Pujant la foto…</small>
        }
```

) per aquest contingut:

```razor
        <div class="mb-3">
            <label class="form-label">Foto pròpia</label>
            <PhotoPicker @bind-Url="_beer.PhotoUrl" Label="Foto pròpia" Disabled="_uploading" OnPick="UploadAsync" />
        </div>
        <div class="row">
            <div class="col mb-3">
                <label class="form-label">Foto del davant (catàleg)</label>
                <PhotoPicker @bind-Url="_beer.FrontPhotoUrl" Label="Davant" Disabled="_uploading" OnPick="UploadAsync" />
            </div>
            <div class="col mb-3">
                <label class="form-label">Foto del darrere / xapa (catàleg)</label>
                <PhotoPicker @bind-Url="_beer.BackPhotoUrl" Label="Darrere" Disabled="_uploading" OnPick="UploadAsync" />
            </div>
        </div>
        @if (_uploading)
        {
            <small class="text-muted">Pujant la foto…</small>
        }
```

- [ ] **Step 2: Eliminar els tres handlers que ja no s'usen**

Esborra aquests tres mètodes del bloc `@code` (actualment línies ~181-197):

```razor
    private async Task OnPhotoSelectedAsync(InputFileChangeEventArgs e)
    {
        var url = await UploadAsync(e);
        if (url is not null) _beer.PhotoUrl = url;
    }

    private async Task OnFrontSelectedAsync(InputFileChangeEventArgs e)
    {
        var url = await UploadAsync(e);
        if (url is not null) _beer.FrontPhotoUrl = url;
    }

    private async Task OnBackSelectedAsync(InputFileChangeEventArgs e)
    {
        var url = await UploadAsync(e);
        if (url is not null) _beer.BackPhotoUrl = url;
    }
```

(La lògica d'assignació ara la fa el `PhotoPicker` via `@bind-Url`.)

- [ ] **Step 3: Fer que `UploadAsync` re-renderitzi el formulari (spinner "Pujant…")**

Com que ara `UploadAsync` s'invoca des d'un component fill, cal forçar el re-render del formulari perquè es vegi/amagui l'indicador `_uploading`. Reemplaça el mètode `UploadAsync` sencer (actualment ~199-228) per aquest:

```razor
    private async Task<string?> UploadAsync(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null) return null;

        _uploading = true;
        _error = null;
        StateHasChanged();
        try
        {
            const long maxSize = 10 * 1024 * 1024; // 10 MB
            using var ms = new MemoryStream();
            await file.OpenReadStream(maxSize).CopyToAsync(ms);

            var ext = Path.GetExtension(file.Name);
            if (string.IsNullOrEmpty(ext)) ext = ".jpg";

            var url = await Photos.UploadAsync(ms.ToArray(), ext, file.ContentType);
            if (url is null) _error = "No s'ha pogut pujar la foto.";
            return url;
        }
        catch (Exception ex)
        {
            _error = $"Error en pujar la foto: {ex.Message}";
            return null;
        }
        finally
        {
            _uploading = false;
            StateHasChanged();
        }
    }
```

- [ ] **Step 4: Compilar**

Run: `dotnet build AppCerveses/AppCerveses.Web -c Debug`
Expected: `Build succeeded`, 0 errors. (Si surt "OnPhotoSelectedAsync is not defined" o similar, has deixat alguna referència als handlers esborrats — comprova el markup.)

- [ ] **Step 5: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Pages/BeerForm.razor
git commit -m "feat: usar PhotoPicker al formulari d'edicio de cervesa"
```

---

### Task 4: Verificació manual a l'app

**Files:** cap (només execució).

- [ ] **Step 1: Executar l'app**

Executa l'app (Web és el més ràpid per validar UI):

Run: `dotnet run --project AppCerveses/AppCerveses.Web`
(Alternativament, l'app Windows segons la memòria `windows-maui-run`.)

- [ ] **Step 2: Comprovar els criteris d'èxit**

Obre una cervesa → "Editar" (o "Afegir cervesa") i verifica:

1. Cada espai de foto buit mostra un requadre amb vora puntejada, icó de càmera i text "Afegir foto".
2. Clicar el requadre obre el selector natiu de fitxers.
3. En seleccionar una imatge, es puja i apareix dins el requadre.
4. Clicar una imatge ja posada reobre el selector i la substitueix.
5. La "×" de la cantonada treu la foto i torna al placeholder (sense disparar el selector).
6. En desar i tornar al detall, els canvis de foto persisteixen.

- [ ] **Step 3: Marcar la feina com a completa**

Si tots els criteris passen, la feature està acabada. (Opcional: actualitzar l'estat del spec a "Implementat".)
```