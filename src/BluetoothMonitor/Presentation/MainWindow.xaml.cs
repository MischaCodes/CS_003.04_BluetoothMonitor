using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BluetoothMonitor.Domain;
using BluetoothMonitor.Infrastructure;
using BluetoothMonitor.Services;

namespace BluetoothMonitor.Presentation;

/// <summary>
/// Kleines Fenster für Bluetooth: zeigt Funkmodul, gekoppelte Geräte mit Verbindung und Akkustand. Die Logik liegt im
/// <see cref="BluetoothService"/> und in der Domäne; hier steht nur die Anzeige.
/// </summary>
public partial class MainWindow : Window
{
    private readonly BluetoothService _service = new();

    /// <summary>Zuletzt angezeigter Stand.</summary>
    private BtState _state = BtState.Empty;

    /// <summary>Wahr im Prüfmodus <c>--demo</c>: Das Fenster zeigt feste Beispielwerte.</summary>
    private bool _demo;

    /// <summary>Wahr, solange ein Schaltvorgang läuft.</summary>
    private bool _switching;

    /// <summary>Baut das Fenster auf und hängt sich an die Überwachung.</summary>
    public MainWindow()
    {
        InitializeComponent();
        VerdictPill.Visibility = Visibility.Collapsed;
        _service.Updated += state => Dispatcher.BeginInvoke(() => { if (!_demo) { Apply(state); } });
    }

    /// <summary>Stellt Position und „Immer sichtbar“ wieder her und startet die Überwachung.</summary>
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var saved = Storage.LoadWindow();
        Topmost = saved?.Topmost ?? true;
        if (saved is { } s && IsOnScreen(s.Left, s.Top))
        {
            Left = s.Left;
            Top = s.Top;
        }
        else
        {
            PlaceTopRight();
        }
        if (!_demo)
        {
            _service.Start();
        }
    }

    /// <summary>Wahr, wenn die linke obere Ecke auf dem (virtuellen) Bildschirm liegt.</summary>
    private static bool IsOnScreen(double left, double top) =>
        !double.IsNaN(left) && !double.IsNaN(top)
        && left >= SystemParameters.VirtualScreenLeft - 20 && left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 40
        && top >= SystemParameters.VirtualScreenTop - 20 && top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 40;

    /// <summary>Setzt das Fenster oben rechts in den Arbeitsbereich.</summary>
    private void PlaceTopRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 20;
        Top = area.Top + 20;
    }

    /// <summary>Merkt die Position, schließt die Nebenfenster (sonst liefe das Programm mit ihnen weiter) und beendet die Überwachung.</summary>
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _info?.Close();
        Storage.SaveWindow(Left, Top, Topmost);
        _deviceWindow?.Close();
        _nearby?.Close();
        _service.Dispose();
    }

    /// <summary>Verschieben: Ziehen an einer freien Stelle des Fensters.</summary>
    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }
        try
        {
            DragMove();
            Storage.SaveWindow(Left, Top, Topmost);
        }
        catch (InvalidOperationException)
        {
            // DragMove wirft, wenn die Maustaste schon wieder losgelassen ist: ohne Bedeutung.
        }
    }

    // ---- Anzeige ----------------------------------------------------------------------------------

    /// <summary>Zeigt den neuesten Stand an.</summary>
    private void Apply(BtState state)
    {
        _state = state;
        TitleText.Text = BtDisplay.Title(state);
        TitleText.Foreground = (Brush)FindResource(state.RadioOn == true ? "Fg" : "Muted");

        VerdictPill.Visibility = Visibility.Visible;
        VerdictText.Text = BtDisplay.Verdict(state);
        var connected = state.Devices.Count(d => d.Connected);
        var (pillBack, pillKey) = state.RadioOn == true && connected > 0 ? ("#FF1F4D36", "Good")
            : state.RadioOn is null ? ("#FF5A2A2A", "Bad") : ("#FF2E3A4B", "Muted");
        VerdictPill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pillBack));
        VerdictText.Foreground = (Brush)FindResource(pillKey);

        ShowSwitch(state.RadioOn);
        ConnectedValue.Text = state.RadioOn is null ? "–" : connected.ToString();
        PairedValue.Text = state.RadioOn is null ? "–" : state.Devices.Count.ToString();
        ShowDevices(state);
        _deviceWindow?.Refresh(state);
    }

    /// <summary>Zeichnet die Geräteliste: Punkt (grün = verbunden), Name, rechts der Akkustand (farbig).</summary>
    private void ShowDevices(BtState state)
    {
        DeviceList.Children.Clear();
        foreach (var d in state.Devices)
        {
            var row = new Grid
            {
                Margin = new Thickness(0, 1, 0, 1), Cursor = Cursors.Hand, Background = Brushes.Transparent,
                ToolTip = (d.Kind.Length > 0 ? $"{d.Kind} · {d.Address}" : d.Address) + "\nKlicken für Einzelheiten"
            };
            var device = d;
            // Klick öffnet die Einzelheiten; er darf das Fenster nicht verschieben.
            row.MouseLeftButtonDown += (_, e) => { e.Handled = true; ShowDeviceDetails(device); };
            // Bei ausgeschaltetem Funkmodul sind alle Geräte getrennt: dann gedämpft darstellen.
            var live = d.Connected && state.RadioOn == true;
            row.Children.Add(new TextBlock
            {
                Text = (live ? "● " : "○ ") + BtDisplay.Name(d), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = (Brush)FindResource(live ? "Fg" : "Muted"), Margin = new Thickness(0, 0, 44, 0)
            });
            row.Children.Add(new TextBlock
            {
                Text = BtDisplay.Battery(d.Battery), FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = LevelBrush(BtDisplay.BatteryLevel(d.Battery)), ToolTip = "Akkustand"
            });
            DeviceList.Children.Add(row);
        }
    }

    /// <summary>Farbe zur Bewertungsstufe.</summary>
    private Brush LevelBrush(BtDisplay.Level level) => (Brush)FindResource(level switch
    {
        BtDisplay.Level.Good => "Good",
        BtDisplay.Level.Warn => "Warn",
        BtDisplay.Level.Bad => "Bad",
        _ => "Muted"
    });

    /// <summary>Stellt den Schalter passend zum Funkmodul dar: blau mit Knopf rechts = ein, grau mit Knopf links = aus.</summary>
    private void ShowSwitch(bool? radioOn)
    {
        PowerSwitch.Visibility = radioOn is null ? Visibility.Collapsed : Visibility.Visible;
        var on = radioOn == true;
        PowerSwitch.Background = on ? (Brush)FindResource("AccentButton") : new SolidColorBrush(Color.FromRgb(0x2E, 0x3A, 0x4B));
        PowerKnob.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        PowerSwitch.Opacity = _switching ? 0.5 : 1;
        PowerSwitch.ToolTip = on ? "Bluetooth ausschalten" : "Bluetooth einschalten";
    }

    /// <summary>Klick auf den Schalter: Bluetooth aus- oder einschalten. Der Klick darf das Fenster nicht verschieben.</summary>
    private async void PowerSwitch_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_switching || _demo || _state.RadioOn is not { } on)
        {
            return;
        }
        _switching = true;
        ShowSwitch(on);
        var error = await _service.SetRadioAsync(!on);
        _switching = false;
        if (error.Length > 0)
        {
            TitleText.Text = error;
            TitleText.Foreground = (Brush)FindResource("Bad");
        }
        else
        {
            Apply(_state);
        }
    }

    // ---- Menü -------------------------------------------------------------------------------------

    /// <summary>Setzt die Menüeinträge passend zum Zustand.</summary>
    private void MainMenu_Opened(object sender, RoutedEventArgs e)
    {
        TopmostItem.IsChecked = Topmost;
        NearbyItem.IsEnabled = _state.RadioOn != false;
    }

    /// <summary>Schaltet „Immer sichtbar“ um und merkt es.</summary>
    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        Topmost = TopmostItem.IsChecked;
        Storage.SaveWindow(Left, Top, Topmost);
    }

    /// <summary>Das Fenster mit den Geräten in der Nähe, solange es offen ist.</summary>
    private NearbyWindow? _nearby;

    /// <summary>Öffnet die Liste der Geräte in der Nähe neben dem Hauptfenster; ist sie offen, wird sie geschlossen.</summary>
    private void Nearby_Click(object sender, RoutedEventArgs e)
    {
        if (_nearby is not null)
        {
            _nearby.Close();
            return;
        }
        var window = new NearbyWindow { Topmost = Topmost };
        _nearby = window;
        window.Closed += (_, _) => _nearby = null;
        PlaceBeside(window, avoid: _deviceWindow);
        window.Show();
    }

    /// <summary>Das Fenster mit den Einzelheiten zu einem Gerät, solange es offen ist.</summary>
    private DeviceWindow? _deviceWindow;

    /// <summary>Zeigt die Einzelheiten eines Geräts neben dem Hauptfenster; ein zweiter Klick auf dasselbe Gerät schließt sie wieder.</summary>
    private void ShowDeviceDetails(BtDevice device)
    {
        if (_deviceWindow is { } open)
        {
            if (open.Address == device.Address)
            {
                open.Close();
                return;
            }
            open.ShowDevice(device, _state.RadioOn == true);
            return;
        }
        var window = new DeviceWindow(device) { Topmost = Topmost };
        window.ShowDevice(device, _state.RadioOn == true);
        _deviceWindow = window;
        window.Closed += (_, _) => _deviceWindow = null;
        PlaceBeside(window, avoid: _nearby);
        window.Show();
    }

    /// <summary>Setzt ein Nebenfenster links neben das Hauptfenster (sonst rechts); liegt dort schon <paramref name="avoid"/>, auf die andere Seite.</summary>
    private void PlaceBeside(Window window, Window? avoid)
    {
        var area = SystemParameters.WorkArea;
        var left = Left - window.Width - 6;
        var right = Math.Min(Left + ActualWidth + 6, area.Right - window.Width);
        var preferLeft = left >= area.Left;
        if (avoid is not null && Math.Abs(avoid.Left - left) < 2)
        {
            preferLeft = false;
        }
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = preferLeft ? left : right;
        window.Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - 200));
    }

    /// <summary>Platziert das Fenster wieder oben rechts.</summary>
    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        PlaceTopRight();
        Storage.SaveWindow(Left, Top, Topmost);
    }

    /// <summary>Das Infofenster, solange es offen ist.</summary>
    private InfoWindow? _info;

    /// <summary>Menü „Info …“: öffnet die Erklärungen unter dem Hauptfenster; ist das Fenster offen, wird es geschlossen.</summary>
    private void Info_Click(object sender, RoutedEventArgs e)
    {
        if (_info is not null)
        {
            _info.Close();
            return;
        }
        var window = new InfoWindow { Topmost = Topmost };
        _info = window;
        window.Closed += (_, _) => _info = null;
        var area = SystemParameters.WorkArea;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Math.Max(area.Left, Math.Min(Left + ActualWidth - window.Width, area.Right - window.Width));
        window.Top = Math.Min(Top + ActualHeight + 6, Math.Max(area.Top, area.Bottom - 520));
        window.Show();
    }

    /// <summary>Beendet das Programm.</summary>
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    // ---- Prüfmodus --------------------------------------------------------------------------------

    /// <summary>Zeigt feste Beispielwerte (nur für den Bildmodus, damit das Aussehen prüfbar ist).</summary>
    public void ShowDemo()
    {
        _demo = true;
        Apply(new BtState(true, BtDisplay.Sort(new[]
        {
            new BtDevice("AA:BB:CC:00:00:01", "WH-1000XM5", true, 82, "Audio"),
            new BtDevice("AA:BB:CC:00:00:02", "MX Master 3S", true, 34, "Eingabe"),
            new BtDevice("AA:BB:CC:00:00:03", "Tastatur K380", false, 12, "Eingabe"),
            new BtDevice("AA:BB:CC:00:00:04", "Galaxy S24", false, null, "Telefon"),
        })));
    }

    /// <summary>Zeigt im Bildmodus zusätzlich eine Beispielliste der Geräte in der Nähe und speichert sie als Bild.</summary>
    public async Task SaveNearbySnapshotAsync(string file)
    {
        var window = new NearbyWindow(demo: true);
        window.Show();
        window.Show(new[]
        {
            new NearbyDevice("AA:BB:CC:00:00:01", "WH-1000XM5", true, -48, false),
            new NearbyDevice("AA:BB:CC:00:00:02", "MX Master 3S", true, -55, true),
            new NearbyDevice("11:22:33:44:55:66", "JBL Flip 6", false, -68, false),
            new NearbyDevice("11:22:33:44:55:77", "", false, -84, true),
        });
        await Task.Delay(500);
        window.UpdateLayout();
        SaveImage((FrameworkElement)window.Content, file);
        window.Close();
    }

    /// <summary>Zeigt im Bildmodus zusätzlich die Einzelheiten eines Beispielgeräts und speichert sie als Bild.</summary>
    public async Task SaveDeviceSnapshotAsync(string file)
    {
        var device = new BtDevice("AA:BB:CC:00:00:01", "WH-1000XM5", true, 82, "Audio", DateTime.Now.AddMinutes(-37));
        var window = new DeviceWindow(device, new BtDetails("Klassisch + Low Energy", "Audio/Video – Kopfhörer",
            ["Audio-Wiedergabe (A2DP)", "Fernbedienung (AVRCP)", "Freisprechen (HFP)", "Akku-Dienst"]));
        window.ShowDevice(device, true);
        window.Show();
        await Task.Delay(500);
        window.UpdateLayout();
        SaveImage((FrameworkElement)window.Content, file);
        window.Close();
    }

    /// <summary>Speichert das Fenster als Bild (Prüfmodus <c>--snapshot</c>), nachdem die ersten Werte angekommen sind.</summary>
    public async Task SaveSnapshotAsync(string file)
    {
        await Task.Delay(TimeSpan.FromSeconds(3));
        UpdateLayout();
        SaveImage(Root, file);
        Application.Current.Shutdown();
    }

    /// <summary>Zeichnet ein Element auf dunklen Grund (damit der halbtransparente Hintergrund lesbar bleibt) und speichert es als PNG.</summary>
    private static void SaveImage(FrameworkElement element, string file)
    {
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(element.ActualWidth), (int)Math.Ceiling(element.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x30, 0x38, 0x44)), null, new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        }
        bitmap.Render(visual);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = System.IO.File.Create(file);
        encoder.Save(stream);
    }
}
