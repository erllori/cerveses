# Base de coneixement del projecte: graphify + vault central — Design

**Data:** 2026-07-06
**Estat:** Aprovat (pendent de revisió de l'spec per l'usuari)

## Objectiu

Convertir `Boveda/` (el vault d'Obsidian del repo, ara buit) en la **casa central del
coneixement** del projecte: coneixement curat a mà **i** el graf de coneixement generat
per graphify convivint al mateix vault, navegable des d'Obsidian, i mantingut al dia amb
un hook post-commit de cost zero.

## Context i motivació

L'app (`AppCerveses`) està madura i completa (CRUD, escaneig, offline, fotos). El que
està a mig fer és tot el que envolta el projecte com a *base de coneixement*:

- **graphify no s'ha executat mai** — no existeix cap `graphify-out/`.
- **El vault `Boveda/` és una closca buida** — només conté `.obsidian/` (config), cap nota.
- El coneixement curat que **sí** existeix viu dins el repo de codi:
  - `AppCerveses/docs/adr/` → 3 ADRs (MAUI Blazor Hybrid, Supabase, codi de barres opcional).
  - `AppCerveses/AppCerveses.Shared/CONTEXT.md` → glossari del domini.

Decisió de l'usuari: **Boveda = casa central**. El coneixement curat es migra al vault i
graphify hi escriu el graf al costat.

## Decisions de disseny

1. **Opció C:** graphify genera el graf **i** curem notes a mà al vault.
2. **Boveda com a home central:** els ADRs i el glossari es **mouen** del repo de codi al vault.
3. **Refresc:** hook post-commit en **variant marcador** (cost zero en tokens al commit).
4. **Glossari:** una sola nota curada (`Domini/Glossari.md`), no una nota per concepte —
   graphify ja genera un node per concepte a `Graf/`; duplicar-ho seria soroll.
5. **Ingesta per rutes explícites**, no per filtres d'exclusió (més fiable).
6. **`Graf/` i `graphify-out/` gitignorats:** sortida regenerable; evita soroll a l'historial.

## Arquitectura

### Estructura del vault

```
Boveda/
├── .obsidian/                        (ja existeix — config d'Obsidian)
├── Home.md                           ← índex / MOC: punt d'entrada, enllaça a tot
├── Domini/
│   └── Glossari.md                   ← migració de CONTEXT.md
├── Decisions/
│   ├── 0001-maui-blazor-hybrid-mes-web-amb-rcl.md   ← ADRs migrats (noms originals)
│   ├── 0002-supabase-backend.md
│   └── 0003-codi-de-barres-opcional.md
├── Arquitectura/
│   └── Visio-general.md              ← NOTA NOVA curada (no existeix avui)
└── Graf/                             ← export Obsidian de graphify (auto, gitignorat)
```

- **Capa curada** (`Home`, `Domini`, `Decisions`, `Arquitectura`): text humà, autoritzat,
  versionat a git. S'enllacen entre si amb `[[wikilinks]]`.
- **Capa graf** (`Graf/`): un `.md` per node que genera graphify. La vista de graf
  d'Obsidian mostra les dues capes connectades. No es versiona (regenerable).

### `Home.md` (MOC)

Punt d'entrada del vault: descripció d'una línia del projecte i enllaços a `Domini/Glossari`,
`Arquitectura/Visio-general`, l'índex de `Decisions/`, i una nota sobre com està organitzat
el `Graf/` (què és, que és auto-generat, com refrescar-lo).

### `Arquitectura/Visio-general.md` (nova, la peça de més valor)

Visió d'arquitectura que ara no existeix enlloc: els tres hosts (MAUI, Web, RCL compartida
`AppCerveses.Shared`), backend Supabase (auth + Postgres + Storage), serveis clau
(repositori, auth, fotos, lookup Open Food Facts, cau offline), i el flux de dades
principal (escaneig → "tinc-la?" → detall/alta). Enllaça als ADRs pertinents.

### Migració des del repo de codi

- Moure `AppCerveses/docs/adr/000{1,2,3}-*.md` → `Boveda/Decisions/` (noms originals).
- Moure `AppCerveses/AppCerveses.Shared/CONTEXT.md` → `Boveda/Domini/Glossari.md`.
- Deixar un stub `AppCerveses/docs/README.md` que apunti al vault, perquè qui treballi al
  codi sàpiga on ha anat el coneixement.

## graphify — ingesta, sortida, refresc

### Ingesta (rutes explícites)

Executar graphify sobre múltiples rutes concretes, que fusiona en un sol graf:

- `AppCerveses/` (codi font C#/Razor)
- `Boveda/Domini`
- `Boveda/Decisions`
- `Boveda/Arquitectura`

**Mai** `Boveda/Graf/` (evita que el graf s'auto-ingereixi en cada refresc, sense dependre
de cap filtre d'exclusió). El corpus és petit (molt per sota dels llindars de graphify),
no cal segmentar.

### Sortida

- `graphify-out/` (arrel) → artefactes de màquina: `graph.json`, `graph.html`,
  `GRAPH_REPORT.md`, `cost.json`.
- `Boveda/Graf/` → export Obsidian: `graphify export obsidian --dir Boveda/Graf`.

### Refresc — hook post-commit (variant marcador)

- Hook `post-commit` que **no** regenera el graf al moment (no gasta tokens, no alenteix el
  commit). Marca un fitxer indicador (p.ex. `graphify-out/.needs_update`).
- El refresc real (`graphify --update`, incremental sobre fitxers canviats) es fa en una
  sessió interactiva, quan es detecti el marcador.
- **A resoldre al pla:** el mecanisme exacte del hook surt de la guia oficial de graphify
  (`~/.claude/skills/graphify/references/hooks.md`). El pla ha de confirmar la variant
  marcador i com es re-ingesta amb les mateixes rutes explícites de dalt.

## Git

- **Es versiona:** notes curades del vault (`Home.md`, `Domini/`, `Decisions/`,
  `Arquitectura/`) i el pointer stub `AppCerveses/docs/README.md`.
- **Al `.gitignore`:** `Boveda/Graf/` i `graphify-out/` (sortida regenerable i pesada).
- **Neteja:** eliminar `bash.exe.stackdump` de l'arrel (brossa untracked).

## Enllaços interns (wikilinks)

- Les notes curades s'enllacen entre si de forma fiable (noms coneguts).
- Els enllaços *cap a* `Graf/` són best-effort: els noms de fitxer dels nodes els genera
  graphify, així que s'afegeixen després de la primera generació del graf o es deixen a la
  vista de graf d'Obsidian (co-citació), no es pre-cablegen.

## Fora d'abast (YAGNI)

- Retocs de l'app (esborrat sense confirmació, camp "URL de la imatge" redundant) — feina
  separada de l'app.
- Projecte de tests / bUnit.
- Rebuild automàtic immediat del graf a cada commit (requeriria `GEMINI_API_KEY`); es
  descarta a favor de la variant marcador.

## Ordre d'implementació (esbós, es detalla a writing-plans)

1. Neteja: eliminar `bash.exe.stackdump`; afegir `Boveda/Graf/` i `graphify-out/` al `.gitignore`.
2. Crear l'estructura del vault i migrar ADRs + glossari; escriure `Home.md` i
   `Arquitectura/Visio-general.md`; deixar el stub al repo.
3. Primera generació del graf amb graphify (rutes explícites) → `graphify-out/` + `Boveda/Graf/`.
4. Instal·lar el hook post-commit (variant marcador).
5. Verificació manual: obrir el vault a Obsidian i comprovar que la vista de graf mostra
   notes curades + nodes del graf connectats.

## Criteris d'èxit

- El vault `Boveda/` conté `Home`, `Glossari`, els 3 ADRs i `Visio-general`, tot enllaçat.
- `graphify-out/graph.json` existeix i `Boveda/Graf/` té els nodes exportats.
- La vista de graf d'Obsidian mostra la base de coneixement navegable.
- git net: notes curades versionades, `Graf/`/`graphify-out/` ignorats, sense brossa.
- El hook post-commit marca el refresc sense gastar tokens ni alentir els commits.
