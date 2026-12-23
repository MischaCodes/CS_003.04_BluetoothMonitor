using System.Windows;
using BluetoothMonitor.Infrastructure;

namespace BluetoothMonitor.Presentation;

/// <summary>
/// Einstiegspunkt der Anwendung. Das Programm läuft nur einmal (Singleton); ein zweiter Start holt das Fenster nach vorn.
/// Prüfmodus: <c>--snapshot &lt;Datei.png&gt; [--demo] [--nearby &lt;Datei.png&gt;] [--device &lt;Datei.png&gt;]</c> öffnet das Fenster, speichert es nach wenigen Sekunden als Bild und
/// beendet das Programm (ohne Einzelinstanz-Prüfung). Mit <c>--demo</c> zeigt es feste Beispielwerte.
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>Eindeutiger Name der Einzelinstanz-Sperre.</summary>
    private const string InstanceName = "CS_003.04_BluetoothMonitor";

    /// <summary>Hält die Sperre, solange das Programm läuft.</summary>
    private SingleInstance? _single;

    /// <summary>Wertet die Kommandozeile aus und öffnet das Fenster.</summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var snapshot = ArgumentAfter(e.Args, "--snapshot");
        if (snapshot is null)
        {
            _single = SingleInstance.TryAcquire(InstanceName);
            if (_single is null)
            {
                Shutdown();
                return;
            }
            _single.ShowRequested += () => Dispatcher.BeginInvoke(ShowExisting);
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        if (snapshot is not null)
        {
            if (e.Args.Contains("--demo"))
            {
                window.ShowDemo();
            }
            var nearbyFile = ArgumentAfter(e.Args, "--nearby");
            var deviceFile = ArgumentAfter(e.Args, "--device");
            _ = SnapshotsAsync(window, snapshot, nearbyFile, deviceFile);
        }
    }

    /// <summary>Speichert die Bilder: erst die Geräteliste (falls verlangt, mit Beispielwerten), dann das Hauptfenster (beendet das Programm).</summary>
    private static async Task SnapshotsAsync(MainWindow window, string file, string? nearbyFile, string? deviceFile)
    {
        if (nearbyFile is not null)
        {
            await window.SaveNearbySnapshotAsync(nearbyFile);
        }
        if (deviceFile is not null)
        {
            await window.SaveDeviceSnapshotAsync(deviceFile);
        }
        await window.SaveSnapshotAsync(file);
    }

    /// <summary>Holt das Fenster dieser Instanz nach vorn, wenn ein zweiter Start darum bittet.</summary>
    private void ShowExisting()
    {
        if (MainWindow is not { } window)
        {
            return;
        }
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }
        window.Show();
        window.Activate();
    }

    /// <summary>Gibt die Einzelinstanz-Sperre frei.</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        _single?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Liefert das Argument, das direkt auf <paramref name="name"/> folgt, oder null.</summary>
    private static string? ArgumentAfter(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
