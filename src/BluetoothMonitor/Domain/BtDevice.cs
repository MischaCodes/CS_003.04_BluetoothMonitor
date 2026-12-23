namespace BluetoothMonitor.Domain;

/// <summary>Ein gekoppeltes Bluetooth-Gerät mit Verbindungszustand und (falls gemeldet) Akkustand.</summary>
/// <param name="Address">Bluetooth-Adresse „AA:BB:CC:DD:EE:FF“.</param>
/// <param name="Name">Name des Geräts; leer, wenn Windows keinen kennt.</param>
/// <param name="Connected">Wahr, wenn das Gerät gerade verbunden ist.</param>
/// <param name="Battery">Akkustand in Prozent; null, wenn das Gerät keinen meldet.</param>
/// <param name="Kind">Art des Geräts („Kopfhörer“, „Maus“ …) oder leer.</param>
public sealed record BtDevice(string Address, string Name, bool Connected, int? Battery, string Kind);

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
