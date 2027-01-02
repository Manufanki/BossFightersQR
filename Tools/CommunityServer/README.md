# Server für die Bosse, Karten und Kampagnen aller Spieler

Jeder kann ohne Anmeldung alle Bosse, Karten und Kampagnen ansehen, spielen und kopieren. Nur wer hochlädt, meldet sich mit Google an. Texte liegen in Postgres, Bilder im Speicher von Supabase. Alle Regeln stehen in `community.sql`, damit sie auch gelten, wenn jemand das Spiel umgeht.

## Grenzen

| Was | Grenze |
| --- | --- |
| Ein Bild | 300 KB, nur JPEG. Das Spiel verkleinert Bilder vorher selbst. |
| Ein Boss ohne Bilder | 100 KB |
| Bosse je Konto | 20 |
| Eine Kampagne ohne Bilder | 400 KB, mit allen Monstern und Karten |
| Bilder je Kampagne | 60 |
| Kampagnen je Konto | 10 |
| Eine Karte ohne Bild | 20 KB |
| Karten je Konto | 100 |
| QR-Codes je Konto | 2000, auch die gelöschter Karten |
| Alle Bilder eines Kontos | 30 MB |
| Alle Bilder zusammen | 800 MB, danach nimmt der Server nichts mehr an |

Die Zahlen stehen oben in `community.sql` in `community.limits()`, `community.campaign_limits()` und `community.card_limits()`. Die Gratis-Stufe erlaubt 1 GB Dateien, 500 MB Datenbank und 5 GB Downloads im Monat (Stand Januar 2027). Den Download begrenzt nichts von selbst. Kleine Banner in der Liste und ein Jahr Zwischenspeicher im Browser halten ihn niedrig.

## Einrichten

1. Im SQL Editor von Supabase `community.sql` ausführen. Die Datei legt auch den Bilderspeicher `bosses` an. Nach einer Änderung an der Datei einfach noch einmal ausführen, vorhandene Bosse, Karten und Kampagnen bleiben erhalten.
2. In der [Google Cloud Console](https://console.cloud.google.com) ein Projekt mit Zustimmungsbildschirm („External“, veröffentlicht) und einen OAuth-Client vom Typ „Web application“ anlegen. Weiterleitungs-URI: `https://<projekt>.supabase.co/auth/v1/callback`.
3. In Supabase unter Authentication, Sign In / Providers, Google einschalten und Client-ID und Secret eintragen. Das Secret gehört nur dorthin, nie ins Projekt.
4. Unter Authentication, URL Configuration, die Adresse des Spiels als Site URL und als Redirect URL (mit `**` am Ende) eintragen.

## Einen Boss sperren

Im SQL Editor: `update community.bosses set is_hidden = true where name = '…';` Dann sieht ihn nur noch, wer ihn gebaut hat. Erneutes Hochladen hebt die Sperre nicht auf.

Für eine Kampagne steht dort `community.campaigns` statt `community.bosses`, für eine Karte `community.cards`.

## QR-Codes der Karten

`community.card_codes` hält fest, welcher Karte ein QR-Code gehört, auch bei Karten in Kampagnen. Der Code ist der Schlüssel der Tabelle, darum kann ihn nie eine zweite Karte bekommen. Er bleibt vergeben, wenn die Karte offline geht, denn jemand könnte sie gedruckt haben. Codes des Spiels enden auf `==` und werden abgelehnt.

## Testen

`test.sh` spielt `community.sql` in ein leeres Postgres auf diesem Computer ein und prüft mit `test.sql` jede Regel. Als Benutzer `postgres` starten.
