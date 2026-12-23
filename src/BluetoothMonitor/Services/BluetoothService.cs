using BluetoothMonitor.Domain;
using BluetoothMonitor.Infrastructure;

namespace BluetoothMonitor.Services;

/// <summary>
/// Beobachtet Bluetooth: fragt alle fünf Sekunden die gekoppelten Geräte (mit Verbindung und Akku) und das Funkmodul ab,
/// protokolliert Änderungen und meldet den Stand per Ereignis.
/// </summary>
public sealed class BluetoothService : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private BtState? _last;
    private List<BtDevice>? _lastDevices;

    /// <summary>Seit wann ein Gerät als verbunden beobachtet wird (Adresse → Zeitpunkt).</summary>
    private readonly Dictionary<string, DateTime> _since = new();

    /// <summary>Neuer Stand; kommt aus einem Hintergrund-Thread.</summary>
    public event Action<BtState>? Updated;

    /// <summary>Startet die Beobachtung.</summary>
    public void Start() => _ = LoopAsync();

    private async Task LoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            await RefreshAsync();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), _stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Liest den Stand neu, protokolliert Änderungen und meldet ihn.</summary>
    private async Task RefreshAsync()
    {
        var radio = await Task.Run(BluetoothRadio.GetState);
        // Bei ausgeschaltetem Funkmodul meldet Windows alle Geräte als getrennt; die Liste bleibt trotzdem sichtbar.
        var devices = radio == null ? new List<BtDevice>() : await PairedDevices.ReadAsync();
        if (devices is null)
        {
            // Aussetzer: den letzten Stand der Geräte behalten.
            devices = _lastDevices ?? new List<BtDevice>();
        }
        _lastDevices = devices;
        // Zeitpunkt merken, ab dem ein Gerät verbunden ist; beim Trennen vergessen.
        foreach (var gone in _since.Keys.Where(a => !devices.Any(d => d.Address == a && d.Connected)).ToList())
        {
            _since.Remove(gone);
        }
        foreach (var d in devices.Where(d => d.Connected && !_since.ContainsKey(d.Address)))
        {
            _since[d.Address] = DateTime.Now;
        }
        var state = new BtState(radio, BtDisplay.Sort(devices.Select(d => d with { ConnectedSince = _since.TryGetValue(d.Address, out var t) ? t : null })));
        foreach (var line in BtDisplay.Changes(_last, state))
        {
            Storage.AppendLog(line);
        }
        _last = state;
        Updated?.Invoke(state);
    }

    /// <summary>Schaltet Bluetooth ein oder aus und aktualisiert danach sofort die Anzeige.</summary>
    /// <returns>Leer bei Erfolg, sonst die Fehlermeldung.</returns>
    public async Task<string> SetRadioAsync(bool on)
    {
        var error = await BluetoothRadio.SetAsync(on);
        await RefreshAsync();
        return error;
    }

    /// <summary>Beendet die Beobachtung.</summary>
    public void Dispose() => _stop.Cancel();
}
