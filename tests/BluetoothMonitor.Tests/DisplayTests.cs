// Tests der Anzeige-Logik (Domain): Urteil, Sortierung, Akkufarben und Protokollzeilen bei Änderungen.
using BluetoothMonitor.Domain;
using BluetoothMonitor.Infrastructure;
using Xunit;

namespace BluetoothMonitor.Tests;

/// <summary>Tests für <see cref="BtDisplay"/> und die reinen Hilfen der Infrastruktur.</summary>
public class DisplayTests
{
    private static BtDevice Dev(string name, bool connected, int? battery = null, string address = "") =>
        new(address.Length > 0 ? address : "AA:00:00:00:00:" + (name.Length % 90 + 10), name, connected, battery, "");

    [Fact]
    // Das Urteil zählt verbundene Geräte; ohne Funkmodul „KEIN BT“, ausgeschaltet „AUS“.
    public void Verdict_nach_Zustand()
    {
        Assert.Equal("KEIN BT", BtDisplay.Verdict(new BtState(null, [])));
        Assert.Equal("AUS", BtDisplay.Verdict(new BtState(false, [Dev("A", false)])));
        Assert.Equal("BEREIT", BtDisplay.Verdict(new BtState(true, [Dev("A", false)])));
        Assert.Equal("2 VERBUNDEN", BtDisplay.Verdict(new BtState(true, [Dev("A", true), Dev("BB", true)])));
    }

    [Fact]
    // Verbundene Geräte stehen oben, sonst nach Name sortiert; Geräte ohne Namen zeigen die Adresse.
    public void Sortierung_und_Name()
    {
        var sorted = BtDisplay.Sort([Dev("Zebra", false), Dev("Anton", false), Dev("Mitte", true)]);
        Assert.Equal(["Mitte", "Anton", "Zebra"], sorted.Select(d => d.Name));
        Assert.Equal("AA:BB", BtDisplay.Name(new BtDevice("AA:BB", "", false, null, "")));
    }

    [Theory]
    [InlineData(null, BtDisplay.Level.Unknown)]
    [InlineData(100, BtDisplay.Level.Good)]
    [InlineData(40, BtDisplay.Level.Good)]
    [InlineData(39, BtDisplay.Level.Warn)]
    [InlineData(20, BtDisplay.Level.Warn)]
    [InlineData(19, BtDisplay.Level.Bad)]
    public void Akkustufen(int? percent, BtDisplay.Level expected) => Assert.Equal(expected, BtDisplay.BatteryLevel(percent));

    [Fact]
    public void Akkutext()
    {
        Assert.Equal("85 %", BtDisplay.Battery(85));
        Assert.Equal("", BtDisplay.Battery(null));
    }

    [Fact]
    // Empfangsstärke einer Funksuche: Text mit Minuszeichen und Stufen.
    public void Signal_Text_und_Stufen()
    {
        Assert.Equal("\u221262 dBm", BtDisplay.Signal(-62));
        Assert.Equal("–", BtDisplay.Signal(null));
        Assert.Equal(BtDisplay.Level.Good, BtDisplay.SignalLevel(-60));
        Assert.Equal(BtDisplay.Level.Warn, BtDisplay.SignalLevel(-70));
        Assert.Equal(BtDisplay.Level.Bad, BtDisplay.SignalLevel(-90));
    }

    [Fact]
    // Beim ersten Stand gibt es nichts zu melden.
    public void Erster_Stand_ohne_Protokoll()
    {
        Assert.Empty(BtDisplay.Changes(null, new BtState(true, [Dev("Maus", true)])));
    }

    [Fact]
    // Verbinden, Trennen, Koppeln und Entkoppeln erscheinen im Protokoll.
    public void Aenderungen_ins_Protokoll()
    {
        var maus = new BtDevice("A1", "Maus", false, null, "");
        var kopf = new BtDevice("A2", "Kopfhörer", true, 50, "");
        var vorher = new BtState(true, [maus, kopf]);
        var nachher = new BtState(true, [maus with { Connected = true }, new BtDevice("A3", "Tastatur", false, null, "")]);
        var lines = BtDisplay.Changes(vorher, nachher);
        Assert.Contains("Verbunden: Maus", lines);
        Assert.Contains("Gekoppelt: Tastatur", lines);
        Assert.Contains("Entkoppelt: Kopfhörer", lines);
    }

    [Fact]
    // Beim Ausschalten wird nur das Funkmodul gemeldet, nicht „alles entkoppelt“.
    public void Ausschalten_meldet_nur_das_Funkmodul()
    {
        var maus = new BtDevice("A1", "Maus", true, null, "");
        var lines = BtDisplay.Changes(new BtState(true, [maus]), new BtState(false, []));
        Assert.Equal(["Bluetooth ausgeschaltet"], lines);
    }

    [Fact]
    // Adresse aus der 48-Bit-Zahl, Gerätearten aus der Hauptklasse.
    public void Adresse_und_Art()
    {
        Assert.Equal("AA:BB:CC:00:11:22", PairedDevices.Format(0xAABBCC001122));
        Assert.Equal("Audio", PairedDevices.KindOf(4));
        Assert.Equal("", PairedDevices.KindOf(31));
    }
}
