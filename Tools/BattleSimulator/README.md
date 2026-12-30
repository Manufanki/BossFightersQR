# Kampfsimulator

Spielt ganze Bosskämpfe ohne Unity, ohne Kamera und ohne Spieler. So lässt sich prüfen, wie schwer ein Boss ist und ob er überhaupt zu schaffen ist.

Die Kampfregeln sind **keine Kopie**: Das Projekt übersetzt die echten Skripte aus `Assets/Scripts/Core`, `Cards` und `Boss` und liest die echten Karten und Bosse aus `Assets/Resources`. Änderst du einen Boss im Inspector, gilt das beim nächsten Lauf sofort. Neue Bosse in `Assets/Resources/Bosses` sind automatisch dabei.

## Starten

Du brauchst das [.NET SDK 8](https://dotnet.microsoft.com/download). Unity muss nicht laufen.

```
cd Tools/BattleSimulator
dotnet run -c Release -- sweep --boss 4 --fights 20     # ein Boss, 20 Kämpfe je Kombination
dotnet run -c Release -- sweep --fights 100             # alles, rund 2,5 Millionen Kämpfe
dotnet run -c Release -- fight --boss 4 --players 3 --tactic defensiv --seed 7   # ein Kampf zum Mitlesen
dotnet run -c Release -- check                          # prüft den Simulator selbst
```

`sweep` schreibt zwei Dateien nach `results/`: `combinations.csv` (eine Zeile je Boss, Stufe, Gruppe und Taktik) und `loot.csv` (Siege je Loot-Karte). Mit `--loot results/loot.csv` nehmen die Helden im nächsten Lauf nicht mehr zufällige, sondern die bisher erfolgreichsten Loot-Karten.

## Was durchgespielt wird

- **Gruppen:** alle 192 Kombinationen aus 2, 3 und 4 Helden. Jedes Volk und jede Klasse gibt es in der Schachtel einmal, also 72 + 96 + 24 Gruppen.
- **Stufen:** Beginner, Advanced, Professional und Insane.
- **Taktiken:** defensiv, ausgewogen und aggressiv.
- **Loot:** Vor Boss *n* hat jeder Held genau eine Karte aus jedem Rang von 1 bis *n* − 1. Jede Loot-Karte gibt es nur einmal.

## Was am Tisch passiert

Die App kennt Hand und Stapel der Spieler nicht. Das übernimmt der Simulator (`Table.cs`): Nachziehstapel, Ablage, Auslage, „Verloren“, Handkartenlimit mit Lähmung und Flüchen, zufällige Karten bei Panik, Schleimkarten, Feuer, dauerhaft ausliegende Karten.

- Leben, Handkarten und Fähigkeiten kommen von den Völker- und Klassenkarten, die die Gruppe vor diesem Boss hat (Rang = Boss − 1).
- Für jede Loot-Karte bleibt die schwächste Aktionskarte zu Hause, das Deck hat immer mindestens 20 Karten.
- Gegenstände nach Regelheft: ab Boss 1 Rucksack und ein Heiltrank pro Held, ab 2 Glücksbringer, ab 3 Medizintasche, ab 4 Trinkschlauch.

## Die Taktiken

Stehen in `Tactic.cs` als wenige Zahlen und lassen sich dort ändern oder ergänzen.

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
- Fragt ein neuer Boss etwas, das der Simulator nicht kennt, antwortet er zufällig. Kennt er eine Zielauswahl nicht, bricht er mit einer Meldung ab. Beides steht in `Brain.cs`.
