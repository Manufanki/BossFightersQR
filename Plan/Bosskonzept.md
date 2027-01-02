# Bosskonzept: ein Baukasten für Monsterfähigkeiten

Ein Boss besteht nur aus Daten (`BossData`). Kein Boss hat eigenen Code. Neue Ideen kommen als kleiner Baustein dazu und stehen danach allen Bossen zur Verfügung.

## Der Grundsatz

Jede Fähigkeit beantwortet vier Fragen:

| Frage | Baustein | Beispiel |
| --- | --- | --- |
| **Wann?** | Auslöser (`BossTrigger`) | Ein Held heilt sich |
| **Nur wenn?** | Bedingungen (`BossCondition`), alle müssen stimmen | Der Boss ist am Boden, ab Runde 3 |
| **Was?** | Effekte (`BossEffect`), beliebig viele | Variable steigt um 1, 2 Schaden |
| **Wer und wie viel?** | Ziel und Wert im Effekt | Held mit den meisten Leben, 1 pro Schild |

Dazu kommt ein **Limit** (einmal pro Runde, pro Held und Runde, pro Kampf). Mit „Silent“ läuft eine Fähigkeit ohne Fenster.

Beispiel „Steinling-Attacke“: Auslöser *Karte gespielt (Zusatzaktion)*, Effekt *Schaden*, Ziel *aktiver Held*, Wert *Variable „Steinling“*.

## Was es gibt

**Auslöser:** Runde und Phase, Leben (Punkte oder Prozent, auf Wunsch sofort), harter Treffer, Schild zerstört, markierter Schild zerstört, Karte gespielt (nach Art, Schadensart und Anzahl), Held verletzt, Boss besiegt, Form gewechselt, Körperteil getroffen oder besiegt, Variable steigt, sinkt oder ändert sich.

**Bedingungen:** Form, Körperteil, Zahl der Körperteile, Werte vergleichen (gleich, größer, zwischen und so weiter), Leben in Prozent, übrige Schilde, Runde (auch im Zyklus), Schwierigkeit, Spielerzahl, Zufall, Marke beim aktiven Helden.

**Effekte gegen Helden:** Schaden (auch pro Handkarte, Marker oder Fluch), Marker und Flüche, Karten ablegen, entfernen, verlieren oder ziehen, Angriffe der Helden schwächen, Entscheidung, Bedrohen, Marke vor einen Helden legen.

**Effekte am Boss:** Angriffe stärker oder schwächer, sofort angreifen, heilen, Leben verlieren, Gift erhöhen oder senken, Schilde und Schildmarken ändern, Form wechseln, Körperteile ändern, Verteidiger wechseln, Variable ändern (plus, minus, mal, geteilt, setzen, umschalten), etwas verbergen.

**Verbindende Effekte:** Zufall (eines von mehreren) und Anweisung (freier Text für alles, was am Tisch passiert).

**Ziele:** alle, aktiver Held, zufälliger Held, zwei zufällige, alle anderen, meiste oder wenigste Leben, meiste Marker, Held mit der Marke, alle ohne Marke.

**Werte:** feste Zahl, Zufallsbereich, Runde, Spielerzahl, Leben oder fehlende Leben des Bosses, Variable, Leben und Zahl der Körperteile, Summe oder Zahl der Schilde, Zahl der markierten Schilde, Gift auf dem Boss. Zwei Werte lassen sich verrechnen, dazu kommen ein fester Zuschlag, die Anpassung an die Schwierigkeit und die Rundung.

## Der Zustand des Bosses

- **Formen** haben eigene Schilde, Angriffe, Immunitäten, auf Wunsch neue Leben und ein eigenes Bild. Im Editor heißen sie **Zustände**. Damit gehen Fliegen, Auferstehung und wechselnde Köpfe.
- **Körperteile** haben eigene Leben und eine Schwäche. Es gibt drei Regeln: *Shares* (Teil und Boss verlieren beide), *Blocks* (das Teil fängt alles ab) und *Guards* (nur eines verteidigt zurzeit).
- **Variablen** (`BossVariableData`) merken sich etwas: ganze Zahl, Kommazahl (zwei Stellen) oder Ja/Nein, mit Startwert, auf Wunsch mit Grenzen, Rücksetzen jede Runde oder unsichtbar für die Spieler. Die Wirkungen einer Fähigkeit gelten von oben nach unten: Wer zuerst zählt und dann Schaden macht, nutzt den neuen Wert.
- **Marke vor einem Helden**, zum Beispiel eine Bombe oder eine Puppe. Immer nur ein Held hat sie.
- **Schildregeln** legen fest, ob Schilde wachsen, schwanken und welche Zeichen sie tragen.
- **Wut** ab einer Runde, **Leben nach Spielerzahl** und Schwierigkeit.

## Anzeigen

Ein Boss kann eigene Anzeigen in den Kampfbildschirm bringen (`BossData.widgets`, im Inspector unter „Displays“). Eine Anzeige liest nur den Zustand und ändert nie etwas: Ohne sie spielt sich der Boss genauso.

| Art | Zeigt | Beispiel |
| --- | --- | --- |
| `bar` | einen Wert als Balken | Flughöhe des Ätherdrachen |
| `steps` | einen Wert als Stufen | Steinling des Steinriesen |
| `parts` | mehrere Körperteile mit Leben, die aktiven hervorgehoben | Köpfe des Ogers |
| `countdown` | eine Zahl | „Hebt ab in 5 Karten“ |

Jede Anzeige hat Titel, Symbol, Farbe, einen Hinweis (`{zahl}` steht für einen Wert) und auf Wunsch Bedingungen, etwa nur in einer bestimmten Form. Was eine sichtbare Anzeige zeigt, fehlt in der einfachen Liste unter dem Namen. Alles ohne Anzeige steht weiter dort.

**Feste Plätze:** `BelowName` unter dem Bossnamen (höchstens zwei) und `Corner` über der Runde (eine, nur Countdown). Anzeigen mit Bedingungen zählen nicht mit, weil sie sich abwechseln können. Jeder Platz hat seine Regeln für Hochformat, Querformat und Tablet in `BossWidgetStyle.uss`.

**Neue Art:** eine Klasse, die von `BossWidget` erbt, und eine View, die in `BossWidgetViews` eingetragen wird. Die Views brauchen nur `IBossState` und keinen Code aus dem Unity-Editor, damit ein Boss-Editor im Spiel sie als Vorschau verwenden kann. Die Kennung (`Kind`) ändert sich nie, weil gespeicherte Bosse sie enthalten.

## Der Boss-Editor im Spiel

Menü, „Monster-Editor“: eigene Bosse anlegen (leer, aus einer Vorlage oder zufällig) und in fünf Reitern bearbeiten. Code: `Assets/Scripts/UI/Menu/BossEditor`, Aussehen: `BossEditorStyle.uss`.

- **Format** (`Boss/Format`): `BossFormat` schreibt einen Boss als JSON mit Versionsnummer und liest ihn wieder. `BossBlocks` nennt jeden Baustein mit fester Kennung, Gruppe und deutschem Satz. `BossWords` enthält alle deutschen Namen. `BossCheck` findet Fehler, `BossLinks` findet und ändert benutzte Namen.
- **Speichern** (`Game/Bosses`): `BossStore` legt jeden Boss als Datei auf dem Gerät ab, `BossPictures` schneidet hochgeladene Bilder zu. `BossDraft` speichert von selbst und merkt sich Schritte zum Rückgängigmachen.
- **Vorschau:** `FightPreview` zeigt den echten Kampfbildschirm in einer eigenen Textur.
- **Zufall und Ziel:** `BossGenerator` erfindet Bosse, `BossBalancer` stellt die Leben mit Probekämpfen ein. Bei Zufallsbossen erhöht er auch die Angriffe, bis ein Kampf im Schnitt höchstens etwa 6 Runden dauert. Ziel für alle Bosse: im Schnitt unter 7 Runden, gewonnen oder verloren.
- Eigene Bosse bringen weder Rang noch Beute. In Online-Lobbys gibt es sie noch nicht, weil die anderen Geräte sie nicht kennen.
- **Alle Bosse** (`Game/Community`, `CommunityScreen`, `UploadWindow`): Bosse hochladen und die der anderen spielen. `ICommunityService` ist der Server, in Tests ein Ersatz im Speicher. Regeln und Einrichtung: `Tools/CommunityServer/README.md`.

Die Eingaben entstehen aus den Feldern der Klassen. Ein neuer Baustein braucht nur eine Zeile in `BossBlocks` und Namen in `BossWords`; ein Test meldet, was fehlt.

## Das Schnelle Spiel

Menü, „Schnelles Spiel“: nur den Rang des Monsters wählen, das Spiel erfindet den Rest. Code: `QuickGameScreen`.

- `BossInvention` verbindet `BossGenerator`, `MonsterMaker` und `BossBalancer`. Der Monster-Editor nutzt für zufällige Bosse dasselbe.
- `QuickMonster` hält genau ein Monster im Speicher, für die Revanche. Es wird nicht gespeichert und verschwindet mit dem nächsten oder beim Schließen des Spiels.
- Es bringt weder Rang noch Beute und geht nicht in Online-Lobbys, wie alle eigenen Bosse.
- `QuickItems` merkt sich, welche Gegenstände die Helden mitnehmen: die des Spiels, eigene fertige und aktivierte aus der Kartenbibliothek. Ohne Auswahl gelten die Gegenstände des Rangs. `FightRequest.Items` gibt sie an den Kampf weiter. Mit gedruckten Karten lehnt die App die anderen beim Scannen ab (`GameSetup.LockedItems`).

## Der Monster-Baukasten

Wer kein Bild hochladen will, baut im Reiter „Allgemein“ unter „Bild“ ein Monster oder würfelt eins. Jeder Zustand kann sein eigenes haben. Zufällige Bosse bekommen eins, das zu Namen und Thema passt.

- **Teile:** 184 Vektorzeichnungen aus `Tools/BossArt/monsters`, als eingefärbte Dreiecke in `Assets/Resources/Monsters/parts.bytes`. Haut, zweite Farbe und Leuchtfarbe sind Rollen, die das Spiel einsetzt (`MonsterShape`).
- **Speichern:** Ein Monster ist ein Text von 33 Zeichen (`MonsterLook`), kein Bild. Hochladen kostet darum keinen Bildspeicher. Nummern von Teilen, Farben und Orten ändern sich nie, Neues kommt ans Ende.
- **Zeichnen:** `MonsterPainter` malt das Kampfbild, das breite Bild und die Figur ohne Hintergrund. Die Orte sind die Landschaften der Standardbosse.
- **Würfeln:** `MonsterMaker` kennt für jedes Wesen aus `BossGenerator` passende Teile und für jede Statusart passende Farben und Orte.

**Neues Teil:** eine Funktion mit `@part` in `heads.py`, `faces.py`, `bodies.py` oder `limbs.py`, danach `python3 build.py`. Mehr ist nicht nötig, der Baukasten zeigt es von selbst.

## Der Karten-Editor im Spiel

Menü, „Karten-Editor“: eigene Beutekarten (1 bis 10 Sterne) und Gegenstände anlegen, leer, aus einer Vorlage oder zufällig. Gegenstände liegen im Kampf im zweiten Reiter neben den Handkarten (`HandView`). Code: `Assets/Scripts/UI/Menu/CardEditor`.

- **Bausteine:** `CardBlocks` nennt jede Kartenwirkung mit Kennung und Satz, `CardWords` schreibt daraus den Kartentext, `CardCheck` findet Fehler. Format, Eingaben, Bildzuschnitt und Rückgängig (`EditorDraft`) teilt er sich mit dem Boss-Editor.
- **Speichern** (`Game/Cards`): `CardStore` legt jede Karte als Datei auf dem Gerät ab. `CardPictures` zeigt das hochgeladene Bild oder eine Zeichnung des Spiels.
- **Zufall:** `CardGenerator` verteilt Punkte auf zwei Wirkungen, mehr Sterne geben mehr Punkte.
- **Spielen:** im Probekampf (`FightRequest.TestCard`). Eine Beutekarte liegt dort gleich auf der Hand des ersten Helden, ein Gegenstand auf dem Tisch. In echten Kämpfen gibt es eigene Karten innerhalb einer Kampagne und gedruckt, sobald sie in der Kartenbibliothek aktiviert sind (siehe unten).
- **Ausdrucken:** `CardPrinter` zeichnet die Karte groß auf einer unsichtbaren Fläche, `CardPdf` schreibt daraus ein Blatt A4 mit Vorder- und Rückseite zum Falten (63 × 88 mm). Der QR-Code (`CustomCard.Code`, auch `qrId`) entsteht aus der Kennung der Karte und ist so lang wie die der gedruckten Karten. Rückseite: `Tools/BossArt/print_back.py`.

Eine neue Kartenwirkung braucht eine Zeile in `CardBlocks`; ein Test meldet, was fehlt.

## Die Kartenbibliothek im Spiel

Menü, „Kartenbibliothek“: ein Reiter mit allen Karten des Spiels, einer mit den hochgeladenen Karten der Spieler. Ein Tipp aktiviert eine Karte oder schaltet sie aus. Code: `CardLibraryScreen`, `Game/Cards/CardCollection`.

- **Besitz:** Am Anfang sind alle offiziellen Karten aktiviert und keine von Spielern. `CardCollection` merkt sich die ausgeschalteten Karten und legt aktivierte Karten von Spielern als Datei auf dem Gerät ab, damit ein Kampf keinen Server braucht.
- **Kampf:** `GameManager` gibt dem Kampf nur die aktivierten Karten (`GameSetup.Cards`). Wer eine ausgeschaltete zeigt, liest ihren Namen und dass sie nicht aktiviert ist. Das gilt auch in Kampagnen. Virtuelle Karten und Online-Kämpfe ändern sich nicht.
- **Hochladen:** in der Werkstatt unter „Meine Karten“ (`CardUploader`). Der Server vergibt jeden QR-Code nur einmal, auch an Karten in Kampagnen (`community.card_codes`). Ist ein Code vergeben, bekommt die Karte beim Hochladen von selbst einen neuen, und das Spiel sagt es.
- **PDF:** „PDF erstellen“, Karten beider Reiter antippen, herunterladen. Vier Karten passen auf ein Blatt (`CardPrinter.PrintSheets`).

## Der Kampagnen-Editor im Spiel

Menü, Werkstatt, „Kampagnen“: ein gerader Weg aus Etappen. Jede Etappe hat eine Story vor dem Kampf und nach dem Sieg, ein Monster und eine Truhe. Code: `Assets/Scripts/Game/Campaigns`, `Assets/Scripts/UI/Menu/Campaigns`.

- **Inhalt:** `CampaignPlan` ist die gespeicherte Form. Monster und Karten stehen darin nur mit ihrer Kennung, `CampaignContent` sucht sie bei den eigenen, denen des Spiels oder im Paket einer fremden Kampagne. Ändert man ein Monster im Monster-Editor, ändert es sich auch in der Kampagne.
- **Spielstand:** `CampaignProgress` hält je Gruppe und Kampagne Rang, Beute, Decks und besiegte Etappen fest. Der normale Rang und die normalen Decks ändern sich nie. `CampaignRun` verbindet Plan, Helden und Spielstand, für den Menüablauf sorgt `MenuHUD.Campaigns.cs`.
- **Gegenstände:** Reiter „Gegenstände“ (`CampaignItemsPage`). Entweder kommen die des Spiels mit dem Rang, oder die Kampagne legt bei jedem fest, ab wann es ihn gibt (`CampaignPlan.choosesItems`). „Von Anfang an“ steht in `startItems`, „Nach Etappe N“ in der Truhe dieser Etappe. `CampaignContent.GetItems` rechnet aus, was die Helden gerade haben.
- **Prüfen:** `CampaignCheck` findet Lücken, `StageAnalysis` simuliert jede Etappe mit dem Rang, der Beute und den Gegenständen, die Helden dort haben.
- **Zufall:** `CampaignInventor` erfindet eine ganze Kampagne mit Monstern und Beute.
- **Hochladen:** `CampaignBundle` packt Plan, eigene Monster, Karten und Bilder zusammen. Regeln und Grenzen des Servers stehen in `Tools/CommunityServer`.
- **Noch nicht dabei:** Kampagnen in der Online-Lobby und Wege, die sich verzweigen.

## Eine neue Idee einbauen

**Ohne Code:** `BossData` öffnen, Fähigkeit hinzufügen, Bausteine wählen. Der Inspector meldet fehlende Namen und leere Einträge.

**Mit Code**, wenn ein Baustein fehlt. Es ist immer eine neue Klasse und eine Zeile in `BossBlocks`. Im Inspector erscheint sie von selbst:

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
| 4 Der Steinriese | Steinling-Leiste, Reaktion auf Blitze, Steinschilde | Videos, Regeln von Manuel |
| 5 Der dreiköpfige Oger | Rundenzyklus, drei Köpfe | Videos |
| 6 Tentakoloss | Wechselnde Verteidiger, Bedrohen, Tinte | Videos |
| 7 Magmaros | Diener, Zahl der Angriffe | Videos |
| 8 Bombossa | Marke „Bombe“, Zündschnur | **Nachempfunden** |
| 9 Jelly | Teilen, Schleimkarten, „Verloren“ | **Nachempfunden** |
| 10 Madame Voodoo | Marke „Puppe“, Zufall | **Nachempfunden** |

Zu Boss 8 bis 10 sind nur die neuen Regeln bekannt (Tickende Bombe, Teilen und Schleimkarten, Voodoopuppe), nicht die einzelnen Fähigkeiten. Alle Zahlen sind Richtwerte für zwei Helden. Texte und Namen der Angriffe sind eigene.

## Bewusst offen

- Das Gift auf dem Boss sinkt im Original nach jeder Statusphase. Um wie viel, ist unbekannt, deshalb bleibt es konstant. Ausnahme ist der Steinriese: Seine Giftresistenz senkt es um 1 pro Runde.
- „Tickende Bombe“ und „Voodoopuppe“ sind keine scanbaren Karten im Projekt. Die App merkt sich nur, vor wem sie liegen.

## Tests

`BossBuildingBlockTests` prüft die Bausteine einzeln. `StandardBossTests` prüft die Daten jedes Bosses und spielt gegen jeden viele Kämpfe mit zufälligen Karten, mit 1 bis 7 Helden, auf allen Stufen und mit beiden Arten, die Helden zu zählen.
