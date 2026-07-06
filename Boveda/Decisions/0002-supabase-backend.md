# ADR 0002 — Supabase com a backend (un sol usuari, amb RLS)

## Estat
Acceptada (2026-06-02)

## Context
La col·lecció s'ha de **sincronitzar entre els dispositius** de l'usuari (escanejar
al mòbil → veure-ho a web i Windows). De moment hi ha **un sol usuari** (el
propietari). Es prioritzen serveis **gratuïts**.

## Decisió
Fem servir **Supabase** (pla gratuït) per a Postgres + Auth + Storage:
- Taula `beers` amb `user_id` i **Row Level Security** (`auth.uid() = user_id`),
  encara que de moment només hi hagi un usuari — deixa la base segura i preparada.
- **Auth** per email + contrasenya.
- **Storage** (bucket `beer-photos`, públic per lectura) per a les fotos pròpies.

## Alternatives considerades
- **Local sense sync** — no compleix el requisit de sincronitzar dispositius.
- **APIs de cervesa de pagament (p.ex. Untappd)** — no encaixen amb el requisit
  de gratuïtat per a les dades de la col·lecció.

## Conseqüències
- Sincronització entre dispositius amb poca feina.
- Cal configurar el projecte Supabase i posar les credencials a `AppConfig.cs`
  (veure `SETUP.md`). El client Supabase es registra com a servei a la RCL.
- L'app és **online-first** amb un cau é local per respondre "tinc-la?" sense
  connexió.
