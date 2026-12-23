using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BluetoothMonitor.Domain;
using BluetoothMonitor.Infrastructure;

namespace BluetoothMonitor.Presentation;

/// <summary>
/// Liste der Bluetooth-Geräte in Reichweite (aus dem Kontextmenü des Hauptfensters). Sucht beim Öffnen und danach
/// jeweils nach einer kurzen Pause, solange das Fenster offen ist; „Neu suchen“ startet sofort einen Suchlauf.
/// </summary>
public partial class NearbyWindow : Window
{
    /// <summary>Dauer eines Suchlaufs und Pause bis zum nächsten.</summary>
    private static readonly TimeSpan ScanTime = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(10);

    private readonly CancellationTokenSource _stop = new();
    private readonly bool _demo;
    private bool _scanning;

    /// <summary>Erzeugt das Fenster; im Bildmodus (<paramref name="demo"/>) ohne echte Suche.</summary>
    public NearbyWindow(bool demo = false)
    {
        _demo = demo;
        InitializeComponent();
    }

    /// <summary>Startet den ersten Suchlauf und danach die regelmäßigen.</summary>
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_demo)
        {
            _ = LoopAsync();
        }
    }

    /// <summary>Beendet die Suche.</summary>
    private void Window_Closed(object? sender, EventArgs e) => _stop.Cancel();

    private async Task LoopAsync()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                await ScanOnceAsync();
                await Task.Delay(Pause, _stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Fenster geschlossen.
        }
    }

    /// <summary>Ein Suchlauf und Anzeige des Ergebnisses.</summary>
    private async Task ScanOnceAsync()
    {
        if (_scanning)
        {
            return;
        }
        _scanning = true;
        RescanButton.Content = "Suche …";
        try
        {
            Show(await NearbyScanner.ScanAsync(ScanTime, _stop.Token));
        }
        finally
        {
            _scanning = false;
            RescanButton.Content = "Neu suchen";
        }
    }

    /// <summary>Zeigt die Zeilen: Name links, Empfang rechts (farbig), darunter Adresse, Art und Kopplung.</summary>
    public void Show(IReadOnlyList<NearbyDevice> devices)
    {
        List.Children.Clear();
        if (devices.Count == 0)
        {
            List.Children.Add(new TextBlock { Text = "Keine Geräte gefunden", Foreground = (Brush)FindResource("Muted"), FontSize = 12 });
            return;
        }
        foreach (var d in devices)
        {
            var colorKey = BtDisplay.SignalLevel(d.SignalDbm) switch
            {
                BtDisplay.Level.Good => "Good",
                BtDisplay.Level.Warn => "Warn",
                BtDisplay.Level.Bad => "Bad",
                _ => "Muted"
            };
            var head = new Grid();
            head.Children.Add(new TextBlock
            {
                Text = d.Paired ? "● " + (d.Name.Length > 0 ? d.Name : "(ohne Namen)") : d.Name.Length > 0 ? d.Name : "(ohne Namen)",
                Foreground = (Brush)FindResource(d.Paired ? "Accent" : d.Name.Length > 0 ? "Fg" : "Muted"), FontSize = 13, FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 62, 0)
            });
            head.Children.Add(new TextBlock
            {
                Text = BtDisplay.Signal(d.SignalDbm), Foreground = (Brush)FindResource(colorKey), FontSize = 12,
                FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right
            });
            var stack = new StackPanel();
            stack.Children.Add(head);
            stack.Children.Add(new TextBlock
            {
                Text = $"{d.Address} · {(d.LowEnergy ? "BLE" : "klassisch")}{(d.Paired ? " · gekoppelt" : "")}", FontSize = 10,
                TextTrimming = TextTrimming.CharacterEllipsis, Foreground = (Brush)FindResource("Muted")
            });
            List.Children.Add(new Border
            {
                Background = (Brush)FindResource("Card"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 0, 4), Child = stack
            });
        }
    }

    /// <summary>Sofort neu suchen.</summary>
    private async void Rescan_Click(object sender, RoutedEventArgs e) => await ScanOnceAsync();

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
