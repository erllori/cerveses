# Auto-login invisible Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Treure la pantalla d'iniciar sessió: l'app entra sola amb el compte configurat i amaga tota la UI de comptes, conservant les dades existents.

**Architecture:** Auto-login invisible. `SupabaseAuthService.InitializeAsync()` fa `SignIn` en silenci amb credencials guardades a `AppConfig.cs` si no hi ha sessió viva. La UI deixa de dependre de `Auth.IsSignedIn` i s'esborra tot rastre de login/registre/sortir. Cap canvi a Supabase (esquema, RLS, Storage) ni al model `Beer`.

**Tech Stack:** .NET 10 Blazor (host Web = Blazor Server `InteractiveServer`; host MAUI Windows), Supabase (`supabase-csharp`).

## Global Constraints

- Cap canvi a l'esquema de Supabase, RLS, Storage (`beer-photos`) ni al model `Beer`.
- `AppConfig.cs` està al `.gitignore` i NO es puja mai; les credencials reals hi viuen.
- No es pot compilar ni executar en l'entorn de treball (SDK 8 vs. `net10.0`). Verificació per tasca = inspecció de codi i consistència de referències; la prova final la fa l'usuari executant l'app a Visual Studio.
- Idioma de la UI i comentaris: català, seguint l'estil existent.

---

### Task 1: Constants de credencials a la configuració

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Config/AppConfig.cs.example`
- (Usuari, fora de git) `AppCerveses/AppCerveses.Shared/Config/AppConfig.cs`

**Interfaces:**
- Produces: `AppConfig.AutoLoginEmail` (string), `AppConfig.AutoLoginPassword` (string) — consumides per la Task 2.

- [ ] **Step 1: Afegir els camps a l'exemple de config**

A `AppConfig.cs.example`, dins de la classe `AppConfig`, afegir sota `SupabaseAnonKey`:

```csharp
    // Credencials del compte amb què l'app entra automàticament a l'arrencada
    // (auto-login invisible: no es mostra cap pantalla d'entrar). Posa-hi el
    // teu email i contrasenya reals de Supabase a AppConfig.cs.
    public const string AutoLoginEmail = "el-teu-email@exemple.com";
    public const string AutoLoginPassword = "LA-TEVA-CONTRASENYA";
```

- [ ] **Step 2: Documentar que l'usuari ha d'omplir AppConfig.cs**

Recordatori (no és codi): l'usuari ha d'afegir les mateixes dues constants amb els valors reals al seu `AppConfig.cs` local. Sense elles el projecte no compilarà (la Task 2 les referencia).

- [ ] **Step 3: Verificar**

Inspecció: `AppConfig.cs.example` conté `AutoLoginEmail` i `AutoLoginPassword` amb el tipus `const string`.

- [ ] **Step 4: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Config/AppConfig.cs.example
git commit -m "feat: constants de credencials per a l'auto-login"
```

---

### Task 2: Auto-login a SupabaseAuthService.InitializeAsync

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs`

**Interfaces:**
- Consumes: `AppConfig.AutoLoginEmail`, `AppConfig.AutoLoginPassword` (Task 1); mètode existent `SignInAsync(email, password)`.
- Produces: en acabar `InitializeAsync()`, si hi ha connexió i credencials vàlides, `IsSignedIn == true`.

- [ ] **Step 1: Afegir el `using` de la config**

A dalt de `SupabaseAuthService.cs`, sota `using System.Text.Json;`:

```csharp
using AppCerveses.Shared.Config;
```

- [ ] **Step 2: Afegir el pas d'auto-login al final del bloc protegit**

Dins de `InitializeAsync()`, just abans del `}` que tanca el `try` (després del bloc que restaura la sessió desada), afegir:

```csharp
            // Auto-login invisible: si després de restaurar no hi ha sessió,
            // entra sol amb les credencials configurades. Si falla (sense
            // internet o credencials dolentes) l'app arrenca igual i les
            // lectures cauen a CollectionCache.
            if (!IsSignedIn && !string.IsNullOrWhiteSpace(AppConfig.AutoLoginEmail))
            {
                try
                {
                    await SignInAsync(AppConfig.AutoLoginEmail, AppConfig.AutoLoginPassword);
                }
                catch
                {
                    // Auto-login fallit: seguim sense sessió, l'app degrada a cau.
                }
            }
```

Nota: `SignInAsync` ja persisteix la sessió i dispara `AuthStateChanged`, així que no cal fer-ho aquí.

- [ ] **Step 3: Verificar**

Inspecció: `InitializeAsync` acaba amb el bloc d'auto-login dins del `try`/`finally` (el `_gate.Release()` segueix al `finally`). El `using AppCerveses.Shared.Config;` hi és.

- [ ] **Step 4: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs
git commit -m "feat: auto-login silenciós a l'arrencada"
```

---

### Task 3: MainLayout sense UI de comptes

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Layout/MainLayout.razor`

**Interfaces:**
- Consumes: `IAuthService` (només per `InitializeAsync`).
- Produces: layout que mostra nav + tabbar sempre; botó d'ajustos amb selector de Tema; cap referència a `UserEmail`, `SignOutAsync`, `AuthStateChanged`, `IsSignedIn` ni `href="login"`.

- [ ] **Step 1: Nav superior sempre visible**

Substituir el bloc `@if (Auth.IsSignedIn) { <nav class="appbar-nav"> ... </nav> }` per la `nav` sense el `@if` (mostrar sempre):

```razor
            <nav class="appbar-nav">
                <NavLink class="apptab" href="" Match="NavLinkMatch.All">Inici</NavLink>
                <NavLink class="apptab" href="scan">Escanejar</NavLink>
                <NavLink class="apptab" href="collection">Col·lecció</NavLink>
            </nav>
```

- [ ] **Step 2: Substituir el bloc `appbar-actions` (menú de compte + botó Entrar) per un menú d'ajustos només amb Tema**

Reemplaçar tot el `<div class="appbar-actions"> ... </div>` per:

```razor
        <div class="appbar-actions">
            <div class="account">
                <button class="avatar" @onclick="ToggleMenu" aria-label="Ajustos" title="Ajustos">
                    <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1Z" /></svg>
                </button>
                @if (_menuOpen)
                {
                    <div class="menu-backdrop" @onclick="CloseMenu"></div>
                    <div class="menu">
                        <div class="menu-row">
                            <span>Tema</span>
                            <div class="theme-seg" role="group" aria-label="Tema">
                                <button class="@(_theme == "light" ? "on" : "")" @onclick="@(() => SetThemeAsync("light"))" title="Clar" aria-label="Clar">
                                    @SunIcon
                                </button>
                                <button class="@(_theme == "dark" ? "on" : "")" @onclick="@(() => SetThemeAsync("dark"))" title="Fosc" aria-label="Fosc">
                                    @MoonIcon
                                </button>
                            </div>
                        </div>
                    </div>
                }
            </div>
        </div>
```

- [ ] **Step 3: Tabbar inferior sempre visible**

Substituir `@if (Auth.IsSignedIn) { <nav class="tabbar"> ... </nav> }` per la `nav class="tabbar"` sense el `@if` (mantenir el contingut intern intacte).

- [ ] **Step 4: Netejar el `@code`**

- Treure `@implements IDisposable` de la capçalera.
- Treure el camp `private string Initial => ...`.
- A `OnInitializedAsync`, deixar només:

```csharp
    protected override async Task OnInitializedAsync()
    {
        await Auth.InitializeAsync();
    }
```

- Treure `OnAuthChanged`, la subscripció `Auth.AuthStateChanged += ...`, la desubscripció i el mètode `Dispose`, i el mètode `SignOutAsync`.
- Conservar: `_menuOpen`, `ToggleMenu`, `CloseMenu`, `_theme`, `_themeModule`, `OnAfterRenderAsync`, `SetThemeAsync`, `SunIcon`, `MoonIcon`.
- Es pot treure `@inject NavigationManager Nav` si ja no s'usa (només l'usava `SignOutAsync`).

- [ ] **Step 5: Verificar**

Inspecció (grep dins del fitxer): cap ocurrència de `IsSignedIn`, `UserEmail`, `SignOutAsync`, `AuthStateChanged`, `IDisposable`, `href="login"`, `Entrar`.

- [ ] **Step 6: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Layout/MainLayout.razor
git commit -m "feat: layout sense UI de comptes (nav sempre, menu nomes tema)"
```

---

### Task 4: Home sense hero de deslogat

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Home.razor`

- [ ] **Step 1: Treure la branca de "no has entrat"**

Eliminar tot el bloc `@if (!Auth.IsSignedIn) { <section class="hero"> ...Comença — Entrar... </section> } else {` i el `}` de tancament de l'`else`, deixant el contingut de la col·lecció al nivell superior de la pàgina.

- [ ] **Step 2: Treure el guard del codi**

A `OnInitializedAsync`, substituir:

```csharp
        await Auth.InitializeAsync();
        if (!Auth.IsSignedIn) { _loading = false; return; }
```

per:

```csharp
        await Auth.InitializeAsync();
```

- [ ] **Step 3: Treure la injecció d'Auth si queda sense ús**

Si després dels canvis `Auth` només s'usa per `InitializeAsync`, mantenir `@inject IAuthService Auth`. (S'usa a `OnInitializedAsync`, per tant es conserva.)

- [ ] **Step 4: Verificar**

Inspecció: cap `!Auth.IsSignedIn` ni `href="login"` a `Home.razor`; la vista de col·lecció es renderitza sempre.

- [ ] **Step 5: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Pages/Home.razor
git commit -m "feat: home mostra sempre la col·leccio"
```

---

### Task 5: Collection i Scan sense guard de login

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Collection.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/Scan.razor`

- [ ] **Step 1: Collection — treure l'estat buit de deslogat**

Substituir:

```razor
@if (!Auth.IsSignedIn)
{
    <div class="empty-state">Has d'<a href="login">entrar</a> per veure la teva col·lecció.</div>
}
else if (_loading)
```

per:

```razor
@if (_loading)
```

- [ ] **Step 2: Collection — treure el guard del codi**

A `OnInitializedAsync`, substituir:

```csharp
        await Auth.InitializeAsync();
        if (!Auth.IsSignedIn) return;
```

per:

```csharp
        await Auth.InitializeAsync();
```

- [ ] **Step 3: Scan — treure l'estat buit de deslogat**

Substituir:

```razor
    @if (!Auth.IsSignedIn)
    {
        <div class="empty-state">Has d'<a href="login">entrar</a> per escanejar.</div>
    }
    else
    {
        @if (Scanner.IsSupported)
```

per (obrint el bloc de contingut sense el `@if/else`):

```razor
    @if (Scanner.IsSupported)
```

...i eliminar la clau `}` de tancament de l'`else` corresponent al final d'aquest bloc. Verificar l'aparellament de claus després de l'edició.

- [ ] **Step 4: Verificar**

Inspecció: cap `!Auth.IsSignedIn` ni `href="login"` a `Collection.razor` ni `Scan.razor`; claus `@if`/`else` ben aparellades.

- [ ] **Step 5: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Pages/Collection.razor AppCerveses/AppCerveses.Shared/Pages/Scan.razor
git commit -m "feat: collection i scan sense guard de login"
```

---

### Task 6: BeerDetail i BeerForm sense redirecció a login

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Pages/BeerDetail.razor`
- Modify: `AppCerveses/AppCerveses.Shared/Pages/BeerForm.razor`

- [ ] **Step 1: BeerDetail — treure la redirecció**

A `OnInitializedAsync`, substituir:

```csharp
        await Auth.InitializeAsync();
        if (!Auth.IsSignedIn) { Nav.NavigateTo("login"); return; }
```

per:

```csharp
        await Auth.InitializeAsync();
```

- [ ] **Step 2: BeerForm — treure la redirecció**

A `OnInitializedAsync`, substituir:

```csharp
        await Auth.InitializeAsync();
        if (!Auth.IsSignedIn) { Nav.NavigateTo("login"); return; }
```

per:

```csharp
        await Auth.InitializeAsync();
```

- [ ] **Step 3: Verificar**

Inspecció: cap `NavigateTo("login")` ni `!Auth.IsSignedIn` als dos fitxers. `@inject IAuthService Auth` es conserva (s'usa per `InitializeAsync`).

- [ ] **Step 4: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Pages/BeerDetail.razor AppCerveses/AppCerveses.Shared/Pages/BeerForm.razor
git commit -m "feat: beer detail i form sense redireccio a login"
```

---

### Task 7: Eliminar la pàgina de Login

**Files:**
- Delete: `AppCerveses/AppCerveses.Shared/Pages/Login.razor`

- [ ] **Step 1: Confirmar que ja no hi ha referències a la ruta `login`**

Grep a tot `AppCerveses.Shared`, `AppCerveses.Web`, `AppCerveses`: cap `href="login"` ni `NavigateTo("login")` (netejats a les tasques 3–6).

- [ ] **Step 2: Esborrar el fitxer**

```bash
git rm AppCerveses/AppCerveses.Shared/Pages/Login.razor
```

- [ ] **Step 3: Verificar**

Inspecció: `Login.razor` no existeix; cap referència a `SignUpAsync` enlloc (només quedava a `Login.razor`).

- [ ] **Step 4: Commit**

```bash
git commit -m "feat: eliminar la pagina d'entrar"
```

---

### Task 8: Aprimar IAuthService i SupabaseAuthService

**Files:**
- Modify: `AppCerveses/AppCerveses.Shared/Services/IAuthService.cs`
- Modify: `AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs`

**Interfaces:**
- Produces: interfície reduïda amb `IsSignedIn`, `UserId`, `InitializeAsync`, `SignInAsync`. Sense `UserEmail`, `SignUpAsync`, `SignOutAsync`, `AuthStateChanged`.

- [ ] **Step 1: Reduir la interfície**

`IAuthService.cs` queda així:

```csharp
namespace AppCerveses.Shared.Services;

/// <summary>Autenticació contra Supabase (un sol compte, auto-login invisible).</summary>
public interface IAuthService
{
    bool IsSignedIn { get; }
    Guid? UserId { get; }

    /// <summary>Restaura la sessió persistida o entra automàticament amb el compte configurat.</summary>
    Task InitializeAsync();

    /// <summary>Inicia sessió. Retorna <c>null</c> si va bé, o el missatge d'error.</summary>
    Task<string?> SignInAsync(string email, string password);
}
```

- [ ] **Step 2: Treure els membres no usats de la implementació**

A `SupabaseAuthService.cs`:
- Treure la propietat `public string? UserEmail => ...`.
- Treure `public event Action? AuthStateChanged;`.
- Treure els mètodes `SignUpAsync` i `SignOutAsync` sencers.
- A `SignInAsync`, treure la línia `AuthStateChanged?.Invoke();` (deixant `await PersistAsync(); return null;`).
- A `InitializeAsync`, dins del bloc de restauració de sessió, substituir `if (IsSignedIn) AuthStateChanged?.Invoke();` per `// sessió restaurada` (o eliminar la línia).
- Conservar: `IsSignedIn`, `UserId`, `InitializeAsync`, `SignInAsync`, `PersistAsync`, `ClearSavedAsync`, `StoredSession`, el pas d'auto-login de la Task 2.

- [ ] **Step 3: Verificar**

Inspecció (grep a tot el projecte): cap ús de `UserEmail`, `SignUpAsync`, `SignOutAsync`, `AuthStateChanged` (ni a la interfície, ni a la implementació, ni a cap `.razor`). `SignInAsync` segueix cridat des d'`InitializeAsync`.

- [ ] **Step 4: Commit**

```bash
git add AppCerveses/AppCerveses.Shared/Services/IAuthService.cs AppCerveses/AppCerveses.Shared/Services/SupabaseAuthService.cs
git commit -m "refactor: aprimar IAuthService (nomes auto-login intern)"
```

---

### Task 9: Verificació final de l'usuari

**Files:** cap (verificació manual).

- [ ] **Step 1:** L'usuari afegeix `AutoLoginEmail` i `AutoLoginPassword` amb els valors reals al seu `AppConfig.cs` local.
- [ ] **Step 2:** `dotnet build AppCerveses/AppCerveses.Web` (o Visual Studio) compila sense errors.
- [ ] **Step 3:** `dotnet run --project AppCerveses/AppCerveses.Web`: en obrir l'app apareix directament la col·lecció, sense pantalla d'entrar, amb les dades existents.
- [ ] **Step 4:** No hi ha cap botó/enllaç d'entrar, registrar-se ni sortir. El menú d'ajustos canvia el tema.
- [ ] **Step 5:** (Opcional) Amb la xarxa tallada, l'app arrenca i mostra les dades en cau sense petar.

---

## Self-Review

- **Cobertura de l'spec:** credencials a config (T1); auto-login a `InitializeAsync` (T2); MainLayout sense comptes, tema conservat (T3); Home sense hero (T4); Login eliminat (T7); IAuthService aprimat (T8); comportament d'arrencada sense parpelleig, implícit en nav sempre visible (T3). Afegit no explícit a l'spec però requerit pel criteri 3 ("cap enllaç d'entrar"): guards de Collection/Scan/BeerDetail/BeerForm (T5, T6).
- **Fora d'abast respectat:** cap tasca toca esquema, RLS, Storage, model `Beer` ni `CollectionCache`.
- **Consistència de referències:** `SignInAsync` conservat i cridat des d'`InitializeAsync`; `IsSignedIn`/`UserId` conservats; `UserEmail`/`SignUpAsync`/`SignOutAsync`/`AuthStateChanged` eliminats a T8 només després de treure'n tots els usos (T3–T7).
