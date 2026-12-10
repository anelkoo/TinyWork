# Plan: nächste Features

Reihenfolge = Vorschlag. Jeder Punkt endet spielbar, mit Self-Test, Changelog-Eintrag und Push.

## Schon erledigt

- **Markieren mit Linksklick:** Ohne Gebäude in der Hand mit gedrückter linker Maustaste ziehen markiert einen Bereich. Strg+C kopiert ihn. Ein einfacher Klick öffnet weiter Gebäude oder baut Erz von Hand ab. Esc oder Rechtsklick hebt die Markierung auf. Punkt 4 baut auf dieser Markierung auf.

## 1. Entnahme-Kiste (erledigt: "Supply Box")

- Neues Gebäude `storage_box` (1x1, Meilenstein 2). Klick wählt ein Item, wie beim Inserter-Filter.
- Sie füllt sich aus dem zentralen Lager bis zu einem Stapel (z. B. 50). Ein Inserter holt dort ab wie aus einer Kiste.
- Code: `Entities.cs` (neue Klasse, abgeleitet von `Chest`), `Defs.cs` (Kosten, Freischaltung), `World.AddStorage` für die Entnahme, Item-Picker wie beim Inserter wiederverwenden.
- Die Auto-sell-Reserve gilt auch hier: Die Kiste nimmt nichts unter der Reserve.
- Test: Die Kiste füllt sich, der Inserter holt ab, das Lager sinkt.

## 2. Aufträge am Hub (ca. 2–3 h)

- Neuer Hub-Tab "Orders" mit 3 Aufträgen, z. B. "50 Uhren in 10 Min". Lieferung in den Hub zählt.
- Belohnung in Münzen, etwa doppelter Verkaufswert. Ein abgelaufener Auftrag wird einfach ersetzt, es gibt keine Strafe.
- Nur Items, die die Fabrik schon herstellen kann (wie beim Gamble-Ziel). Aufträge werden mitgespeichert.
- Code: `World.cs` (Liste, Zählung beim Liefern), `Hud.cs` (Tab), `Persist.cs`.

## 3. Geister-Bau (ca. 2–3 h)

- Fehlt Material, entsteht ein Geist statt einer Fehlermeldung. Das gilt beim Bauen, beim Einfügen und für Blaupausen.
- Jede Sekunde baut ein Geist sich selbst, sobald das Lager reicht, die ältesten zuerst.
- Rechtsklick entfernt einen Geist. Undo nimmt ihn mit zurück.
- Code: `World.Place`/`Paste` (Geist statt `null`), eigene Geister-Liste im Save, durchscheinend in `WorldView` zeichnen.
- Offen: ob Geister auch ohne Freischaltung erlaubt sind (Vorschlag: nein).

## 4. Raten-Anzeige (ca. 1 h)

- Ist ein Bereich markiert, zeigt eine Karte, was dort pro Minute gemacht und verbraucht wird.
- Gerechnet aus den Rezepten der Maschinen im Bereich (Sollwert, nicht gemessen), also ohne neue Messung in der Simulation.
- Code: `HoverInfo.cs` oder eine kleine Karte in `Hud.cs`, Daten aus `Defs` Rezepten.

## 5. Zahlen-Anzeige (ca. 30 Min)

- Logik-Teil "Number Display": zeigt die Signalstärke 0–15 vom Draht dahinter als Ziffer.
- Code: wie die Signal Lamp, nur andere Zeichnung.

## 6. Timer (ca. 30 Min)

- Logik-Teil, der alle N Sekunden einen kurzen Puls sendet. Klick stellt N ein (1, 2, 5, 10, 30, 60).
- Code: wie der Button-Puls plus ein Zähler.

## 7. Kartenansicht (ca. 1–2 h)

- Taste M: herausgezoomte Übersicht mit einem Pixel pro Kachel. Gebäude zeigen ihre Farbe, Erze ihre Erzfarbe.
- Klick auf die Karte springt mit der Kamera dorthin.
- Code: ein Bild aus `W.Grid` bauen, nur beim Öffnen neu, damit es billig bleibt.

## 8. Prestige (ca. 3–4 h, Geschmackssache)

- Nach Meilenstein 6: neu anfangen gegen dauerhafte "Sterne". Jeder Stern gibt z. B. +5 % auf alle Verkäufe.
- Offen: was bleibt (Blaupausen ja, Kosmetik ja, Upgrades nein?).

## 9. Deko (ca. 2 h)

- Wege, Blumen, Bäume und Laternen im Münz-Shop. Sie stehen auf Kacheln, tun nichts und sind frei entfernbar.
- Code: eine Gruppe von Gebäuden ohne Logik, gezeichnet in `Sprites`.

## 10. Erfolge (ca. 2 h)

- Etwa 20 Erfolge wie "1000 Gänge gebaut", "ersten Sky Beacon verkauft" oder "Uhr aus Logik gebaut".
- Liste im Stats-Fenster (P), dazu eine Meldung beim Freischalten.
- Code: Prüfungen an vorhandenen Zählern (`Session`, `Made`), gespeichert pro Spielstand.

## Kleinkram, der dabei auffiel

- Mit Entf einen markierten Bereich abreißen (passt zur neuen Markierung, ca. 15 Min).
- Der UI-Test (`--uitest`) braucht einen vorbereiteten Spielstand über `--data` und bricht ohne ihn ab. Am besten immer mit `--data <Kopie>` laufen lassen, sonst schreibt er in den echten Spielstand.
