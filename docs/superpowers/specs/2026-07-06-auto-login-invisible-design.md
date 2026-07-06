# Auto-login invisible — treure la pantalla d'iniciar sessió

**Data:** 2026-07-06
**Estat:** aprovat, pendent de pla d'implementació

## Objectiu

Eliminar la necessitat d'iniciar sessió a App Cerveses. L'usuari no ha de
veure mai la pantalla d'entrar ni el botó de sortir. Les dades existents del
compte actual s'han de conservar íntegrament.

## Decisió d'estratègia

De les dues vies possibles ("auto-login invisible" vs. "treure el concepte
d'usuari del model de dades"), s'ha triat **auto-login invisible**:

- L'app segueix sent tècnicament d'un sol usuari (el compte actual, amb totes
  les seves dades), però entra sola a l'arrencada i amaga tota la UI de comptes.
- **Motiu:** risc mínim. No cal tocar l'esquema de Supabase, ni les RLS, ni les
  fotos, ni migrar cap dada. L'usuari continua sent el mateix, simplement no ho
  veu mai.

## Context actual (per referència)

- App .NET Blazor amb UI compartida (`AppCerveses.Shared`), dos hosts:
  **Web (Blazor Server, `InteractiveServer`)** i **MAUI (Windows)**.
- Backend Supabase: taula `beers` (amb `user_id` + RLS `auth.uid() = user_id`)
  i Storage `beer-photos` (`owner = auth.uid()`).
- Auth email+contrasenya via Supabase. La sessió es persisteix a `ILocalStore`
  amb la clau `ac-session` (`SupabaseAuthService`).
- La UI tanca la navegació darrere `Auth.IsSignedIn` (MainLayout, Home).
- `AppConfig.cs` (al `.gitignore`) ja conté `SupabaseUrl` i `SupabaseAnonKey`.

## Disseny

### 1. Credencials

Guardar **email + contrasenya** del compte a `AppConfig.cs`, al costat de les
credencials de Supabase que ja hi són. `AppConfig.cs` està al `.gitignore` i no
puja mai al repositori.

- Afegir dues constants noves: `AutoLoginEmail` i `AutoLoginPassword`.
- Actualitzar també `AppConfig.cs.example` amb els placeholders corresponents,
  documentant per a què serveixen.

**Consideracions de seguretat (assumides i acceptades):**

- Web (Blazor Server): les credencials viuen només al servidor; mai s'envien al
  navegador.
- MAUI (Windows de l'usuari): les credencials queden dins del binari, al propi
  ordinador de l'usuari — el mateix nivell d'exposició que l'anon key actual.
  Acceptable per a una app personal.

### 2. Auto-login a l'arrencada

A `SupabaseAuthService.InitializeAsync()`, després d'intentar restaurar la
sessió persistida (`ac-session`):

- Si després de la restauració **encara no hi ha sessió**, fer
  `SignIn(AutoLoginEmail, AutoLoginPassword)` en silenci i persistir-la (com fa
  ja `SignInAsync`).
- Tot embolcallat en try/catch: si no hi ha internet o falla el login, l'app
  arrenca igualment i les lectures cauen a `CollectionCache` (mecanisme que ja
  existeix).
- Reutilitzar el semàfor (`_gate`) que ja hi ha per evitar curses entre crides
  concurrents de pàgines diferents.

Ordre efectiu dins `InitializeAsync`:
1. Inicialitzar el client Supabase (com ara).
2. Si ja hi ha sessió viva → res a fer.
3. Restaurar la sessió persistida si n'hi ha.
4. **Nou:** si segueix sense sessió → auto-login amb les credencials d'`AppConfig`.

Efecte secundari desitjable: si l'usuari ja té una sessió guardada d'ara, es
restaura i l'auto-login ni s'activa. L'auto-login és la xarxa de seguretat per a
instal·lacions noves o tokens caducats.

### 3. Treure la UI de comptes

- **`MainLayout.razor`:** eliminar els `@if (Auth.IsSignedIn)`; la barra de
  navegació superior i la `tabbar` inferior es mostren **sempre**. Treure el
  botó "Entrar", l'email del menú i l'opció "Sortir". Conservar el selector de
  **Tema** (que ara viu dins del menú de compte) en un botó d'ajustos senzill,
  sense el concepte de compte.
- **`Home.razor`:** eliminar la branca de "no has entrat" (l'hero de màrqueting
  amb el botó "Comença — Entrar"); mostrar sempre la vista de col·lecció. Treure
  el guard `if (!Auth.IsSignedIn) { ... return; }` d'`OnInitializedAsync`.
- **`Login.razor`:** eliminar la pàgina.
- **`IAuthService` / `SupabaseAuthService`:** aprimar la interfície — treure els
  membres que ja no fa servir ningú (`SignUpAsync`, `SignOutAsync`, i
  `UserEmail`/`AuthStateChanged` si queden sense ús després dels canvis).
  `SignInAsync` es conserva com a crida interna d'`InitializeAsync`.

### 4. Comportament d'arrencada

Com que la navegació ja no depèn d'`IsSignedIn`, no hi ha parpelleig de "pàgina
de deslogat". Les pàgines que carreguen dades ja esperen `InitializeAsync()`,
de manera que el flux es manté: mentre l'auto-login s'executa es mostra l'estat
de càrrega habitual, i quan acaba es pinten les dades.

## Fora d'abast (no es toca)

- Esquema de Supabase (taula `beers`, columnes, `unique(user_id, barcode)`).
- Polítiques RLS.
- Storage de fotos (`beer-photos`) i les seves polítiques.
- Model `Beer`.
- `CollectionCache` i la lògica offline.

## Criteris d'èxit

1. En obrir l'app (Web o MAUI) amb `AppConfig.cs` ben configurat, l'usuari veu
   directament la seva col·lecció, sense passar per cap pantalla d'entrar.
2. Les dades existents del compte es mostren igual que abans.
3. No hi ha cap enllaç ni botó visible d'entrar, registrar-se o sortir.
4. Sense internet, l'app arrenca i mostra les dades en cau sense petar.
5. `AppConfig.cs` amb les credencials no es puja mai a git.
