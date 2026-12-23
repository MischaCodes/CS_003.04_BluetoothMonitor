using BluetoothMonitor.Domain;
using Windows.Devices.Enumeration;

namespace BluetoothMonitor.Infrastructure;

/// <summary>Funksuche nach Bluetooth-Geräten in Reichweite (klassisch und Low Energy).</summary>
public static class NearbyScanner
{
    private const string ClassicProtocol = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    private const string LowEnergyProtocol = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";
    private const string KeyAddress = "System.Devices.Aep.DeviceAddress";
    private const string KeyPaired = "System.Devices.Aep.IsPaired";
    private const string KeySignal = "System.Devices.Aep.SignalStrength";

    private static readonly string[] Properties = [KeyAddress, KeyPaired, KeySignal];

    private static readonly string Filter =
        $"(System.Devices.Aep.ProtocolId:=\"{ClassicProtocol}\" OR System.Devices.Aep.ProtocolId:=\"{LowEnergyProtocol}\")";

    /// <summary>Sucht die angegebene Zeit lang und liefert die Geräte, stärkstes Signal zuerst. Ohne Bluetooth: leere Liste.</summary>
    public static async Task<List<NearbyDevice>> ScanAsync(TimeSpan duration, CancellationToken token)
    {
        var found = new Dictionary<string, (string Name, Dictionary<string, object?> Props)>();
        var gate = new object();
        var watcher = DeviceInformation.CreateWatcher(Filter, Properties, DeviceInformationKind.AssociationEndpoint);
        watcher.Added += (_, info) =>
        {
            lock (gate)
            {
                found[info.Id] = (info.Name, info.Properties.ToDictionary(p => p.Key, p => (object?)p.Value));
            }
        };
        watcher.Updated += (_, update) =>
        {
            lock (gate)
            {
                if (found.TryGetValue(update.Id, out var entry))
                {
                    foreach (var p in update.Properties)
                    {
                        entry.Props[p.Key] = p.Value;
                    }
                }
            }
        };
        try
        {
            watcher.Start();
            await Task.Delay(duration, token);
        }
        catch (OperationCanceledException)
        {
            // Abbruch: mit dem bisher Gefundenen weitermachen.
        }
        catch (Exception)
        {
            return new List<NearbyDevice>();
        }
        finally
        {
            try { watcher.Stop(); } catch (Exception) { /* schon gestoppt */ }
        }

        lock (gate)
        {
            var result = new List<NearbyDevice>();
            foreach (var (id, entry) in found)
            {
                entry.Props.TryGetValue(KeyAddress, out var address);
                entry.Props.TryGetValue(KeyPaired, out var paired);
                entry.Props.TryGetValue(KeySignal, out var signal);
                var addr = (address as string ?? "").ToUpperInvariant();
                if (addr.Length == 0)
                {
                    continue;
                }
                // Adressen können als „aa:bb:…“ oder ohne Trenner kommen; hier vereinheitlicht.
                var plain = addr.Replace(":", "");
                addr = plain.Length == 12 ? string.Join(":", Enumerable.Range(0, 6).Select(i => plain.Substring(i * 2, 2))) : addr;
                var name = string.Equals(entry.Name, addr, StringComparison.OrdinalIgnoreCase) ? "" : entry.Name;
                result.Add(new NearbyDevice(addr, name, paired is true, signal is int s ? s : null, id.Contains("BluetoothLE", StringComparison.OrdinalIgnoreCase)));
            }
            // Dasselbe Gerät kann klassisch und als BLE gemeldet werden: je Adresse das stärkste Signal behalten.
            return result.GroupBy(d => d.Address)
                .Select(g => g.OrderByDescending(d => d.SignalDbm ?? int.MinValue).First() with { Paired = g.Any(d => d.Paired) })
                .OrderByDescending(d => d.SignalDbm ?? int.MinValue).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
