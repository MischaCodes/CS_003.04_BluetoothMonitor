namespace BluetoothMonitor.Domain;

/// <summary>Die Erklärtexte des Infofensters (Menü „Info …“): was die angezeigten Werte bedeuten. Ohne Oberfläche, daher testbar.</summary>
public static class InfoTexts
{
    /// <summary>Name der App für die Titelzeile.</summary>
    public const string AppTitle = "BluetoothMonitor";

    /// <summary>Die Abschnitte in Anzeigereihenfolge: Überschrift und Text.</summary>
    public static readonly IReadOnlyList<(string Heading, string Text)> Sections =
    [
        ("Marke oben rechts",
            "„n VERBUNDEN“ (grün): so viele gekoppelte Geräte sind gerade verbunden. BEREIT: Bluetooth ist an, aber nichts verbunden. AUS: das Funkmodul ist ausgeschaltet. KEIN BT: der PC hat kein Bluetooth-Funkmodul."),
        ("Schalter",
            "Der kleine Schalter schaltet das Bluetooth-Funkmodul aus und wieder ein, wie in den Windows-Schnellaktionen. Er erscheint nur, wenn ein Funkmodul vorhanden ist."),
        ("Geräteliste",
            "Alle mit diesem PC gekoppelten Geräte, verbundene zuerst. ● heißt verbunden, ○ nicht verbunden. Gekoppelt bedeutet: der PC kennt das Gerät; verbunden bedeutet: es ist gerade eingeschaltet, in Reichweite und aktiv verbunden. Bei ausgeschaltetem Bluetooth sind alle Geräte getrennt."),
        ("Akku",
            "Rechts in der Zeile steht der Akkustand in Prozent, sofern das Gerät ihn an Windows meldet: grün ab 40 %, orange ab 20 %, darunter rot. Meldet das Gerät keinen Akku, bleibt die Anzeige leer; das sagt dann auch das Detailfenster."),
        ("Einzelheiten zum Gerät",
            "Ein Klick auf eine Zeile öffnet ein Fenster mit Status, Dauer der beobachteten Verbindung, Akku, Adresse, Klasse (z. B. Audio/Video – Kopfhörer), Protokoll und den von Windows eingerichteten Diensten. Ein zweiter Klick auf dasselbe Gerät schließt es."),
        ("Protokoll und Dienste",
            "Klassisch ist das ältere Bluetooth (BR/EDR) für Audio, Tastaturen und mehr; Low Energy (BLE) ist die stromsparende Variante für Mäuse, Sensoren und Uhren. Dienste sind die Fähigkeiten des Geräts, z. B. Audio-Wiedergabe (A2DP), Freisprechen (HFP), Fernbedienung (AVRCP) oder Eingabegerät (HID)."),
        ("Verbunden / Gekoppelt",
            "Die beiden Zahlen unten zählen die gerade verbundenen und alle gekoppelten Geräte."),
        ("Geräte in der Nähe",
            "Menü „Geräte in der Nähe …“: eine Funksuche nach allen Bluetooth-Geräten in Reichweite, auch fremden. Sie dauert sechs Sekunden und wiederholt sich alle zehn. Je Gerät stehen Name, Adresse, Art (BLE oder klassisch), „gekoppelt“ und die Empfangsstärke in dBm da: grün ab −60 dBm (nah), orange bis −75, darunter rot (weit weg). Geräte ohne Namen senden keinen."),
        ("Ereignisprotokoll",
            "Verbunden, Getrennt, Gekoppelt, Entkoppelt und Bluetooth ein/aus werden in der Datei ereignisse.log im Datenordner festgehalten. Die Anzeige aktualisiert sich alle fünf Sekunden.")
    ];
}
