namespace BluetoothMonitor.Domain;

/// <summary>Texte, Sortierung und Bewertung für die Anzeige – ohne Oberfläche, daher testbar.</summary>
public static class BtDisplay
{
    /// <summary>Bewertung für die Einfärbung.</summary>
    public enum Level { Unknown, Good, Warn, Bad }

    /// <summary>Akku ab 40 % gut, ab 20 % grenzwertig, darunter schwach.</summary>
    public static Level BatteryLevel(int? percent) => percent switch
    {
        null => Level.Unknown,
        >= 40 => Level.Good,
        >= 20 => Level.Warn,
        _ => Level.Bad
    };

    /// <summary>Akkustand als Text („85 %“) oder leer.</summary>
    public static string Battery(int? percent) => percent is { } p ? $"{p} %" : "";

    /// <summary>Anzeigename eines Geräts; ohne Namen die Adresse.</summary>
    public static string Name(BtDevice d) => d.Name.Length > 0 ? d.Name : d.Address;

    /// <summary>Verbundene Geräte zuerst, dann nach Name.</summary>
    public static IReadOnlyList<BtDevice> Sort(IEnumerable<BtDevice> devices) =>
        devices.OrderByDescending(d => d.Connected).ThenBy(Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Kurzes Urteil für die Marke oben rechts: „AUS“, „KEIN BT“, „n VERBUNDEN“ oder „BEREIT“.</summary>
    public static string Verdict(BtState state)
    {
        if (state.RadioOn is null)
        {
            return "KEIN BT";
        }
        if (state.RadioOn == false)
        {
            return "AUS";
        }
        var connected = state.Devices.Count(d => d.Connected);
        return connected > 0 ? $"{connected} VERBUNDEN" : "BEREIT";
    }

    /// <summary>Überschrift der Hauptkarte.</summary>
    public static string Title(BtState state) => state.RadioOn switch
    {
        null => "Kein Bluetooth",
        false => "Bluetooth aus",
        _ => state.Devices.Count == 0 ? "Keine gekoppelten Geräte" : "Gekoppelte Geräte"
    };

    /// <summary>Empfangsstärke einer Funksuche als Text („−62 dBm“) oder „–“.</summary>
    public static string Signal(int? dbm) => dbm is { } v ? $"{v} dBm".Replace("-", "\u2212") : "–";

    /// <summary>Bewertung der Empfangsstärke einer Funksuche: ab −60 dBm gut, ab −75 dBm grenzwertig.</summary>
    public static Level SignalLevel(int? dbm) => dbm switch
    {
        null => Level.Unknown,
        >= -60 => Level.Good,
        >= -75 => Level.Warn,
        _ => Level.Bad
    };

    /// <summary>Zeile für das Ereignisprotokoll bei Änderungen zwischen zwei Ständen; null, wenn nichts Neues.</summary>
    public static IReadOnlyList<string> Changes(BtState? before, BtState after)
    {
        var lines = new List<string>();
        if (before is null)
        {
            return lines;
        }
        if (before.RadioOn != after.RadioOn)
        {
            lines.Add(after.RadioOn switch { true => "Bluetooth eingeschaltet", false => "Bluetooth ausgeschaltet", _ => "Kein Bluetooth-Funkmodul" });
        }
        // Verbindungswechsel nur für Geräte, die in beiden Ständen vorkommen, und Kopplungen/Entkopplungen.
        var old = before.Devices.ToDictionary(d => d.Address);
        foreach (var d in after.Devices)
        {
            if (!old.TryGetValue(d.Address, out var o))
            {
                if (before.Devices.Count > 0 || before.RadioOn == after.RadioOn)
                {
                    lines.Add($"Gekoppelt: {Name(d)}");
                }
            }
            else if (o.Connected != d.Connected)
            {
                lines.Add($"{(d.Connected ? "Verbunden" : "Getrennt")}: {Name(d)}");
            }
        }
        // Entkoppelt nur melden, wenn das Funkmodul an blieb (sonst liefert Windows evtl. leere Listen).
        if (before.RadioOn == true && after.RadioOn == true)
        {
            var now = after.Devices.Select(d => d.Address).ToHashSet();
            lines.AddRange(before.Devices.Where(d => !now.Contains(d.Address)).Select(d => $"Entkoppelt: {Name(d)}"));
        }
        return lines;
    }
}
