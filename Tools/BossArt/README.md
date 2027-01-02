# Bossbilder

Alle Bilder sind selbst gezeichnet (Python erzeugt SVG, Chromium macht daraus PNG). Sie erinnern an die Originale, enthalten aber keine Originalgrafik.

- `python3 build.py` baut alle Bosse, `python3 build.py dragon` nur einen.
- `python3 shield.py` baut die Teile des Schilds (Kopf, Riss, Scherben, Leuchten).
- `python3 attack.py` baut Pfeil, Schwert, Hiebspur, Magiegeschoss, Plus und Einschlag.
- `python3 symbols.py` baut die fünf Boss-Symbole der Regelkarte (Angriff, Lebensschwelle, Reaktion, Zeit, Schild).
- `python3 cards.py` baut die Bilder aller Karten nach `Assets/UI/Cards`, `python3 cards.py loot-` nur die Beute. Die Motive stehen in `card_figures.py`, ihre Pinsel in `card_shapes.py`. Rahmen, Name, Symbole und Text setzt die App selbst (`CardView`).
- `python3 effects.py` baut die Symbole der Kartenwirkungen und die Kartenrückseite.
- `python3 editor_icons.py` baut die weißen Symbole des Boss-Editors.
- `python3 community_card.py` baut das Menübild „Alle Bosse“.
- `python3 menu_cards.py` baut die Menübilder „Zufälliges Monster“, „Die zehn Bosse“ und die Skizze des Monster-Editors (braucht die Pakete des Monster-Baukastens).
- `python3 card_editor_card.py` baut das Menübild des Karten-Editors.
- `python3 library_card.py` baut das Menübild der Kartenbibliothek.
- `python3 print_back.py` baut die Rückseite gedruckter Karten als JPEG nach `Assets/Resources/Print`.
- `python3 victory.py` baut Truhe, Strahlen, Konfettikanone und das Symbol der Handkarten.
- `python3 monsters/build.py` baut die Körperteile des Monster-Baukastens, `python3 monsters/build.py sheet` Übersichten und `python3 monsters/compose.py 5` eine Seite zufälliger Monster nach `/tmp/monsters`. Zusätzlich nötig: `pip install pyclipper mapbox_earcut numpy svgelements`. Die Nummern in `monsters/numbers.json` stehen in gespeicherten Monstern und dürfen sich nie ändern.
- Figuren stehen in `bosses.py`, Landschaften in `scenes.py`, Pinsel in `shapes.py`.
- Die SVG-Dateien liegen in `svg/`, die PNG-Dateien landen in `Assets/UI/Art`.

Nötig sind Python 3, Node.js und Playwright mit Chromium.
