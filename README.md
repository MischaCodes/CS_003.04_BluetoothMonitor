# BluetoothMonitor

Kleines Fenster (in der Größe von ClockNotes, FanMonitor und WLANMonitor) für **Bluetooth**: Es zeigt auf einen Blick, ob das
Funkmodul an ist, welche gekoppelten Geräte gerade verbunden sind und wie voll deren Akkus sind. Wie die Schwesterprojekte ist es
rahmenlos, halbtransparent und immer sichtbar.

## Was es kann

| Bereich | Inhalt |
|---|---|
| Marke | Oben rechts: „n VERBUNDEN“ (grün), „BEREIT“, „AUS“ oder „KEIN BT“ (kein Funkmodul) |
| Geräteliste | Alle gekoppelten Geräte (klassisch und Low Energy), verbundene zuerst (● verbunden, ○ nicht verbunden); rechts der Akkustand, falls das Gerät ihn meldet (grün ab 40 %, orange ab 20 %, darunter rot); Tooltip mit Art und Adresse |
| Geräte-Details | Ein Klick auf eine Zeile öffnet ein Fenster mit Einzelheiten: Status, seit wann die Verbindung beobachtet wird, Akku (oder „Vom Gerät nicht gemeldet“), Adresse, Klasse (z. B. Audio/Video – Kopfhörer), Protokoll (klassisch/Low Energy) und die von Windows eingerichteten Dienste (A2DP, AVRCP, HFP, HID …, aus den Geräteknoten gelesen). Status und Akku werden laufend aktualisiert; ein Klick auf ein anderes Gerät wechselt, derselbe Klick schließt das Fenster |
| Zählung | Karten „Verbunden“ und „Gekoppelt“ |
| Schalter | Kleiner Schalter neben der Marke für das Bluetooth-Funkmodul (wie in den Windows-Schnellaktionen), über `Windows.Devices.Radios`; Administratorrechte sind nicht nötig. Er erscheint nur, wenn ein Funkmodul vorhanden ist |
| Geräte in der Nähe | Rechtsklick → „Geräte in der Nähe …“ öffnet ein zweites Fenster: Funksuche (6 s, danach alle 10 s; „Neu suchen“ sofort) nach klassischen und BLE-Geräten, stärkstes Signal zuerst, Name, Adresse, Art (BLE/klassisch), „gekoppelt“ und Empfang in dBm (grün bis −60, orange bis −75, darunter rot). Esc, ✕ oder derselbe Menüeintrag schließen es |
| Ereignisprotokoll | `ereignisse.log` im Datenordner: Verbunden, Getrennt, Gekoppelt, Entkoppelt, Bluetooth ein/aus |
| Fenster | mit der Maus verschiebbar; „Immer sichtbar“ und Position werden gemerkt (Rechtsklick für das Menü) |

Das Programm fragt alle fünf Sekunden ab, braucht **keine Administratorrechte** und läuft nur einmal (ein zweiter Start holt das
Fenster nach vorn). Der Akkustand stammt aus den Geräteknoten: `DEVPKEY_Bluetooth_Battery` (`{104EA319-…-BBAA} 2`, Mäuse, Tastaturen, BLE-Geräte) und bei klassischen Headsets die gleichnamige Eigenschaft `{104EA319-…-BBE5} 2` am Knoten „Hands-Free AG“ (HFP, so beim G2). Windows legt sie nur an, wenn das Gerät den Akku meldet; ohne sie bleibt die Anzeige leer, so auch in Windows selbst.
Meldet Windows nicht rechtzeitig, bleibt der letzte Stand stehen (ein Aussetzer gilt nicht als „alles entkoppelt“).

## Aufbau

Schichtenmodell wie in den anderen Projekten:

* `Domain` – reine Logik ohne Windows-Zugriff (`BtDevice`, `BtState`, `BtDisplay`: Urteil, Sortierung, Akkustufen, Protokollzeilen).
* `Infrastructure` – `PairedDevices` (gekoppelte Geräte aus Windows), `BluetoothBattery` (Akkustand über den Konfigurationsmanager),
  `DeviceDetails` (Klasse, Protokolle, Dienste), `NearbyScanner` (Funksuche), `BluetoothRadio` (Bluetooth ein/aus), `Storage`, `SingleInstance`.
* `Services` – `BluetoothService`: Fünf-Sekunden-Takt, Protokoll, Schalten.
* `Presentation` – WPF-Fenster (`MainWindow`, `NearbyWindow`, `DeviceWindow`).

## Installieren

```powershell
.\install.ps1 -DesktopShortcut -Autostart -Start
```

Baut die Release-Version, installiert nach `%LOCALAPPDATA%\Programs\BluetoothMonitor` und legt Verknüpfungen an; `-Autostart` trägt
das Programm in den Run-Schlüssel des Benutzers ein. Fehlendes .NET 9 wird automatisch installiert (`-NoAutoInstall` schaltet das ab,
`-SelfContained` baut die Runtime ein). Entfernen: `.\install.ps1 -Uninstall [-RemoveData]`.

Daten: `%MWG_DATASPACE%\CS_003.04_BluetoothMonitor` (ohne die Variable `D:\Dataspace\CS_003.04_BluetoothMonitor`).

## Prüfen

* `dotnet test tests/BluetoothMonitor.Tests` – Tests der Domänenlogik.
* `BluetoothMonitor.exe --snapshot <datei.png> [--demo] [--nearby <datei.png>] [--device <datei.png>]` – speichert das Fenster als Bild und beendet sich (mit `--demo` mit Beispielwerten; `--nearby` und `--device` speichern zusätzlich die Fenster „Geräte in der Nähe“ und „Gerät“ mit Beispielwerten).
