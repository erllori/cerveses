-- ============================================================
-- App Cerveses — esquema de Supabase
-- Executa'l a Supabase → SQL Editor (un sol cop).
-- ============================================================

-- Taula de cerveses (catàleg de cerveses úniques per usuari)
create table if not exists public.beers (
    id          bigint generated always as identity primary key,
    user_id     uuid not null default auth.uid() references auth.users(id) on delete cascade,
    -- El codi de barres EAN és OPCIONAL: el catàleg històric (importat de l'Excel)
    -- no en té. Quan hi és, identifica la cervesa per a l'escaneig.
    barcode     text,
    -- Núm. de catàleg de l'Excel original. Identifica la fila a l'import (idempotència).
    seq_num     integer,
    name        text not null default '',
    brand       text,
    style       text,
    abv         double precision,
    country     text,            -- ORIGEN
    container   text,            -- TIPUS normalitzat: 'llauna' | 'botella'
    capacity    text,            -- CAPACITAT (cru, p.ex. "330 ML")
    color       text,            -- COLOR
    purchase_place    text,      -- LLOC COMPRA
    storage_location  text,      -- LLOC físic dins la col·lecció
    description text,            -- CARACTERÍSTIQUES (text imprès a l'ampolla)
    expiry_date text,            -- DATA CADUCITAT (cru/llegible)
    purchase_date text,          -- DATA COMPRA (cru/llegible)
    image_url   text,            -- imatge d'Open Food Facts
    photo_url   text,            -- foto pròpia feta des de l'app
    front_photo_url text,        -- FOTO DAVANT (catàleg)
    back_photo_url  text,        -- FOTO DARRERE O XAPA (catàleg)
    notes       text,            -- OBSERVACIONS
    created_at  timestamptz not null default now(),
    unique (user_id, barcode)
    -- NOTA: seq_num NO és únic: el catàleg històric reutilitza algun número per a
    -- dues cerveses diferents. És només una referència humana.
);

-- ------------------------------------------------------------
-- Migració per a bases de dades ja existents (idempotent).
-- ------------------------------------------------------------
alter table public.beers alter column barcode drop not null;
alter table public.beers add column if not exists seq_num          integer;
alter table public.beers add column if not exists container        text;
alter table public.beers add column if not exists capacity         text;
alter table public.beers add column if not exists color            text;
alter table public.beers add column if not exists purchase_place   text;
alter table public.beers add column if not exists storage_location text;
alter table public.beers add column if not exists description      text;
alter table public.beers add column if not exists expiry_date      text;
alter table public.beers add column if not exists purchase_date    text;
alter table public.beers add column if not exists front_photo_url  text;
alter table public.beers add column if not exists back_photo_url   text;

-- seq_num NO ha de ser únic (el catàleg reutilitza algun número). Treu la
-- restricció si existia d'una versió anterior d'aquest esquema.
alter table public.beers drop constraint if exists beers_user_seq_unique;
alter table public.beers drop constraint if exists beers_user_id_seq_num_key;
create index if not exists beers_user_seq_idx on public.beers (user_id, seq_num);

-- Row Level Security: cada usuari només veu/edita les seves cerveses
alter table public.beers enable row level security;

drop policy if exists "beers_select_own" on public.beers;
create policy "beers_select_own" on public.beers
    for select using (auth.uid() = user_id);

drop policy if exists "beers_insert_own" on public.beers;
create policy "beers_insert_own" on public.beers
    for insert with check (auth.uid() = user_id);

drop policy if exists "beers_update_own" on public.beers;
create policy "beers_update_own" on public.beers
    for update using (auth.uid() = user_id) with check (auth.uid() = user_id);

drop policy if exists "beers_delete_own" on public.beers;
create policy "beers_delete_own" on public.beers
    for delete using (auth.uid() = user_id);

-- ============================================================
-- Storage: bucket de fotos pròpies de cerveses.
-- Públic per lectura (URL permanent per mostrar la imatge); l'escriptura
-- queda restringida al propietari amb les polítiques de sota.
-- ============================================================
insert into storage.buckets (id, name, public)
values ('beer-photos', 'beer-photos', true)
on conflict (id) do update set public = true;

drop policy if exists "beer_photos_insert_own" on storage.objects;
create policy "beer_photos_insert_own" on storage.objects
    for insert with check (bucket_id = 'beer-photos' and owner = auth.uid());

drop policy if exists "beer_photos_update_own" on storage.objects;
create policy "beer_photos_update_own" on storage.objects
    for update using (bucket_id = 'beer-photos' and owner = auth.uid());

drop policy if exists "beer_photos_delete_own" on storage.objects;
create policy "beer_photos_delete_own" on storage.objects
    for delete using (bucket_id = 'beer-photos' and owner = auth.uid());
