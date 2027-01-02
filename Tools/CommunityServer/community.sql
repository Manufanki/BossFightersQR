-- The bosses, cards and campaigns of the players. Run once in the SQL editor of Supabase; running it again
-- changes no bosses, cards or campaigns, only the functions, rules and limits.
--
-- Everybody may look at them and play them. Only people who are signed in may upload, and only
-- within the limits below, so the project stays within the free plan of Supabase (500 MB database,
-- 1 GB files). Browsers cannot touch the tables, they may only call the functions at the end.

create schema if not exists community;
revoke all on schema community from public;

-- The limits of the bosses. The size and kind of a single picture are checked by the bucket at the end of the file.
create or replace function community.limits() returns table (
    bosses_per_person integer, boss_bytes integer, pictures_per_boss integer, picture_bytes_per_person bigint,
    all_picture_bytes bigint, all_boss_bytes bigint)
language sql immutable set search_path = '' as $$
    select 20, 100 * 1024, 12, 30 * 1024 * 1024::bigint, 800 * 1024 * 1024::bigint, 300 * 1024 * 1024::bigint;
$$;

-- The limits of the campaigns. Their pictures count towards the same limits as those of the bosses.
create or replace function community.campaign_limits() returns table (
    campaigns_per_person integer, campaign_bytes integer, pictures_per_campaign integer, all_campaign_bytes bigint)
language sql immutable set search_path = '' as $$
    select 10, 400 * 1024, 60, 100 * 1024 * 1024::bigint;
$$;

-- The limits of the cards. A card has one picture at most. Codes stay taken after a card is gone,
-- because somebody may have printed it.
create or replace function community.card_limits() returns table (
    cards_per_person integer, card_bytes integer, codes_per_person integer, all_card_bytes bigint)
language sql immutable set search_path = '' as $$
    select 100, 20 * 1024, 2000, 50 * 1024 * 1024::bigint;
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

-- A campaign brings along its monsters and cards, so it needs nothing else from the server.
create table if not exists community.campaigns (
    id uuid primary key,
    author uuid not null references community.authors on delete cascade,
    name text not null,
    description text not null,
    -- The rank of the last monster.
    rank integer not null,
    stages integer not null,
    banner text not null,
    template text not null,
    pictures text[] not null,
    data text not null,
    created_at timestamptz not null default now(),
    changed_at timestamptz not null default now(),
    is_hidden boolean not null default false
);
create index if not exists campaigns_created on community.campaigns (created_at desc);
create index if not exists campaigns_author on community.campaigns (author);

create table if not exists community.cards (
    id uuid primary key,
    author uuid not null references community.authors on delete cascade,
    name text not null,
    -- A file in the bucket, or empty.
    picture text not null,
    data text not null,
    created_at timestamptz not null default now(),
    changed_at timestamptz not null default now(),
    is_hidden boolean not null default false
);
create index if not exists cards_created on community.cards (created_at desc);
create index if not exists cards_author on community.cards (author);

-- Which card a QR code belongs to, for single cards and for those inside of campaigns. The key
-- makes sure that no code is given away twice, even if two people upload at the same moment.
create table if not exists community.card_codes (
    code text primary key,
    card uuid not null,
    author uuid not null references community.authors on delete cascade
);
create index if not exists card_codes_author on community.card_codes (author);

-- Nobody gets in directly, even if the schema is opened by mistake one day.
alter table community.authors enable row level security;
alter table community.bosses enable row level security;
alter table community.campaigns enable row level security;
alter table community.cards enable row level security;
alter table community.card_codes enable row level security;

-- Files of a person that no boss, card or campaign of theirs shows. An hour of patience, because the
-- pictures are uploaded first.
create or replace function community.unused_pictures(p_person uuid, p_age interval) returns jsonb
language sql stable set search_path = '' as $$
    select coalesce(jsonb_agg(o.name), '[]'::jsonb) from storage.objects o
    where o.bucket_id = 'bosses' and o.name like p_person::text || '/%' and o.created_at < now() - p_age
        and not exists (select 1 from community.bosses b where b.author = p_person and (b.banner = o.name or o.name = any (b.pictures)))
        and not exists (select 1 from community.campaigns c where c.author = p_person and (c.banner = o.name or o.name = any (c.pictures)))
        and not exists (select 1 from community.cards k where k.author = p_person and k.picture = o.name);
$$;

-- The code on the back of a card. Without one of its own it follows from the id, just like in
-- CustomCard.Code.
create or replace function community.code_of(p_card uuid, p_data text) returns text
language sql immutable set search_path = '' as $$
    select coalesce(nullif(p_data::jsonb ->> 'code', ''), encode(substring(uuid_send(p_card) from 1 for 6), 'base64'));
$$;

-- The cards a campaign brings along. Fails if the text is broken.
create or replace function community.campaign_cards(p_data text) returns table (card uuid, code text)
language sql immutable set search_path = '' as $$
    select (part ->> 'id')::uuid, community.code_of((part ->> 'id')::uuid, part ->> 'data')
    from jsonb_array_elements(coalesce(p_data::jsonb -> 'cards', '[]'::jsonb)) part;
$$;

-- Reserves the codes for these cards of a person. Answers with nothing, or with an error and the code
-- that belongs to another card. The codes of the game all end with "==", so they never fit the form.
create or replace function community.claim_codes(p_person uuid, p_cards uuid[], p_codes text[]) returns jsonb
language plpgsql set search_path = '' as $$
declare
    other text;
begin
    if exists (select 1 from unnest(p_codes) c where c is null or c !~ '^[A-Za-z0-9+/]{8}$') then
        return jsonb_build_object('error', 'refused');
    end if;
    -- Twice in the same campaign.
    select c into other from (select distinct * from unnest(p_cards, p_codes) as pair(card, c)) pairs group by c having count(*) > 1 limit 1;
    if other is null then
        select k.code into other from unnest(p_cards, p_codes) as pair(card, c) join community.card_codes k on k.code = pair.c
        where k.card <> pair.card or k.author <> p_person limit 1;
    end if;
    if other is not null then
        return jsonb_build_object('error', 'codetaken', 'taken', other);
    end if;
    if (select count(*) from community.card_codes where author = p_person) + cardinality(p_codes) > (select codes_per_person from community.card_limits()) then
        return jsonb_build_object('error', 'toomany');
    end if;
    insert into community.card_codes (code, card, author) select distinct pair.c, pair.card, p_person from unnest(p_cards, p_codes) as pair(card, c)
    on conflict (code) do nothing;
    -- Somebody else was faster by a moment.
    select k.code into other from unnest(p_cards, p_codes) as pair(card, c) join community.card_codes k on k.code = pair.c
    where k.card <> pair.card or k.author <> p_person limit 1;
    return case when other is not null then jsonb_build_object('error', 'codetaken', 'taken', other) end;
end $$;

-- The cards of campaigns that were uploaded before there were codes here.
do $$
declare
    c record;
begin
    for c in select author, data from community.campaigns order by created_at loop
        begin
            insert into community.card_codes (code, card, author) select code, card, c.author from community.campaign_cards(c.data) on conflict (code) do nothing;
        exception when others then
            raise notice 'A campaign has no readable cards: %', sqlerrm;
        end;
    end loop;
end $$;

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

-- The campaigns, just like the bosses.
create or replace function public.campaign_list(p_search text, p_only_mine boolean, p_offset integer, p_count integer) returns jsonb
language sql stable security definer set search_path = '' as $$
    with found as (
        select c.id, c.name, c.description, c.rank, c.stages, a.name as author, c.banner, c.template, c.changed_at, c.author = (select auth.uid()) as is_mine,
            row_number() over (order by c.created_at desc, c.id) as place
        from community.campaigns c join community.authors a on a.id = c.author
        where (not c.is_hidden or c.author = (select auth.uid()))
            and (not coalesce(p_only_mine, false) or c.author = (select auth.uid()))
            and (coalesce(p_search, '') = '' or strpos(lower(c.name || ' ' || a.name), lower(left(p_search, 60))) > 0)
        order by c.created_at desc, c.id
        offset greatest(coalesce(p_offset, 0), 0) limit least(greatest(coalesce(p_count, 20), 1), 40) + 1)
    select jsonb_build_object('error', '',
        'author', coalesce((select name from community.authors where id = (select auth.uid())), ''),
        'hasMore', (select count(*) from found) > least(greatest(coalesce(p_count, 20), 1), 40),
        'campaigns', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'name', name, 'description', description, 'rank', rank,
            'stages', stages, 'author', author, 'banner', banner, 'template', template, 'changed', changed_at, 'isMine', coalesce(is_mine, false)) order by place)
            from found where place <= greatest(coalesce(p_offset, 0), 0) + least(greatest(coalesce(p_count, 20), 1), 40)), '[]'::jsonb));
$$;

create or replace function public.campaign_read(p_id uuid) returns jsonb
language sql stable security definer set search_path = '' as $$
    select coalesce((select jsonb_build_object('error', '', 'data', c.data) from community.campaigns c
        where c.id = p_id and (not c.is_hidden or c.author = (select auth.uid()))), jsonb_build_object('error', 'unknown'));
$$;

create or replace function public.campaign_publish(p_id uuid, p_author text, p_name text, p_description text, p_rank integer,
    p_stages integer, p_banner text, p_template text, p_pictures text[], p_data text) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    l record;
    files text[] := coalesce(p_pictures, '{}');
    cards uuid[];
    codes text[];
    problem jsonb;
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    select * into l from community.campaign_limits();
    if coalesce(length(trim(p_name)) not between 1 and 60 or p_rank not between 0 and 10 or p_stages not between 1 and 100
        or length(p_description) > 1000
        or length(trim(p_author)) not between 2 and 24 or p_name || p_author ~ '[<>[:cntrl:]]' or length(p_template) > 60
        or p_data is null or p_id is null or p_banner is null, true) then
        return jsonb_build_object('error', 'refused');
    end if;
    if octet_length(p_data) > l.campaign_bytes or cardinality(files) > l.pictures_per_campaign then
        return jsonb_build_object('error', 'toolarge');
    end if;
    if p_banner <> '' then
        files := files || p_banner;
    end if;
    if exists (select 1 from unnest(files) f where f is null or f not like person::text || '/%'
        or not exists (select 1 from storage.objects o where o.bucket_id = 'bosses' and o.name = f)) then
        return jsonb_build_object('error', 'refused');
    end if;
    if exists (select 1 from community.authors where lower(name) = lower(trim(p_author)) and id <> person) then
        return jsonb_build_object('error', 'nametaken');
    end if;
    if exists (select 1 from community.campaigns where id = p_id and author <> person) then
        return jsonb_build_object('error', 'refused');
    end if;

    insert into community.authors (id, name) values (person, trim(p_author)) on conflict (id) do update set name = excluded.name;
    perform 1 from community.authors where id = person for update;
    if (select count(*) from community.campaigns where author = person and id <> p_id) >= l.campaigns_per_person then
        return jsonb_build_object('error', 'toomany');
    end if;
    if (select coalesce(sum(octet_length(data)::bigint), 0) from community.campaigns where id <> p_id) + octet_length(p_data) > l.all_campaign_bytes then
        return jsonb_build_object('error', 'full');
    end if;

    begin
        select coalesce(array_agg(card), '{}'), coalesce(array_agg(code), '{}') into cards, codes from community.campaign_cards(p_data);
    exception when data_exception then
        return jsonb_build_object('error', 'refused');
    end;
    problem := community.claim_codes(person, cards, codes);
    if problem is not null then
        return problem;
    end if;

    insert into community.campaigns (id, author, name, description, rank, stages, banner, template, pictures, data)
    values (p_id, person, trim(p_name), coalesce(p_description, ''), p_rank, p_stages, p_banner, coalesce(p_template, ''), coalesce(p_pictures, '{}'), p_data)
    on conflict (id) do update set name = excluded.name, description = excluded.description, rank = excluded.rank,
        stages = excluded.stages, banner = excluded.banner,
        template = excluded.template, pictures = excluded.pictures, data = excluded.data, changed_at = now();
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour'));
end $$;

create or replace function public.campaign_remove(p_id uuid) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    gone community.campaigns;
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    delete from community.campaigns where id = p_id and author = person returning * into gone;
    if not found then
        return jsonb_build_object('error', 'unknown');
    end if;
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour')
        || to_jsonb(array_remove(gone.pictures || gone.banner, '')));
end $$;

-- The cards. They are small, so the list brings them along completely.
create or replace function public.card_list(p_search text, p_only_mine boolean, p_offset integer, p_count integer) returns jsonb
language sql stable security definer set search_path = '' as $$
    with found as (
        select k.id, k.name, a.name as author, k.data, k.changed_at, k.author = (select auth.uid()) as is_mine,
            row_number() over (order by k.created_at desc, k.id) as place
        from community.cards k join community.authors a on a.id = k.author
        where (not k.is_hidden or k.author = (select auth.uid()))
            and (not coalesce(p_only_mine, false) or k.author = (select auth.uid()))
            and (coalesce(p_search, '') = '' or strpos(lower(k.name || ' ' || a.name), lower(left(p_search, 60))) > 0)
        order by k.created_at desc, k.id
        offset greatest(coalesce(p_offset, 0), 0) limit least(greatest(coalesce(p_count, 20), 1), 100) + 1)
    select jsonb_build_object('error', '',
        'author', coalesce((select name from community.authors where id = (select auth.uid())), ''),
        'hasMore', (select count(*) from found) > least(greatest(coalesce(p_count, 20), 1), 100),
        'cards', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'name', name, 'author', author, 'data', data,
            'changed', changed_at, 'isMine', coalesce(is_mine, false)) order by place)
            from found where place <= greatest(coalesce(p_offset, 0), 0) + least(greatest(coalesce(p_count, 20), 1), 100)), '[]'::jsonb));
$$;

create or replace function public.card_publish(p_id uuid, p_author text, p_name text, p_picture text, p_data text) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    l record;
    code text;
    problem jsonb;
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    select * into l from community.card_limits();
    if coalesce(length(trim(p_name)) not between 1 and 60 or length(trim(p_author)) not between 2 and 24
        or p_name || p_author ~ '[<>[:cntrl:]]' or p_data is null or p_id is null or p_picture is null, true) then
        return jsonb_build_object('error', 'refused');
    end if;
    if octet_length(p_data) > l.card_bytes then
        return jsonb_build_object('error', 'toolarge');
    end if;
    if p_picture <> '' and (p_picture not like person::text || '/%'
        or not exists (select 1 from storage.objects o where o.bucket_id = 'bosses' and o.name = p_picture)) then
        return jsonb_build_object('error', 'refused');
    end if;
    if exists (select 1 from community.authors where lower(name) = lower(trim(p_author)) and id <> person) then
        return jsonb_build_object('error', 'nametaken');
    end if;
    if exists (select 1 from community.cards where id = p_id and author <> person) then
        return jsonb_build_object('error', 'refused');
    end if;
    begin
        code := community.code_of(p_id, p_data);
    exception when data_exception then
        return jsonb_build_object('error', 'refused');
    end;

    insert into community.authors (id, name) values (person, trim(p_author)) on conflict (id) do update set name = excluded.name;
    perform 1 from community.authors where id = person for update;
    if (select count(*) from community.cards where author = person and id <> p_id) >= l.cards_per_person then
        return jsonb_build_object('error', 'toomany');
    end if;
    if (select coalesce(sum(octet_length(data)::bigint), 0) from community.cards where id <> p_id) + octet_length(p_data) > l.all_card_bytes then
        return jsonb_build_object('error', 'full');
    end if;
    problem := community.claim_codes(person, array[p_id], array[code]);
    if problem is not null then
        return problem;
    end if;

    insert into community.cards (id, author, name, picture, data) values (p_id, person, trim(p_name), p_picture, p_data)
    on conflict (id) do update set name = excluded.name, picture = excluded.picture, data = excluded.data, changed_at = now();
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour'));
end $$;

create or replace function public.card_remove(p_id uuid) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    person uuid := auth.uid();
    gone community.cards;
begin
    if person is null then
        return jsonb_build_object('error', 'signin');
    end if;
    delete from community.cards where id = p_id and author = person returning * into gone;
    if not found then
        return jsonb_build_object('error', 'unknown');
    end if;
    return jsonb_build_object('error', '', 'unused', community.unused_pictures(person, interval '1 hour')
        || to_jsonb(array_remove(array[gone.picture], '')));
end $$;

-- Not even the help functions may be called from outside, except the question before an upload.
revoke all on all functions in schema community from public;
grant usage on schema community to authenticated;
grant execute on function community.may_upload to authenticated;
revoke all on function public.boss_list, public.boss_read, public.boss_publish, public.boss_remove,
    public.campaign_list, public.campaign_read, public.campaign_publish, public.campaign_remove,
    public.card_list, public.card_publish, public.card_remove from public, anon, authenticated;
grant execute on function public.boss_list, public.boss_read, public.campaign_list, public.campaign_read, public.card_list to anon, authenticated;
grant execute on function public.boss_publish, public.boss_remove, public.campaign_publish, public.campaign_remove,
    public.card_publish, public.card_remove to authenticated;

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
