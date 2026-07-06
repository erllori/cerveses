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
