# Base de coneixement (graphify + vault central) — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Convertir `Boveda/` en la casa central del coneixement del projecte: notes curades (glossari, ADRs, arquitectura) + graf de graphify, navegable des d'Obsidian i refrescat sense cost pel hook natiu de graphify.

**Architecture:** Es migren els docs curats del repo de codi al vault `Boveda/`, s'hi afegeixen un índex (`Home.md`) i una visió d'arquitectura nova, i graphify genera el graf a `graphify-out/` (màquina) + `Boveda/Graf/` (nodes per Obsidian). El graf i els artefactes de màquina són regenerables i no es versionen; les notes curades sí.

**Tech Stack:** Obsidian (vault de markdown), graphify (CLI Python), git.

## Refinaments respecte a l'spec (descoberts a les referències de graphify)

- **Hook:** s'usa el hook natiu `graphify hook install` (re-extracció AST només de codi canviat a cada commit, **cost zero en tokens**) en comptes de la "variant marcador". Mateix objectiu, millor resultat. Els canvis a notes curades no es refresquen sols → `/graphify --update` manual.
- **Ingesta:** primer build sobre l'arrel `.` executat **abans** de generar `Boveda/Graf/`, en comptes de la fusió multi-ruta. Mateixa cobertura (codi + notes curades), sense el risc d'auto-ingesta ni la fragilitat de la fusió.

## Global Constraints

- Tota la documentació nova es redacta **en català**, seguint l'estil dels docs existents.
- Els moviments de fitxers usen `git mv` per **preservar l'historial**.
- `Boveda/Graf/` i `graphify-out/` **mai** es versionen (regenerables).
- El hook post-commit **no ha de gastar tokens** (hook natiu AST-only).
- **No** es toca codi ni features de l'app (fora d'abast).
- Les rutes contenen espais (`Projectes Personals`): sempre entre cometes.

---

### Task 1: Neteja i `.gitignore`

**Files:**
- Modify: `.gitignore`
- Delete: `bash.exe.stackdump`

- [ ] **Step 1: Eliminar la brossa untracked**

Run:
```bash
rm -f "bash.exe.stackdump"
```

- [ ] **Step 2: Afegir les entrades al `.gitignore`**

Afegeix aquest bloc al final de `.gitignore`:

```gitignore
# Base de coneixement — sortida regenerable de graphify (no versionar)
graphify-out/
Boveda/Graf/

# Dumps de crash de Git Bash
*.stackdump
```

- [ ] **Step 3: Verificar**

Run: `git status --short`
Expected: no apareix `bash.exe.stackdump`; apareix només `.gitignore` modificat (`M .gitignore`).

- [ ] **Step 4: Commit**

```bash
git add .gitignore
git commit -m "chore: ignorar sortida de graphify i netejar brossa"
```

---

### Task 2: Migrar el coneixement i crear l'estructura del vault

**Files:**
- Move: `AppCerveses/docs/adr/` → `Boveda/Decisions/`
- Move: `AppCerveses/AppCerveses.Shared/CONTEXT.md` → `Boveda/Domini/Glossari.md`
- Create: `Boveda/Home.md`
- Create: `Boveda/Arquitectura/Visio-general.md`
- Create: `AppCerveses/docs/README.md` (stub apuntador)

- [ ] **Step 1: Migrar els ADRs (preservant historial)**

Run:
```bash
git mv "AppCerveses/docs/adr" "Boveda/Decisions"
```
Això renombra la carpeta; queden `Boveda/Decisions/0001-maui-blazor-hybrid-mes-web-amb-rcl.md`, `0002-supabase-backend.md`, `0003-codi-de-barres-opcional.md`.

- [ ] **Step 2: Migrar el glossari (preservant historial)**

Run:
```bash
mkdir -p "Boveda/Domini"
git mv "AppCerveses/AppCerveses.Shared/CONTEXT.md" "Boveda/Domini/Glossari.md"
```

- [ ] **Step 3: Crear `Boveda/Home.md` (índex / MOC)**

Crea `Boveda/Home.md` amb aquest contingut exacte:

```markdown
# App Cerveses — Base de coneixement

Vault central del projecte **App Cerveses**: catàleg personal de cerveses
(.NET MAUI Blazor Hybrid + Web, backend Supabase).

## Mapa

- [[Glossari]] — llenguatge del domini (Cervesa, Col·lecció, Escaneig…)
- [[Visio-general]] — arquitectura: hosts, serveis i flux de dades
- Decisions (ADRs):
  - [[0001-maui-blazor-hybrid-mes-web-amb-rcl]]
  - [[0002-supabase-backend]]
  - [[0003-codi-de-barres-opcional]]

## El graf (`Graf/`)

La carpeta `Graf/` conté el graf de coneixement generat automàticament per **graphify**
a partir del codi i d'aquestes notes. No es versiona a git (és regenerable) ni s'edita a mà.

- El **codi** es refresca sol a cada commit (hook post-commit, només estructura, sense cost).
- Els canvis a **aquestes notes curades** no es refresquen automàticament: executa
  `/graphify --update` quan vulguis reflectir-los al graf.
```

- [ ] **Step 4: Crear `Boveda/Arquitectura/Visio-general.md`**

Run: `mkdir -p "Boveda/Arquitectura"`

Crea `Boveda/Arquitectura/Visio-general.md` amb aquest contingut exacte:

```markdown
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
```

- [ ] **Step 5: Crear el stub apuntador al repo de codi**

Crea `AppCerveses/docs/README.md` amb aquest contingut exacte:

```markdown
# Documentació

El coneixement curat del projecte s'ha mogut al vault d'Obsidian a `Boveda/`:

- Glossari del domini → `Boveda/Domini/Glossari.md`
- Decisions (ADRs) → `Boveda/Decisions/`
- Arquitectura → `Boveda/Arquitectura/Visio-general.md`

Obre la carpeta `Boveda/` com a vault a Obsidian per navegar-ho amb el graf de coneixement.

(Aquesta carpeta conserva els plans i specs de treball a `superpowers/`.)
```

- [ ] **Step 6: Verificar l'estructura**

Run: `find Boveda -name "*.md" | sort`
Expected: llista amb `Boveda/Arquitectura/Visio-general.md`, `Boveda/Decisions/0001-…`, `0002-…`, `0003-…`, `Boveda/Domini/Glossari.md`, `Boveda/Home.md`.

Run: `test ! -e "AppCerveses/docs/adr" && test ! -e "AppCerveses/AppCerveses.Shared/CONTEXT.md" && echo OK`
Expected: `OK` (els originals ja no hi són).

- [ ] **Step 7: Commit**

```bash
git add -A
git commit -m "docs: migrar coneixement curat al vault Boveda (casa central)"
```

---

### Task 3: Generar el graf amb graphify

**Files:**
- Create (gitignorat): `graphify-out/` (graph.json, graph.html, GRAPH_REPORT.md, cost.json)
- Create (gitignorat): `Boveda/Graf/` (export Obsidian, un `.md` per node)

> **Nota d'ordre:** aquesta tasca s'executa **després** de la Task 2 i abans no existeix cap `Boveda/Graf/`, de manera que la ingesta sobre `.` capta codi + notes curades sense auto-ingerir-se.

- [ ] **Step 1: Executar el build complet de graphify amb export a Obsidian**

Invoca la skill graphify sobre l'arrel del projecte generant també el vault d'Obsidian dins `Boveda/Graf/`:

Comanda (Skill graphify, arguments):
```
. --obsidian --obsidian-dir Boveda/Graf
```

Això corre el pipeline sencer de graphify (detecció, extracció AST + semàntica, clustering, informe) i n'exporta els nodes com a notes d'Obsidian a `Boveda/Graf/`. És l'únic pas amb cost de tokens (una sola vegada).

- [ ] **Step 2: Verificar les sortides**

Run: `test -f graphify-out/graph.json && echo "graph.json OK"`
Expected: `graph.json OK`.

Run: `ls Boveda/Graf/*.md | head`
Expected: apareixen fitxers `.md` (un per node del graf).

- [ ] **Step 3: Confirmar que no s'ha versionat res regenerable**

Run: `git status --short`
Expected: **cap** entrada sota `graphify-out/` ni `Boveda/Graf/` (estan gitignorats). Si n'apareix alguna, revisa el `.gitignore` de la Task 1.

(Aquesta tasca no fa commit: només produeix artefactes locals regenerables.)

---

### Task 4: Instal·lar el hook post-commit natiu

**Files:**
- Create: `.git/hooks/post-commit` (via `graphify hook install`; no versionat)

- [ ] **Step 1: Instal·lar el hook**

Run: `graphify hook install`
Expected: missatge de confirmació que el hook post-commit s'ha instal·lat.

- [ ] **Step 2: Verificar l'estat**

Run: `graphify hook status`
Expected: indica que el hook està instal·lat/actiu.

- [ ] **Step 3: Provar que dispara sense error ni cost**

Fes un canvi de codi trivial i commiteja per veure el hook en acció:
```bash
git commit --allow-empty -m "test: disparar hook de graphify"
```
Expected: el hook s'executa; si hi ha codi canviat, re-extreu només AST (sense subagents ni tokens); no dóna error. (En un commit buit, simplement no hi ha res a re-extreure.)

**Recordatori:** el hook només refresca **codi**. Després d'editar notes curades del vault, executa `/graphify --update` manualment perquè el graf ho reflecteixi.

(El hook viu a `.git/hooks/` i no es versiona: no hi ha commit en aquesta tasca.)

---

### Task 5: Verificació final a Obsidian

**Files:** cap (només comprovació manual).

- [ ] **Step 1: Obrir el vault**

Obre la carpeta `Boveda/` com a vault a Obsidian.

- [ ] **Step 2: Comprovar els criteris d'èxit**

1. `Home.md` obre com a índex i els seus `[[enllaços]]` a Glossari, Visió-general i els 3 ADRs resolen (no queden en vermell).
2. `Arquitectura/Visio-general.md` mostra la visió i enllaça als ADRs i al glossari.
3. La **vista de graf** d'Obsidian mostra les notes curades **i** els nodes de `Graf/` connectats.
4. `git status` net: notes curades versionades; `Graf/` i `graphify-out/` absents del control de versions; sense `bash.exe.stackdump`.

- [ ] **Step 3: Tancar**

Si tots els criteris passen, la base de coneixement està muntada. (Opcional: marcar l'spec com a "Implementat".)

---

## Self-review (cobertura de l'spec)

- Estructura del vault (Home, Domini, Decisions, Arquitectura, Graf) → Tasks 2 i 3. ✓
- Migració ADRs + glossari amb stub → Task 2. ✓
- Glossari únic → Task 2 (Step 2, un sol `Glossari.md`). ✓
- Ingesta que no s'auto-ingesta → Task 3 (ordre: abans de crear `Graf/`). ✓
- Sortides `graphify-out/` + `Boveda/Graf/` → Task 3. ✓
- Refresc sense cost (hook) → Task 4 (hook natiu AST-only). ✓
- Git: versionar curat, ignorar regenerable, netejar brossa → Tasks 1 i 2. ✓
- Verificació a Obsidian → Task 5. ✓
- Fora d'abast (features app, tests) → no hi ha tasques que ho toquin. ✓
