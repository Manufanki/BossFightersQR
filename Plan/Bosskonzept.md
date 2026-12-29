# Bosskonzept: ein Baukasten für Monsterfähigkeiten

Ein Boss besteht nur aus Daten (`BossData`). Kein Boss hat eigenen Code. Neue Ideen kommen als kleiner Baustein dazu und stehen danach allen Bossen zur Verfügung.

## Der Grundsatz

Jede Fähigkeit beantwortet vier Fragen:

| Frage | Baustein | Beispiel |
| --- | --- | --- |
| **Wann?** | Auslöser (`BossTrigger`) | Ein Held heilt sich |
| **Nur wenn?** | Bedingungen (`BossCondition`), alle müssen stimmen | Der Boss ist am Boden, ab Runde 3 |
| **Was?** | Effekte (`BossEffect`), beliebig viele | Zähler steigt um 1, 2 Schaden |
| **Wer und wie viel?** | Ziel und Wert im Effekt | Held mit den meisten Leben, 1 pro Schild |

Dazu kommt ein **Limit** (einmal pro Runde, pro Held und Runde, pro Kampf). Mit „Silent“ läuft eine Fähigkeit ohne Fenster.

Beispiel „Steinling-Attacke“: Auslöser *Karte gespielt (Zusatzaktion)*, Effekt *Schaden*, Ziel *aktiver Held*, Wert *Zähler „Steinling“*.

## Was es gibt

**Auslöser:** Runde und Phase, Leben (Punkte oder Prozent, auf Wunsch sofort), harter Treffer, Schild zerstört, markierter Schild zerstört, Karte gespielt (nach Art, Schadensart und Anzahl), Held verletzt, Boss besiegt, Form gewechselt, Körperteil getroffen oder besiegt, Zähler erreicht.

**Bedingungen:** Form, Körperteil, Zahl der Körperteile, Zähler, Leben in Prozent, übrige Schilde, Runde (auch im Zyklus), Schwierigkeit, Spielerzahl, Zufall, Marke beim aktiven Helden.

**Effekte gegen Helden:** Schaden (auch pro Handkarte, Marker oder Fluch), Marker und Flüche, Karten ablegen, entfernen, verlieren oder ziehen, Angriffe der Helden schwächen, Entscheidung, Bedrohen, Marke vor einen Helden legen.

**Effekte am Boss:** Angriffe stärker oder schwächer, sofort angreifen, heilen, Leben verlieren, Gift, Schilde und Schildmarken ändern, Form wechseln, Körperteile ändern, Verteidiger wechseln, Zähler ändern, etwas verbergen.

**Verbindende Effekte:** Zufall (eines von mehreren) und Anweisung (freier Text für alles, was am Tisch passiert).

**Ziele:** alle, aktiver Held, zufälliger Held, zwei zufällige, alle anderen, meiste oder wenigste Leben, meiste Marker, Held mit der Marke, alle ohne Marke.

**Werte:** feste Zahl, Zufallsbereich, Runde, Spielerzahl, Leben oder fehlende Leben des Bosses, Zähler, Leben und Zahl der Körperteile, Summe oder Zahl der Schilde, Gift auf dem Boss. Jeder Wert lässt sich malnehmen, verschieben und an die Schwierigkeit anpassen.

## Der Zustand des Bosses

- **Formen** haben eigene Schilde, Angriffe, Immunitäten und auf Wunsch neue Leben. Damit gehen Fliegen, Auferstehung und wechselnde Köpfe.
- **Körperteile** haben eigene Leben und eine Schwäche. Es gibt drei Regeln: *Shares* (Teil und Boss verlieren beide), *Blocks* (das Teil fängt alles ab) und *Guards* (nur eines verteidigt zurzeit).
- **Zähler** merken sich eine Zahl. Beginnt der Name mit `_`, sehen die Spieler ihn nicht.
- **Marke vor einem Helden**, zum Beispiel eine Bombe oder eine Puppe. Immer nur ein Held hat sie.
- **Schildregeln** legen fest, ob Schilde wachsen, schwanken und welche Zeichen sie tragen.
- **Wut** ab einer Runde, **Leben nach Spielerzahl** und Schwierigkeit.

## Eine neue Idee einbauen

**Ohne Code:** `BossData` öffnen, Fähigkeit hinzufügen, Bausteine wählen. Der Inspector meldet fehlende Namen und leere Einträge.

**Mit Code**, wenn ein Baustein fehlt. Es ist immer genau eine neue Klasse. Sie erscheint von selbst im Inspector:

```csharp
// Der Boss verdoppelt sein Gift und gibt es den Helden.
[Serializable]
public class BossSharePoisonEffect : BossHeroEffect
{
    public override PreparedBossEffect Prepare(IBossEffectContext context)
    {
        int tokens = context.Boss.PoisonTokens;
        return Prepare(context, who => $"{tokens} Giftmarker für {who}.", true,
            player => context.Heroes.AddTokens(player, StatusEffectType.Poison, tokens));
    }
}
```

- Neuer Effekt: von `BossEffect` erben, bei Zielen auf Helden von `BossHeroEffect`.
- Neue Bedingung: von `BossCondition` erben und `IsMet` schreiben.
- Neuer Auslöser: von `BossTrigger` erben und `Matches` schreiben. Braucht er ein Ereignis, das es noch nicht gibt, kommt eine Klasse in `BattleEvent.cs` und eine Meldung im Kampf dazu.
- Neue Werte in Aufzählungen immer ans Ende, denn die Assets speichern Zahlen.

Würfel fallen in `Prepare`, Änderungen passieren erst beim Anwenden. So stimmen Text und Wirkung immer überein.

## Die Standardbosse

| Boss | Trägt vor allem | Grundlage |
| --- | --- | --- |
| Mr. Puppet | Runden, Lebensverlust | Videos |
| 1 Der Prinz | Reaktion auf Treffer, halbes Leben | Videos |
| 2 Die Seelenjägerin | Auferstehung, Lebensraub | Videos |
| 3 Der Ätherdrache | Zwei Formen, Landebalken, Sofortangriff | Videos |
| 4 Der Steinriese | Zähler, Reaktion auf Karten | Videos |
| 5 Der dreiköpfige Oger | Rundenzyklus, drei Köpfe | Videos |
| 6 Tentakoloss | Wechselnde Verteidiger, Bedrohen, Tinte | Videos |
| 7 Magmaros | Diener, Zahl der Angriffe | Videos |
| 8 Bombossa | Marke „Bombe“, Zündschnur | **Nachempfunden** |
| 9 Jelly | Teilen, Schleimkarten, „Verloren“ | **Nachempfunden** |
| 10 Madame Voodoo | Marke „Puppe“, Zufall | **Nachempfunden** |

Zu Boss 8 bis 10 sind nur die neuen Regeln bekannt (Tickende Bombe, Teilen und Schleimkarten, Voodoopuppe), nicht die einzelnen Fähigkeiten. Alle Zahlen sind Richtwerte für zwei Helden. Texte und Namen der Angriffe sind eigene.

## Bewusst offen

- Das Gift auf dem Boss sinkt im Original nach jeder Statusphase. Um wie viel, ist unbekannt, deshalb bleibt es konstant.
- „Tickende Bombe“ und „Voodoopuppe“ sind keine scanbaren Karten im Projekt. Die App merkt sich nur, vor wem sie liegen.
- Eigene Bilder der Bosse fehlen. Sie nutzen vorhandene Hintergründe.

## Tests

`BossBuildingBlockTests` prüft die Bausteine einzeln. `StandardBossTests` prüft die Daten jedes Bosses und spielt gegen jeden viele Kämpfe mit zufälligen Karten, mit 1 bis 7 Helden, auf allen Stufen und mit beiden Arten, die Helden zu zählen.
