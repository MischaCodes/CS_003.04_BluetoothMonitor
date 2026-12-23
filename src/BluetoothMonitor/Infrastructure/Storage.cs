using System.Globalization;
using System.IO;

namespace BluetoothMonitor.Infrastructure;

/// <summary>
/// Ablage der Programmdaten (Fensterposition, Ereignisprotokoll). Die Daten liegen – wie bei den anderen Projekten –
/// getrennt vom Programm im Datenordner unter MWG_DATASPACE.
/// </summary>
public static class Storage
{
    /// <summary>Name des Projektordners im Datenbereich.</summary>
    private const string ProjectName = "CS_003.04_BluetoothMonitor";

    /// <summary>Schützt die Protokolldatei vor gleichzeitigem Schreiben aus mehreren Threads.</summary>
    private static readonly object LogLock = new();

    /// <summary>
    /// Datenordner: %MWG_DATASPACE%\CS_003.04_BluetoothMonitor.
    /// Ist die Umgebungsvariable nicht gesetzt, wird D:\Dataspace verwendet.
    /// </summary>
    public static string DataDir
    {
        get
        {
            var root = Environment.GetEnvironmentVariable("MWG_DATASPACE");
            if (string.IsNullOrWhiteSpace(root))
            {
                root = @"D:\Dataspace";
            }
            return Path.Combine(root, ProjectName);
        }
    }

    /// <summary>Pfad der Protokolldatei mit den Verbindungsereignissen (Verbunden, Getrennt, Roaming).</summary>
    public static string LogFile => Path.Combine(DataDir, "ereignisse.log");

    /// <summary>Datei mit Position und „Immer sichtbar“-Einstellung des Fensters („links oben immer-sichtbar“).</summary>
    private static string WindowFile => Path.Combine(DataDir, "fenster.txt");

    /// <summary>Liest Position und „Immer sichtbar“ des Fensters; null, wenn nichts gespeichert oder unlesbar ist.</summary>
    public static (double Left, double Top, bool Topmost)? LoadWindow()
    {
        try
        {
            var parts = File.ReadAllText(WindowFile).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 3
                && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var left)
                && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var top)
                && bool.TryParse(parts[2], out var topmost))
            {
                return (left, top, topmost);
            }
        }
        catch (Exception)
        {
            // Datei fehlt oder Laufwerk nicht da: Standardposition verwenden.
        }
        return null;
    }

    /// <summary>Merkt Position und „Immer sichtbar“. Schreibfehler werden bewusst ignoriert (nur eine Komfortfunktion).</summary>
    public static void SaveWindow(double left, double top, bool topmost)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(WindowFile, string.Create(CultureInfo.InvariantCulture, $"{left:0.#} {top:0.#} {topmost}"));
        }
        catch (Exception)
        {
            // Absichtlich ignoriert.
        }
    }

    /// <summary>Hängt eine Zeile mit Zeitstempel an das Protokoll an; Schreibfehler werden bewusst verschluckt.</summary>
    public static void AppendLog(string line)
    {
        try
        {
            lock (LogLock)
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}");
            }
        }
        catch (Exception)
        {
            // Absichtlich ignoriert: Ein Protokollproblem darf die Anzeige nicht stoppen.
        }
    }
}
