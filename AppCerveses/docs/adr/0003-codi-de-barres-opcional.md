# ADR 0003 — El codi de barres EAN deixa de ser la identitat de la Cervesa

## Estat
Acceptada (2026-06-07)

## Context
El disseny inicial (vegeu `CONTEXT.md` i `0002`) identificava cada **Cervesa** pel
seu **codi de barres EAN**, i tota la UX girava a l'entorn d'*escanejar per
identificar* (`unique(user_id, barcode)`, `barcode not null`).

El catàleg real del propietari, però, és un **Excel històric de ~1.130 cerveses
sense codis de barres**: estan numerades seqüencialment i documentades amb fotos
pròpies (davant + darrere/xapa) i molts camps manuals (origen, tipus, capacitat,
color, lloc de compra, dates, ubicació física, característiques, observacions).
Forçar un EAN a cada fila implicaria **inventar codis falsos**, embrutant el concepte.

## Decisió
El **codi de barres passa a ser opcional**:
- `beers.barcode` és **nullable**. La `unique(user_id, barcode)` es manté (Postgres
  permet múltiples NULL); s'afegeix `unique(user_id, seq_num)` per a la idempotència
  de l'import.
- La **identitat** d'una Cervesa és l'`id` intern + el **Núm. de catàleg** (`seq_num`).
- L'**escaneig EAN** queda com a **enriquiment opcional** (afegir/buscar dades d'Open
  Food Facts), no com a requisit per existir al catàleg.

## Alternatives considerades
- **Mantenir el barcode obligatori amb codis placeholder** — embruta el concepte de
  "codi de barres real" i no aporta res.
- **Dues entitats separades** (catàleg importat vs cerveses escanejades) — més net
  conceptualment però duplica taules, serveis i UI per a un sol usuari; sobredimensionat.

## Conseqüències
- Es pot importar tot el catàleg històric sense inventar dades.
- L'app deixa de ser purament *scan-first*: el catàleg és sobretot **manual/fotogràfic**,
  amb l'escaneig com a afegit.
- Codi afectat: `Beer` (camps nous + `Barcode` nullable), `schema.sql`, `BeerForm`
  (barcode ja no obligatori), `BeerDetail`/`Collection` (camps i fotos noves).
