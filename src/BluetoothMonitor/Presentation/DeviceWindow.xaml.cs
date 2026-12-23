using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BluetoothMonitor.Domain;
using BluetoothMonitor.Infrastructure;

namespace BluetoothMonitor.Presentation;

/// <summary>
/// Einzelheiten zu einem gekoppelten Gerät (Klick auf eine Zeile im Hauptfenster): Verbindung, Akku, Adresse, Klasse,
/// Protokolle und Dienste. Grunddaten werden laufend aktualisiert, die Zusatzangaben einmal beim Öffnen gelesen.
/// </summary>
public partial class DeviceWindow : Window
{
    private BtDevice _device;
    private bool _radioOn = true;
    private BtDetails _details = BtDetails.None;
    private bool _loading;
    private readonly bool _demo;

    /// <summary>Erzeugt das Fenster für ein Gerät; im Bildmodus mit festen Zusatzangaben.</summary>
    public DeviceWindow(BtDevice device, BtDetails? demoDetails = null)
    {
        _device = device;
        InitializeComponent();
        if (demoDetails is not null)
        {
            _demo = true;
            _details = demoDetails;
        }
        else
        {
            _ = LoadAsync(device.Address);
        }
        Render();
    }

    /// <summary>Das gerade gezeigte Gerät (zum Erkennen, ob ein Klick dasselbe Gerät meint).</summary>
    public string Address => _device.Address;

    /// <summary>Zeigt ein anderes Gerät in diesem Fenster und liest dessen Zusatzangaben neu.</summary>
    public void ShowDevice(BtDevice device, bool radioOn)
    {
        var changed = device.Address != _device.Address;
        _device = device;
        _radioOn = radioOn;
        if (changed && !_demo)
        {
            _details = BtDetails.None;
            _ = LoadAsync(device.Address);
        }
        Render();
    }

    /// <summary>Aktualisiert die Grunddaten (Verbindung, Akku), wenn das Hauptfenster einen neuen Stand hat.</summary>
    public void Refresh(BtState state)
    {
        if (state.Devices.FirstOrDefault(d => d.Address == _device.Address) is { } latest)
        {
            _device = latest;
        }
        _radioOn = state.RadioOn == true;
        Render();
    }

    private async Task LoadAsync(string address)
    {
        _loading = true;
        var details = await DeviceDetails.ReadAsync(address);
        // Wurde inzwischen ein anderes Gerät gewählt, ist das Ergebnis veraltet.
        if (address == _device.Address)
        {
            _details = details;
            _loading = false;
            Render();
        }
    }

    /// <summary>Baut die Zeilen neu auf.</summary>
    private void Render()
    {
        NameText.Text = BtDisplay.Name(_device);
        Fields.Children.Clear();
        var live = _device.Connected && _radioOn;
        AddField("Status", live ? "Verbunden" : "Nicht verbunden", live ? "Good" : "Muted");
        if (live && _device.ConnectedSince is { } since)
        {
            AddField("Verbindung", $"seit {since:HH:mm} Uhr ({BtDisplay.Duration(DateTime.Now - since)}), beobachtet");
        }
        if (_device.Battery is { } battery)
        {
            AddField("Akku", BtDisplay.Battery(battery), BtDisplay.BatteryLevel(battery) switch
            {
                BtDisplay.Level.Good => "Good",
                BtDisplay.Level.Warn => "Warn",
                BtDisplay.Level.Bad => "Bad",
                _ => "Fg"
            });
        }
        else
        {
            AddField("Akku", "Vom Gerät nicht gemeldet", "Muted");
        }
        AddField("Adresse", _device.Address);
        var cls = _details.Class.Length > 0 ? _details.Class : _device.Kind;
        if (cls.Length > 0)
        {
            AddField("Klasse", cls);
        }
        if (_details.Protocols.Length > 0)
        {
            AddField("Protokoll", _details.Protocols);
        }
        if (_details.Services.Count > 0)
        {
            AddField("Dienste", string.Join("\n", _details.Services));
        }
        else if (_loading)
        {
            AddField("Dienste", "wird gelesen …", "Muted");
        }
    }

    /// <summary>Eine Zeile „Bezeichnung links, Wert rechts“.</summary>
    private void AddField(string label, string value, string colorKey = "Fg")
    {
        var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new TextBlock { Text = label, Foreground = (Brush)FindResource("Muted"), FontSize = 11, VerticalAlignment = VerticalAlignment.Top });
        var text = new TextBlock
        {
            Text = value, Foreground = (Brush)FindResource(colorKey), FontSize = 12, TextWrapping = TextWrapping.Wrap,
            FontWeight = colorKey is "Good" or "Warn" or "Bad" ? FontWeights.SemiBold : FontWeights.Normal
        };
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        Fields.Children.Add(grid);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Esc schließt das Fenster.</summary>
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    /// <summary>Verschieben: Ziehen an einer freien Stelle.</summary>
    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is not (Button or TextBlock { Parent: Button }))
        {
            try { DragMove(); } catch (InvalidOperationException) { /* Maustaste schon losgelassen. */ }
        }
    }
}
