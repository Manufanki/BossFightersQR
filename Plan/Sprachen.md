# Sprachen

Das Spiel gibt es auf Deutsch und Englisch. Die Sprache steht im Menü unter Einstellungen. Solange niemand gewählt hat, starten deutsche Geräte auf Deutsch und alle anderen auf Englisch. Online darf jedes Gerät seine eigene Sprache haben, weil die Geräte nur Züge austauschen.

## Neue oder geänderte Texte

1. Den deutschen Text ganz normal schreiben, im Code innerhalb von `Texts.Get("…")` oder `Texts.Format($"…")`.
2. In Unity **BossFightersQR > Texte einsammeln** wählen. Neue Texte landen ohne Übersetzung in `Assets/Resources/Texts/en.po`, geänderte werden zur Prüfung markiert, unbenutzte verschwinden.
3. Die Datei mit [Poedit](https://poedit.net) öffnen und die offenen Einträge übersetzen.

Fehlt eine Übersetzung, erscheint der deutsche Text. Der Test `EveryTextIsTranslatedToEnglish` meldet Lücken. Ohne Unity geht dasselbe mit `dotnet run -c Release -- texts` in `Tools/BattleSimulator`.

## Im Code

| Wofür | Aufruf |
| --- | --- |
| Fester Text | `Texts.Get("Karten ablegen")` |
| Text mit Werten | `Texts.Format($"{name} verliert {amount} Leben.")`, in der Übersetzung `{0}`, `{1}` |
| Einzahl und Mehrzahl | `Texts.Count(cards, "{0} Karte", "{0} Karten")` |
| Ein Wort mit zwei Bedeutungen | `Texts.In("marker", "Gift")` |
| Listen und Felder, die erst beim Anzeigen übersetzt werden | `[TextSource]` am Feld |

- Texte in UXML-Dateien, auf Karten, in Kampagnen und bei Standardbossen brauchen nichts davon. Sie werden beim Anzeigen übersetzt.
- Spielregeln und Simulation dürfen nie nach einem angezeigten Text entscheiden. Dafür gibt es `QuestionKind`.
- Asset-Namen werden nie übersetzt, denn Spielstände und Online-Kämpfe erkennen Karten und Bosse daran.
- Selbst gebaute Bosse bleiben in der Sprache, in der sie geschrieben wurden.

## Weitere Sprache

Eine zweite Datei wie `fr.po` anlegen, `Language` um den Eintrag erweitern, sie in `GameLanguage` laden und einen Knopf in `SettingsWindow.uxml` ergänzen. Im Inspector der Datei muss als Importer `PoImporter` gewählt sein, sonst fehlt sie im Build.
