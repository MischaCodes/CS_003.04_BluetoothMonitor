// Tests der Info-Texte: Jeder Abschnitt hat Überschrift und Text, Überschriften sind eindeutig.
using BluetoothMonitor.Domain;
using Xunit;

namespace BluetoothMonitor.Tests;

/// <summary>Tests für <see cref="InfoTexts"/>.</summary>
public class InfoTextsTests
{
    [Fact]
    public void Abschnitte_sind_vollstaendig_und_eindeutig()
    {
        Assert.NotEmpty(InfoTexts.Sections);
        Assert.All(InfoTexts.Sections, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Heading));
            Assert.True(s.Text.Length > 20, s.Heading);
        });
        Assert.Equal(InfoTexts.Sections.Count, InfoTexts.Sections.Select(s => s.Heading).Distinct().Count());
    }

    [Fact]
    // Die Erklärung nennt die Schwellen, die auch die Anzeige verwendet.
    public void Grenzwerte_der_Anzeige_stehen_im_Text()
    {
        var all = string.Join(" ", InfoTexts.Sections.Select(s => s.Text));
        Assert.Contains("40 %", all);
        Assert.Contains("20 %", all);
        Assert.Contains("−60 dBm", all);
    }
}
