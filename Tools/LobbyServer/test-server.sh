#!/bin/sh
# A lobby server on this computer for tests. Needs Postgres, and PostgREST as $POSTGREST or in the path.
set -e
here=$(cd "$(dirname "$0")" && pwd)
psql -v ON_ERROR_STOP=1 -q postgres <<'SQL'
drop database if exists lobby_test;
create database lobby_test;
SQL
psql -v ON_ERROR_STOP=1 -q lobby_test <<'SQL'
create schema extensions;
do $$ begin
    if not exists (select 1 from pg_roles where rolname = 'anon') then create role anon nologin; end if;
    if not exists (select 1 from pg_roles where rolname = 'authenticated') then create role authenticated nologin; end if;
end $$;
SQL
psql -v ON_ERROR_STOP=1 -q -f "$here/lobby.sql" lobby_test
PGRST_DB_URI="${PGRST_DB_URI:-postgres:///lobby_test}" PGRST_DB_ANON_ROLE=anon PGRST_DB_SCHEMAS=public PGRST_SERVER_PORT=3000 exec "${POSTGREST:-postgrest}"
