# Kampfsimulator

Spielt ganze Bosskämpfe ohne Unity, ohne Kamera und ohne Spieler. So lässt sich prüfen, wie schwer ein Boss ist und ob er überhaupt zu schaffen ist.

Die Simulation selbst liegt im Spiel (`Assets/Scripts/Simulation`). In der Boss-Information zeigt der Reiter „Chancen“ damit für jeden Rang, ob der Boss zu schaffen ist. Dieses Werkzeug nutzt dieselben Klassen für große Läufe ohne Unity.

Die Kampfregeln sind **keine Kopie**: Das Projekt übersetzt die echten Skripte aus `Assets/Scripts/Core`, `Cards` und `Boss` und liest die echten Karten und Bosse aus `Assets/Resources`. Änderst du einen Boss im Inspector, gilt das beim nächsten Lauf sofort. Neue Bosse in `Assets/Resources/Bosses` sind automatisch dabei.

## Starten

Du brauchst das [.NET SDK 8](https://dotnet.microsoft.com/download). Unity muss nicht laufen.

```
cd Tools/BattleSimulator
dotnet run -c Release -- analyze --boss 4               # Schnellanalyse: ein Boss, alle Ränge, 1 bis 2 Sekunden
dotnet run -c Release -- ranks                          # dasselbe für alle Bosse, Stufen und Gruppengrößen
dotnet run -c Release -- sweep --boss 4 --fights 20     # ein Boss, 20 Kämpfe je Kombination
dotnet run -c Release -- sweep --fights 100             # alles, rund 2,5 Millionen Kämpfe
dotnet run -c Release -- format                        # alle Bosse speichern und wieder laden
dotnet run -c Release -- generate                      # zufällige Bosse erfinden, einstellen und prüfen
dotnet run -c Release -- fight --boss 4 --players 3 --tactic defensiv --seed 7   # ein Kampf zum Mitlesen
dotnet run -c Release -- check                          # prüft den Simulator selbst
dotnet run -c Release -- virtual                        # spielt zufällige Kämpfe mit virtuellen Karten und prüft, dass keine Karte verloren geht
dotnet run -c Release -- online                         # mehrere Geräte spielen online zusammen und müssen immer denselben Kampf zeigen
dotnet run -c Release -- random                         # 2.000 zufällige Bosse: Kommt jeder Kampf zu einem Ende?
dotnet run -c Release -- texts                          # sammelt alle Spieltexte in en.po ein und meldet fehlende Übersetzungen
```

`fight` zeigt den Kampf mit `--language en` auf Englisch. Wie Texte übersetzt werden, steht in [Plan/Sprachen.md](../../Plan/Sprachen.md).

`sweep` schreibt zwei Dateien nach `results/`: `combinations.csv` (eine Zeile je Boss, Stufe, Gruppe und Taktik) und `loot.csv` (Siege je Loot-Karte). Mit `--loot results/loot.csv` nehmen die Helden im nächsten Lauf nicht mehr zufällige, sondern die bisher erfolgreichsten Loot-Karten.

## Was durchgespielt wird

- **Gruppen:** alle 192 Kombinationen aus 2, 3 und 4 Helden. Jedes Volk und jede Klasse gibt es in der Schachtel einmal, also 72 + 96 + 24 Gruppen.
- **Stufen:** Beginner, Advanced, Professional und Insane.
- **Taktiken:** defensiv, ausgewogen und aggressiv.
- **Loot:** Vor Boss *n* hat jeder Held genau eine Karte aus jedem Rang von 1 bis *n* − 1. Jede Loot-Karte gibt es nur einmal.

## Schnellanalyse nach Rang

`BossAnalysis` rechnet einen Boss gegen Gruppen mit Rang 0 bis 10, höchstens 100 Kämpfe je Rang. Sie funktioniert mit jedem Boss, der einen Angriff hat, auch mit selbst gebauten.

- Der Rang bestimmt Völker- und Klassenkarten, Gegenstände und den Loot: je Held eine zufällige Karte aus jedem Rang bis zum eigenen.
- Alle Ränge spielen reihum mit demselben Glück. Darum sind die Zahlen früh vergleichbar und werden mit der Zeit genauer. Nach 100 Kämpfen kann eine Quote noch um bis zu 10 Punkte danebenliegen.
- Hat ein Rang 20 Kämpfe nacheinander gewonnen oder verloren, spielt er nicht weiter.
- Unter 5 % Siege heißt „Kaum machbar“, unter 30 % „Sehr schwer“, unter 60 % „Fordernd“, unter 90 % „Gut machbar“, darüber „Leicht“.
- Neben der Quote steht die durchschnittliche Rundenzahl, gewonnene und verlorene Kämpfe zusammen. Ab 7 Runden ist sie orange.
- Vorsichtige Gruppen brauchen etwa 2 Runden länger als die ausgewogenen Helden der Analyse (`ranks --tactic defensiv`).

`sweep` nimmt dagegen immer den Rang direkt unter dem Boss.

## Was am Tisch passiert

Die App kennt Hand und Stapel der Spieler nicht. Das übernimmt der Simulator (`SimulatedTable.cs`): Nachziehstapel, Ablage, Auslage, „Verloren“, Handkartenlimit mit Lähmung und Flüchen, zufällige Karten bei Panik, Schleimkarten, Feuer, dauerhaft ausliegende Karten.

- Leben, Handkarten und Fähigkeiten kommen von den Völker- und Klassenkarten, die die Gruppe vor diesem Boss hat (Rang = Boss − 1, in der Schnellanalyse jeder Rang).
- Für jede Loot-Karte bleibt die schwächste Aktionskarte zu Hause, das Deck hat immer mindestens 20 Karten.
- Gegenstände nach Regelheft: ab Rang 0 Rucksack und ein Heiltrank pro Held, ab 1 Glücksbringer, ab 2 Medizintasche, ab 3 Trinkschlauch.

## Die Taktiken

Stehen in `HeroTactic.cs` als wenige Zahlen und lassen sich dort ändern oder ergänzen.

| Taktik | Verhalten |
| --- | --- |
| defensiv | Schutz kommt immer zuerst, solange er einen Angriff senkt. Danach Heilung und Angriff. |
| ausgewogen | Vergleicht jede Karte: Ein Punkt Schutz zählt fast so viel wie ein Punkt Schaden. |
| aggressiv | Greift an, was geht. Schützt und heilt kaum. |

Alle drei verhindern eine Niederlage, die sie kommen sehen. Alle drei kennen die sichtbaren Fähigkeiten des Bosses, zum Beispiel Schildzeichen, und die Hände der Mitspieler.

## Grenzen

- Die Helden denken **eine Karte voraus**, nicht mehrere. Eine erfahrene Runde spielt besser, eine unerfahrene schlechter. Die Siegquoten zeigen deshalb vor allem, wie die Bosse zueinander stehen, nicht die genaue Chance einer echten Gruppe.
- Opas Glasauge nutzt niemand; der Troll spielt mit seiner Fähigkeit immer die oberste Karte.
- Mr. Puppet wird mit dem ganzen Deck gespielt. Im Original fehlen dort noch einige Karten.
- Fragt ein neuer Boss etwas, das der Simulator nicht kennt, entscheidet der Zufall (`HeroBrain.cs`). Setzen sich Fähigkeiten endlos gegenseitig in Gang, zählt der Kampf als Niederlage.
