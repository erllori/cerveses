-- ============================================================
-- App Cerveses — esquema de Supabase
-- Executa'l a Supabase → SQL Editor (un sol cop).
-- ============================================================

-- Taula de cerveses (catàleg de cerveses úniques per usuari)
create table if not exists public.beers (
    id          bigint generated always as identity primary key,
    user_id     uuid not null default auth.uid() references auth.users(id) on delete cascade,
    barcode     text not null,
    name        text not null default '',
    brand       text,
    style       text,
    abv         double precision,
    country     text,
    image_url   text,
    notes       text,
    photo_url   text,
    created_at  timestamptz not null default now(),
    unique (user_id, barcode)
);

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
-- Storage: bucket privat per a les fotos pròpies de cerveses
-- ============================================================
insert into storage.buckets (id, name, public)
values ('beer-photos', 'beer-photos', false)
on conflict (id) do nothing;

drop policy if exists "beer_photos_select_own" on storage.objects;
create policy "beer_photos_select_own" on storage.objects
    for select using (bucket_id = 'beer-photos' and owner = auth.uid());

drop policy if exists "beer_photos_insert_own" on storage.objects;
create policy "beer_photos_insert_own" on storage.objects
    for insert with check (bucket_id = 'beer-photos' and owner = auth.uid());

drop policy if exists "beer_photos_update_own" on storage.objects;
create policy "beer_photos_update_own" on storage.objects
    for update using (bucket_id = 'beer-photos' and owner = auth.uid());

drop policy if exists "beer_photos_delete_own" on storage.objects;
create policy "beer_photos_delete_own" on storage.objects
    for delete using (bucket_id = 'beer-photos' and owner = auth.uid());
