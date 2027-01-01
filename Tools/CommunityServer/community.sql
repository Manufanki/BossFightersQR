-- The bosses of the players. Run once in the SQL editor of Supabase; running it again changes no
-- bosses, only the functions, rules and limits.
--
-- Everybody may look at the bosses and play them. Only people who are signed in may upload, and only
-- within the limits below, so the project stays within the free plan of Supabase (500 MB database,
-- 1 GB files). Browsers cannot touch the tables, they may only call the functions at the end.

create schema if not exists community;
revoke all on schema community from public;

-- The limits. The size and kind of a single picture are checked by the bucket at the end of the file.
create or replace function community.limits() returns table (
    bosses_per_person integer, boss_bytes integer, pictures_per_boss integer, picture_bytes_per_person bigint,
    all_picture_bytes bigint, all_boss_bytes bigint)
language sql immutable set search_path = '' as $$
    select 20, 100 * 1024, 12, 30 * 1024 * 1024::bigint, 800 * 1024 * 1024::bigint, 300 * 1024 * 1024::bigint;
$$;

-- The name a person wants to be known by. Their name and address at Google are never shown.
create table if not exists community.authors (
    id uuid primary key references auth.users on delete cascade,
    name text not null,
    created_at timestamptz not null default now()
);
create unique index if not exists authors_name on community.authors (lower(name));

create table if not exists community.bosses (
    id uuid primary key,
    author uuid not null references community.authors on delete cascade,
    name text not null,
    rank integer not null,
    health integer not null,
    -- A small wide picture for the list: a file in the bucket, or the name of a boss of the game.
    banner text not null,
    template text not null,
    pictures text[] not null,
    data text not null,
    created_at timestamptz not null default now(),
    changed_at timestamptz not null default now(),
    -- Set by hand in the dashboard to take a boss out of the game.
    is_hidden boolean not null default false
);
create index if not exists bosses_created on community.bosses (created_at desc);
create index if not exists bosses_author on community.bosses (author);

-- Nobody gets in directly, even if the schema is opened by mistake one day.
alter table community.authors enable row level security;
alter table community.bosses enable row level security;

-- Files of a person that no boss of theirs shows. An hour of patience, because the pictures are
-- uploaded before the boss.
create or replace function community.unused_pictures(p_person uuid, p_age interval) returns jsonb
language sql stable set search_path = '' as $$
    select coalesce(jsonb_agg(o.name), '[]'::jsonb) from storage.objects o
    where o.bucket_id = 'bosses' and o.name like p_person::text || '/%' and o.created_at < now() - p_age
        and not exists (select 1 from community.bosses b where b.author = p_person and (b.banner = o.name or o.name = any (b.pictures)));
$$;

-- Asked before every upload.
create or replace function community.may_upload() returns boolean
language sql stable security definer set search_path = '' as $$
    select coalesce(sum((o.metadata ->> 'size')::bigint), 0) < max(l.all_picture_bytes)
        and coalesce(sum((o.metadata ->> 'size')::bigint) filter (where o.name like (select auth.uid())::text || '/%'), 0) < max(l.picture_bytes_per_person)
    from community.limits() l left join storage.objects o on o.bucket_id = 'bosses';
$$;

-- The newest bosses first. Asks for one more than it shows to know whether there are others.
create or replace function public.boss_list(p_search text, p_only_mine boolean, p_offset integer, p_count integer) returns jsonb
language sql stable security definer set search_path = '' as $$
    with found as (
        select b.id, b.name, b.rank, b.health, a.name as author, b.banner, b.template, b.changed_at, b.author = (select auth.uid()) as is_mine,
            row_number() over (order by b.created_at desc, b.id) as place
        from community.bosses b join community.authors a on a.id = b.author
        where (not b.is_hidden or b.author = (select auth.uid()))
            and (not coalesce(p_only_mine, false) or b.author = (select auth.uid()))
            and (coalesce(p_search, '') = '' or strpos(lower(b.name || ' ' || a.name), lower(left(p_search, 60))) > 0)
        order by b.created_at desc, b.id
        offset greatest(coalesce(p_offset, 0), 0) limit least(greatest(coalesce(p_count, 20), 1), 40) + 1)
    select jsonb_build_object('error', '',
        'author', coalesce((select name from community.authors where id = (select auth.uid())), ''),
        'hasMore', (select count(*) from found) > least(greatest(coalesce(p_count, 20), 1), 40),
        'bosses', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'name', name, 'rank', rank, 'health', health, 'author', author,
            'banner', banner, 'template', template, 'changed', changed_at, 'isMine', coalesce(is_mine, false)) order by place)
            from found where place <= greatest(coalesce(p_offset, 0), 0) + least(greatest(coalesce(p_count, 20), 1), 40)), '[]'::jsonb));
$$;

create or replace function public.boss_read(p_id uuid) returns jsonb
language sql stable security definer set search_path = '' as $$
    select coalesce((select jsonb_build_object('error', '', 'data', b.data) from community.bosses b
        where b.id = p_id and (not b.is_hidden or b.author = (select auth.uid()))), jsonb_build_object('error', 'unknown'));
$$;

-- Adds a boss or replaces the earlier version. Answers with the files that are no longer needed.
create or replace function public.boss_publish(p_id uuid, p_author text, p_name text, p_rank integer, p_health integer,
    p_banner text, p_template text, p_pictures text[], p_data text) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    l record;
    files text[] := coalesce(p_pictures, '{}');
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    select * into l from community.limits();
    if coalesce(length(trim(p_name)) not between 1 and 60 or p_rank not between 0 and 10 or p_health not between 1 and 9999
        or length(trim(p_author)) not between 2 and 24 or p_name || p_author ~ '[<>[:cntrl:]]' or length(p_template) > 60
        or p_data is null or p_id is null or p_banner is null, true) then
        return jsonb_build_object('error', 'refused');
    end if;
    if octet_length(p_data) > l.boss_bytes or cardinality(files) > l.pictures_per_boss then
        return jsonb_build_object('error', 'toolarge');
    end if;
    if p_banner <> '' then
        files := files || p_banner;
    end if;
    -- Only own pictures that really arrived.
    if exists (select 1 from unnest(files) f where f is null or f not like person::text || '/%'
        or not exists (select 1 from storage.objects o where o.bucket_id = 'bosses' and o.name = f)) then
        return jsonb_build_object('error', 'refused');
    end if;
    if exists (select 1 from community.authors where lower(name) = lower(trim(p_author)) and id <> person) then
        return jsonb_build_object('error', 'nametaken');
    end if;
    if exists (select 1 from community.bosses where id = p_id and author <> person) then
        return jsonb_build_object('error', 'refused');
    end if;

    insert into community.authors (id, name) values (person, trim(p_author)) on conflict (id) do update set name = excluded.name;
    -- One after the other, so nobody gets past the limit with two uploads at once.
    perform 1 from community.authors where id = person for update;
    if (select count(*) from community.bosses where author = person and id <> p_id) >= l.bosses_per_person then
        return jsonb_build_object('error', 'toomany');
    end if;
    if (select coalesce(sum(octet_length(data)::bigint), 0) from community.bosses where id <> p_id) + octet_length(p_data) > l.all_boss_bytes then
        return jsonb_build_object('error', 'full');
    end if;

    insert into community.bosses (id, author, name, rank, health, banner, template, pictures, data)
    values (p_id, person, trim(p_name), p_rank, p_health, p_banner, coalesce(p_template, ''), coalesce(p_pictures, '{}'), p_data)
    on conflict (id) do update set name = excluded.name, rank = excluded.rank, health = excluded.health, banner = excluded.banner,
        template = excluded.template, pictures = excluded.pictures, data = excluded.data, changed_at = now();
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour'));
end $$;

create or replace function public.boss_remove(p_id uuid) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    gone community.bosses;
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    delete from community.bosses where id = p_id and author = person returning * into gone;
    if not found then
        return jsonb_build_object('error', 'unknown');
    end if;
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour')
        || to_jsonb(array_remove(gone.pictures || gone.banner, '')));
end $$;

-- Not even the help functions may be called from outside, except the question before an upload.
revoke all on all functions in schema community from public;
grant usage on schema community to authenticated;
grant execute on function community.may_upload to authenticated;
revoke all on function public.boss_list, public.boss_read, public.boss_publish, public.boss_remove from public, anon, authenticated;
grant execute on function public.boss_list, public.boss_read to anon, authenticated;
grant execute on function public.boss_publish, public.boss_remove to authenticated;

-- The pictures. Everybody can open them by their address, which cannot be guessed.
insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('bosses', 'bosses', true, 300 * 1024, array['image/jpeg'])
on conflict (id) do update set public = excluded.public, file_size_limit = excluded.file_size_limit, allowed_mime_types = excluded.allowed_mime_types;

-- Everybody has a folder of their own. Files never change, so browsers can keep them for good.
drop policy if exists "bosses: upload own pictures" on storage.objects;
create policy "bosses: upload own pictures" on storage.objects for insert to authenticated
    with check (bucket_id = 'bosses' and (storage.foldername(name))[1] = (select auth.uid())::text and (select community.may_upload()));
drop policy if exists "bosses: see own pictures" on storage.objects;
create policy "bosses: see own pictures" on storage.objects for select to authenticated
    using (bucket_id = 'bosses' and (storage.foldername(name))[1] = (select auth.uid())::text);
drop policy if exists "bosses: delete own pictures" on storage.objects;
create policy "bosses: delete own pictures" on storage.objects for delete to authenticated
    using (bucket_id = 'bosses' and (storage.foldername(name))[1] = (select auth.uid())::text);
