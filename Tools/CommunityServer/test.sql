-- Checks the rules of community.sql on a Postgres of this computer, see test.sh. The first part
-- stands in for what Supabase brings along.
do $$ begin
    if not exists (select 1 from pg_roles where rolname = 'anon') then create role anon nologin; end if;
    if not exists (select 1 from pg_roles where rolname = 'authenticated') then create role authenticated nologin; end if;
end $$;
create schema auth;
create schema storage;
grant usage on schema auth, storage to anon, authenticated;
create table auth.users (id uuid primary key);
create function auth.uid() returns uuid language sql stable as $$ select nullif(current_setting('test.person', true), '')::uuid $$;
create table storage.buckets (id text primary key, name text, public boolean, file_size_limit bigint, allowed_mime_types text[]);
create table storage.objects (bucket_id text, name text, metadata jsonb, created_at timestamptz default now());
alter table storage.objects enable row level security;
grant select, insert, delete on storage.objects to anon, authenticated;
create function storage.foldername(name text) returns text[] language sql immutable as $$
    select (string_to_array(name, '/'))[1:array_length(string_to_array(name, '/'), 1) - 1] $$;
\ir community.sql
\ir community.sql

insert into auth.users values ('00000000-0000-0000-0000-00000000000a'), ('00000000-0000-0000-0000-00000000000b');
create function pg_temp.expect(what text, actual text, wanted text) returns void language plpgsql as $$
begin
    if actual is distinct from wanted then raise exception '%: found %, expected %', what, actual, wanted; end if;
end $$;
grant execute on function pg_temp.expect to public;
create function pg_temp.refuses(what text, command text) returns void language plpgsql as $$
begin
    begin execute command; exception when insufficient_privilege then return; end;
    raise exception '% was allowed', what;
end $$;
create function pg_temp.publish(number integer, files text[] default '{}', data text default '{}', author text default 'Anna', banner text default '') returns text language sql as $$
    select boss_publish(lpad(number::text, 32, '0')::uuid, author, 'Boss ' || number, 3, 50, banner, '', files, data) ->> 'error' $$;
create function pg_temp.campaign(number integer, files text[] default '{}', data text default '{}', author text default 'Anna', banner text default '') returns text language sql as $$
    select campaign_publish(lpad(number::text, 32, '0')::uuid, author, 'Campaign ' || number, 'About the moon', 3, 5, banner, '', files, data) ->> 'error' $$;
create function pg_temp.picture(person text, size integer default 1000, age interval default '0') returns text language sql as $$
    insert into storage.objects values ('bosses', '00000000-0000-0000-0000-00000000000' || person || '/' || gen_random_uuid() || '.jpg', jsonb_build_object('size', size), now() - age) returning name $$;

-- Without signing in: look, but do not touch.
set role anon;
select pg_temp.expect('empty list', boss_list('', false, 0, 20) ->> 'bosses', '[]');
select pg_temp.refuses('publishing without signing in', 'select pg_temp.publish(1)');
select pg_temp.expect('empty list of campaigns', campaign_list('', false, 0, 20) ->> 'campaigns', '[]');
select pg_temp.refuses('publishing a campaign without signing in', 'select pg_temp.campaign(1)');
select pg_temp.refuses('reading the campaigns', 'select * from community.campaigns');
select pg_temp.refuses('reading the table', 'select * from community.bosses');
select pg_temp.refuses('uploading without signing in', $$select pg_temp.picture('a')$$);

set role authenticated;
set test.person = '00000000-0000-0000-0000-00000000000a';
select pg_temp.refuses('reading the table', 'select * from community.bosses');
select pg_temp.refuses('a picture in a strange folder', $$select pg_temp.picture('b')$$);
select pg_temp.expect('a picture that does not exist', pg_temp.publish(1, array['00000000-0000-0000-0000-00000000000a/x.jpg']), 'refused');
select pg_temp.picture('a') as own \gset
select pg_temp.expect('publish', pg_temp.publish(1, array[:'own'], '{}', 'Anna', :'own'), '');
select pg_temp.expect('publish again', pg_temp.publish(1, '{}', '{"v":2}'), '');
select pg_temp.expect('list', boss_list('ANNA', true, 0, 20) #>> '{bosses,0,name}', 'Boss 1');
select pg_temp.expect('mine', boss_list('', false, 0, 20) #>> '{bosses,0,isMine}', 'true');
select pg_temp.expect('too large', pg_temp.publish(2, '{}', repeat('x', 102401)), 'toolarge');
select pg_temp.expect('tags in the name', pg_temp.publish(2, '{}', '{}', '<b>Anna'), 'refused');
select pg_temp.expect('many', string_agg(pg_temp.publish(i), ''), '') from generate_series(2, 20) i;
select pg_temp.expect('one too many', pg_temp.publish(21), 'toomany');
select pg_temp.expect('first page', (select jsonb_array_length(r -> 'bosses') || ' ' || (r ->> 'hasMore') from boss_list('', false, 0, 15) r), '15 true');
select pg_temp.expect('last page', (select jsonb_array_length(r -> 'bosses') || ' ' || (r ->> 'hasMore') from boss_list('', false, 15, 15) r), '5 false');
-- Campaigns.
select pg_temp.picture('a', 1000, '2 hours') as story \gset
select pg_temp.expect('a campaign with a picture that does not exist', pg_temp.campaign(1, array['00000000-0000-0000-0000-00000000000a/x.jpg']), 'refused');
select pg_temp.expect('publish a campaign', pg_temp.campaign(1, array[:'story'], '{}', 'Anna', :'story'), '');
select pg_temp.expect('campaign in the list', campaign_list('anna', true, 0, 20) #>> '{campaigns,0,stages}', '5');
select pg_temp.expect('an id without dashes', campaign_read('00000000000000000000000000000001') ->> 'data', '{}');
select pg_temp.expect('campaign too large', pg_temp.campaign(2, '{}', repeat('x', 409601)), 'toolarge');
select pg_temp.expect('many campaigns', string_agg(pg_temp.campaign(i), ''), '') from generate_series(2, 10) i;
select pg_temp.expect('one campaign too many', pg_temp.campaign(11), 'toomany');
select pg_temp.picture('a', 1000, '2 hours') as old \gset
-- The old picture of the campaign is still in use, the other one is not.
select pg_temp.expect('old picture is reported', boss_remove(lpad('20', 32, '0')::uuid) ->> 'unused', jsonb_build_array(:'old')::text);
select pg_temp.expect('removing a campaign', campaign_remove(lpad('10', 32, '0')::uuid) ->> 'error', '');
-- 30 MB per person.
select pg_temp.expect('30 MB', (pg_temp.picture('a', 300000) is not null)::text, 'true') from generate_series(1, 105);
select pg_temp.refuses('a full folder', $$select pg_temp.picture('a')$$);

set test.person = '00000000-0000-0000-0000-00000000000b';
select pg_temp.expect('a folder of somebody else does not count', (pg_temp.picture('b') is not null)::text, 'true');
select pg_temp.expect('the boss of somebody else', pg_temp.publish(1, '{}', '{}', 'Bert'), 'refused');
select pg_temp.expect('the campaign of somebody else', pg_temp.campaign(1, '{}', '{}', 'Bert'), 'refused');
select pg_temp.expect('removing the campaign of somebody else', campaign_remove(lpad('1', 32, '0')::uuid) ->> 'error', 'unknown');
select pg_temp.expect('the name of somebody else', pg_temp.publish(30, '{}', '{}', 'anna'), 'nametaken');
select pg_temp.expect('a picture of somebody else', pg_temp.publish(30, array[:'own'], '{}', 'Bert'), 'refused');
select pg_temp.expect('removing the boss of somebody else', boss_remove(lpad('1', 32, '0')::uuid) ->> 'error', 'unknown');

reset role;
-- 800 MB for everybody together.
insert into storage.objects select 'bosses', 'x/' || i, '{"size": 300000}' from generate_series(1, 2800) i;
update community.bosses set is_hidden = true where id = lpad('1', 32, '0')::uuid;
update community.campaigns set is_hidden = true where id = lpad('1', 32, '0')::uuid;
set role authenticated;
select pg_temp.refuses('a full server', $$select pg_temp.picture('b')$$);
select pg_temp.expect('hidden campaign', campaign_read(lpad('1', 32, '0')::uuid) ->> 'error', 'unknown');
select pg_temp.expect('hidden for others', boss_read(lpad('1', 32, '0')::uuid) ->> 'error', 'unknown');
set test.person = '00000000-0000-0000-0000-00000000000a';
select pg_temp.expect('not hidden for the author', boss_read(lpad('1', 32, '0')::uuid) ->> 'data', '{"v":2}');
reset role;
delete from auth.users;
select pg_temp.expect('deleting a person deletes their bosses', ((select count(*) from community.bosses) + (select count(*) from community.campaigns))::text, '0');
\echo All rules hold.
