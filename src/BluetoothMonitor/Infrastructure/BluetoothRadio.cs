using Windows.Devices.Radios;

namespace BluetoothMonitor.Infrastructure;

/// <summary>Schaltet das Bluetooth-Funkmodul des PCs ein und aus (wie der Bluetooth-Schalter in den Windows-Schnellaktionen).</summary>
public static class BluetoothRadio
{
    /// <summary>Zustand des Funkmoduls: wahr = ein, falsch = aus, null = kein Funkmodul oder nicht lesbar.</summary>
    public static bool? GetState()
    {
        try
        {
            var radio = Task.Run(FindAsync).GetAwaiter().GetResult();
            return radio is null ? null : radio.State == RadioState.On;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Schaltet das Funkmodul ein oder aus.</summary>
    /// <returns>Leer bei Erfolg, sonst eine kurze Fehlermeldung.</returns>
    public static async Task<string> SetAsync(bool on)
    {
        try
        {
            var radio = await Task.Run(FindAsync);
            if (radio is null)
            {
                return "Kein Bluetooth-Funkmodul gefunden.";
            }
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed)
            {
                return "Windows erlaubt das Schalten von Bluetooth nicht.";
            }
            var result = await radio.SetStateAsync(on ? RadioState.On : RadioState.Off);
            return result == RadioAccessStatus.Allowed ? "" : "Windows hat das Schalten abgelehnt.";
        }
        catch (Exception ex)
        {
            return $"Schalten nicht möglich: {ex.Message}";
        }
    }

    private static async Task<Radio?> FindAsync() =>
        (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
}
