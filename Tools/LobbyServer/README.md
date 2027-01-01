# Server für Online-Lobbys

Die Lobbys liegen in einer Postgres-Datenbank. Der Server speichert nur eine Liste von Zügen je Lobby. Die Regeln rechnet jedes Gerät selbst, deshalb gibt es hier keine Spiellogik.

## Einrichten bei Supabase

1. Auf [supabase.com](https://supabase.com) ein Projekt anlegen, Region Europa.
2. Im SQL Editor den Inhalt von `lobby.sql` einfügen und ausführen.
3. Die Projekt-URL und den öffentlichen Schlüssel (publishable key) in `Assets/Scripts/Game/Community/SupabaseProject.cs` bei `Url` und `PublicKey` eintragen. Den geheimen Schlüssel (secret key) niemals ins Projekt schreiben.

Der öffentliche Schlüssel darf im Spiel stehen: Die Tabellen sind gesperrt, erreichbar sind nur `lobby_create`, `lobby_send` und `lobby_read`.

## Das laufende Projekt

Das Spiel nutzt das Supabase-Projekt „BossFighters“ (Gratis-Stufe, Frankfurt), `lobby.sql` ist dort eingespielt. Supabase pausiert Gratis-Projekte nach etwa einer Woche mit zu wenig Zugriffen. Dagegen fragt `.github/workflows/keep-server-awake.yml` die Datenbank alle sechs Stunden ab. Ist das Projekt trotzdem pausiert: im Dashboard das Projekt öffnen und „Resume project“ wählen.

## Ohne Supabase

Dieselbe Datei läuft auf jedem Postgres mit [PostgREST](https://postgrest.org), auch auf einem eigenen Server. Vorher die Rollen `anon` und `authenticated` sowie das Schema `extensions` anlegen, siehe `test-server.sh`.

## Lokal testen

`test-server.sh` startet Postgres und PostgREST auf diesem Computer. Läuft auch das Spiel lokal, nimmt es mit `?server=http://localhost:3000` diesen Server. Auf jeder anderen Adresse wird der Parameter ignoriert.
