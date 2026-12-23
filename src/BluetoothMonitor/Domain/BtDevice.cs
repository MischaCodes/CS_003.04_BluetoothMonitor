namespace BluetoothMonitor.Domain;

/// <summary>Ein gekoppeltes Bluetooth-Gerät mit Verbindungszustand und (falls gemeldet) Akkustand.</summary>
/// <param name="Address">Bluetooth-Adresse „AA:BB:CC:DD:EE:FF“.</param>
/// <param name="Name">Name des Geräts; leer, wenn Windows keinen kennt.</param>
/// <param name="Connected">Wahr, wenn das Gerät gerade verbunden ist.</param>
/// <param name="Battery">Akkustand in Prozent; null, wenn das Gerät keinen meldet.</param>
/// <param name="Kind">Art des Geräts („Audio“, „Eingabe“ …) oder leer.</param>
/// <param name="ConnectedSince">Seit wann das Programm das Gerät als verbunden beobachtet; null, wenn nicht verbunden.</param>
public sealed record BtDevice(string Address, string Name, bool Connected, int? Battery, string Kind, DateTime? ConnectedSince = null);

/// <summary>Zusatzangaben zu einem Gerät, die erst beim Öffnen der Details gelesen werden.</summary>
/// <param name="Protocols">„Klassisch“, „Low Energy“ oder beides.</param>
/// <param name="Class">Geräteklasse mit Unterart, z. B. „Audio/Video – Kopfhörer“; leer, wenn unbekannt.</param>
/// <param name="Services">Namen der Dienste (Profile), die Windows für das Gerät eingerichtet hat.</param>
public sealed record BtDetails(string Protocols, string Class, IReadOnlyList<string> Services)
{
    /// <summary>Platzhalter, solange die Angaben noch geladen werden oder nicht lesbar waren.</summary>
    public static BtDetails None { get; } = new("", "", Array.Empty<string>());
}

/// <summary>Ein Gerät aus der Funksuche (gekoppelt oder fremd).</summary>
/// <param name="Address">Bluetooth-Adresse.</param>
/// <param name="Name">Name; leer, wenn das Gerät keinen sendet.</param>
/// <param name="Paired">Wahr, wenn mit diesem PC gekoppelt.</param>
/// <param name="SignalDbm">Empfangsstärke in dBm; null, wenn unbekannt.</param>
/// <param name="LowEnergy">Wahr bei Bluetooth Low Energy (BLE), falsch bei klassischem Bluetooth.</param>
public sealed record NearbyDevice(string Address, string Name, bool Paired, int? SignalDbm, bool LowEnergy);

/// <summary>Gesamtstand für die Anzeige.</summary>
/// <param name="RadioOn">Zustand des Funkmoduls: wahr = ein, falsch = aus, null = kein Bluetooth vorhanden.</param>
/// <param name="Devices">Gekoppelte Geräte.</param>
public sealed record BtState(bool? RadioOn, IReadOnlyList<BtDevice> Devices)
{
    /// <summary>Stand vor der ersten Messung.</summary>
    public static BtState Empty { get; } = new(null, Array.Empty<BtDevice>());
}
