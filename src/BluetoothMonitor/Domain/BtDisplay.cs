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

    /// <summary>Name eines Bluetooth-Dienstes (Profils) nach seiner 16-Bit-Nummer; leer, wenn unbekannt oder uninteressant.</summary>
    public static string ProfileName(ushort id) => id switch
    {
        0x1101 => "Serieller Anschluss",
        0x1108 => "Headset",
        0x110A => "Audio-Quelle (A2DP)",
        0x110B => "Audio-Wiedergabe (A2DP)",
        0x110C => "Fernbedienung (AVRCP Ziel)",
        0x110E => "Fernbedienung (AVRCP)",
        0x1112 => "Headset-Gegenstelle",
        0x111E => "Freisprechen (HFP)",
        0x111F => "Freisprech-Gegenstelle",
        0x1124 => "Eingabegerät (HID)",
        0x1200 => "Geräteinformation",
        0x1800 => "Allgemeiner Zugriff (GATT)",
        0x1801 => "Allgemeines Attribut",
        0x180A => "Geräteinformation",
        0x180F => "Akku-Dienst",
        0x1812 => "Eingabegerät (HID über GATT)",
        _ => ""
    };

    /// <summary>Dienstnamen aus den Geräte-Instanzkennungen, die eine Dienstnummer wie {0000110B-0000-1000-8000-00805F9B34FB} enthalten.</summary>
    public static IReadOnlyList<string> ServicesFrom(IEnumerable<string> instanceIds)
    {
        var names = new List<string>();
        foreach (var id in instanceIds)
        {
            var m = System.Text.RegularExpressions.Regex.Match(id, @"\{0000([0-9A-Fa-f]{4})-0000-1000-8000-00805F9B34FB\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success && ProfileName(Convert.ToUInt16(m.Groups[1].Value, 16)) is { Length: > 0 } name && !names.Contains(name))
            {
                names.Add(name);
            }
        }
        return names;
    }

    /// <summary>Klasse eines klassischen Geräts aus Haupt- und Unterklasse (Bluetooth „Class of Device“); die Unterart nur für Audio/Video.</summary>
    public static string ClassText(int major, int minor)
    {
        var kind = major switch
        {
            1 => "Computer", 2 => "Telefon", 3 => "Netzwerk", 4 => "Audio/Video", 5 => "Eingabegerät",
            6 => "Bildgerät", 7 => "Wearable", 8 => "Spielzeug", 9 => "Gesundheit", _ => ""
        };
        if (major == 4)
        {
            var sub = minor switch
            {
                1 => "Headset", 2 => "Freisprecheinrichtung", 4 => "Mikrofon", 5 => "Lautsprecher", 6 => "Kopfhörer",
                7 => "Tragbares Audiogerät", 8 => "Autoradio", 9 => "Set-Top-Box", 10 => "HiFi-Anlage", 12 => "Kamera",
                14 => "Bildschirm", 15 => "Bildschirm mit Lautsprecher", 16 => "Videokonferenz", _ => ""
            };
            return sub.Length > 0 ? $"{kind} – {sub}" : kind;
        }
        return kind;
    }

    /// <summary>Dauer als kurzer Text: „wenige Sekunden“, „12 min“, „2 h 05 min“.</summary>
    public static string Duration(TimeSpan span) => span.TotalSeconds < 60 ? "wenige Sekunden"
        : span.TotalMinutes < 60 ? $"{(int)span.TotalMinutes} min"
        : $"{(int)span.TotalHours} h {span.Minutes:00} min";
}
