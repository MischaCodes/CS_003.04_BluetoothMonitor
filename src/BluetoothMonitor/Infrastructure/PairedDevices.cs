using System.Runtime.InteropServices;
using BluetoothMonitor.Domain;
using Windows.Devices.Enumeration;
using WinBt = Windows.Devices.Bluetooth;

namespace BluetoothMonitor.Infrastructure;

/// <summary>Liest die gekoppelten Bluetooth-Geräte (klassisch und Low Energy) mit Verbindungszustand und Akkustand aus Windows.</summary>
public static class PairedDevices
{
    /// <summary>Längstens so lange darf das Lesen dauern; danach gilt der Durchlauf als Aussetzer (null).</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    /// <summary>Liest die Geräte; null, wenn Windows nicht rechtzeitig antwortet (damit ein Aussetzer nicht als „alles entkoppelt“ gilt).</summary>
    public static async Task<List<BtDevice>?> ReadAsync()
    {
        try
        {
            var work = ReadCoreAsync();
            return await Task.WhenAny(work, Task.Delay(Timeout)) == work ? await work : null;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static async Task<List<BtDevice>> ReadCoreAsync()
    {
        var found = new Dictionary<string, BtDevice>();

        foreach (var info in await DeviceInformation.FindAllAsync(WinBt.BluetoothDevice.GetDeviceSelectorFromPairingState(true)))
        {
            using var d = await WinBt.BluetoothDevice.FromIdAsync(info.Id);
            if (d is not null)
            {
                var address = Format(d.BluetoothAddress);
                found[address] = new BtDevice(address, CleanName(d.Name, address),
                    d.ConnectionStatus == WinBt.BluetoothConnectionStatus.Connected, null, KindOf((int)d.ClassOfDevice.MajorClass));
            }
        }
        foreach (var info in await DeviceInformation.FindAllAsync(WinBt.BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)))
        {
            using var d = await WinBt.BluetoothLEDevice.FromIdAsync(info.Id);
            if (d is not null)
            {
                var address = Format(d.BluetoothAddress);
                var connected = d.ConnectionStatus == WinBt.BluetoothConnectionStatus.Connected;
                // Ein Gerät kann klassisch und als Low Energy auftauchen: dann gilt es als verbunden, wenn eines von beiden verbunden ist.
                if (found.TryGetValue(address, out var existing))
                {
                    found[address] = existing with { Connected = existing.Connected || connected };
                }
                else
                {
                    found[address] = new BtDevice(address, CleanName(d.Name, address), connected, null, "");
                }
            }
        }
        // Akkustand nachtragen (nur bei verbundenen Geräten sinnvoll, Windows merkt sich aber den letzten Wert).
        return found.Values.Select(d => d with { Battery = BluetoothBattery.Read(d.Address) }).ToList();
    }

    /// <summary>Adresse als „AA:BB:CC:DD:EE:FF“.</summary>
    public static string Format(ulong address) =>
        string.Join(":", Enumerable.Range(0, 6).Select(i => ((address >> (8 * (5 - i))) & 0xFF).ToString("X2")));

    private static string CleanName(string? name, string address) =>
        string.IsNullOrWhiteSpace(name) || string.Equals(name, address, StringComparison.OrdinalIgnoreCase) ? "" : name;

    /// <summary>Art des Geräts aus der Hauptklasse (Bluetooth Class of Device).</summary>
    public static string KindOf(int majorClass) => majorClass switch
    {
        1 => "Computer",
        2 => "Telefon",
        3 => "Netzwerk",
        4 => "Audio",
        5 => "Eingabe",
        6 => "Bildgerät",
        7 => "Wearable",
        8 => "Spielzeug",
        9 => "Gesundheit",
        _ => ""
    };
}
