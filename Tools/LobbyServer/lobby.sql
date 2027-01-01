-- The online lobbies. Run once in the SQL editor of Supabase; running it again changes nothing that
-- already exists. Browsers cannot touch the tables, they may only call the three functions.
--
-- A lobby is a log: every line gets the next number, and every device reads the same lines in the
-- same order. What the lines mean is decided by LobbyState.cs and OnlineFight.cs.

create extension if not exists pgcrypto with schema extensions;

create schema if not exists lobby;
revoke all on schema lobby from public;

create table if not exists lobby.lobbies (
    code text primary key,
    last_index integer not null default 0,
    created_at timestamptz not null default now(),
    used_at timestamptz not null default now()
);

create table if not exists lobby.entries (
    code text not null references lobby.lobbies on delete cascade,
    index integer not null,
    sender text not null,
    kind text not null,
    data text not null,
    primary key (code, index)
);

-- Everybody sees who wrote a line, but nobody can write in their name without the secret.
create or replace function lobby.member_of(p_secret text) returns text
language sql immutable set search_path = '' as $$
    select left(encode(extensions.digest(p_secret, 'sha256'), 'hex'), 16);
$$;

create or replace function lobby.answer(p_code text, p_secret text, p_after integer) returns jsonb
language sql stable set search_path = '' as $$
    select jsonb_build_object(
        'error', '',
        'code', p_code,
        'member', lobby.member_of(p_secret),
        'entries', coalesce((
            select jsonb_agg(jsonb_build_object('index', e.index, 'sender', e.sender, 'kind', e.kind, 'data', e.data) order by e.index)
            from lobby.entries e where e.code = p_code and e.index > p_after), '[]'::jsonb));
$$;

create or replace function lobby.is_valid(p_secret text, p_kind text, p_data text) returns boolean
language sql immutable set search_path = '' as $$
    select coalesce(length(p_secret) between 32 and 128
        and p_kind in ('group', 'details', 'hero', 'remove', 'claim', 'start', 'move', 'finish')
        and octet_length(p_data) <= case p_kind when 'group' then 32768 else 4096 end, false);
$$;

create or replace function public.lobby_create(p_secret text, p_kind text, p_data text) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    -- Without letters and digits that look alike.
    letters constant text := 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
    new_code text;
    random_bytes bytea;
begin
    if p_kind is distinct from 'group' or not lobby.is_valid(p_secret, p_kind, p_data) then
        return jsonb_build_object('error', 'refused');
    end if;

    -- Nobody needs a lobby that has been empty for half a year.
    delete from lobby.lobbies where used_at < now() - interval '180 days';

    loop
        random_bytes := extensions.gen_random_bytes(6);
        select string_agg(substr(letters, 1 + get_byte(random_bytes, i) % length(letters), 1), '') into new_code from generate_series(0, 5) i;
        insert into lobby.lobbies (code, last_index) values (new_code, 1) on conflict do nothing;
        exit when found;
    end loop;
    insert into lobby.entries values (new_code, 1, lobby.member_of(p_secret), p_kind, p_data);
    return lobby.answer(new_code, p_secret, 0);
end $$;

create or replace function public.lobby_send(p_code text, p_secret text, p_kind text, p_data text, p_after integer) returns jsonb
language plpgsql security definer set search_path = '' as $$
declare
    new_index integer;
begin
    if p_kind = 'group' or not lobby.is_valid(p_secret, p_kind, p_data) then
        return jsonb_build_object('error', 'refused');
    end if;

    -- Locks the lobby, so the numbers have no gaps and appear in order.
    update lobby.lobbies set last_index = last_index + 1, used_at = now() where code = p_code returning last_index into new_index;
    if not found then
        return jsonb_build_object('error', 'unknown');
    end if;
    insert into lobby.entries values (p_code, new_index, lobby.member_of(p_secret), p_kind, p_data);

    -- The moves of finished fights would only slow down whoever joins later.
    if p_kind = 'start' then
        delete from lobby.entries e where e.code = p_code and e.kind = 'move'
            and e.index < (select max(f.index) from lobby.entries f where f.code = p_code and f.kind = 'finish');
    end if;
    return lobby.answer(p_code, p_secret, p_after);
end $$;

create or replace function public.lobby_read(p_code text, p_secret text, p_after integer) returns jsonb
language plpgsql stable security definer set search_path = '' as $$
begin
    if not exists (select 1 from lobby.lobbies where code = p_code) then
        return jsonb_build_object('error', 'unknown');
    end if;
    return lobby.answer(p_code, p_secret, p_after);
end $$;

revoke all on all functions in schema lobby from public;
revoke all on function public.lobby_create, public.lobby_send, public.lobby_read from public;
grant execute on function public.lobby_create, public.lobby_send, public.lobby_read to anon, authenticated;
