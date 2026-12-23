using BluetoothMonitor.Domain;
using WinBt = Windows.Devices.Bluetooth;

namespace BluetoothMonitor.Infrastructure;

/// <summary>Liest Zusatzangaben zu einem gekoppelten Gerät: Protokolle, Geräteklasse und eingerichtete Dienste.</summary>
public static class DeviceDetails
{
    /// <summary>Liest die Angaben; bei Fehlern kommt <see cref="BtDetails.None"/> (die Anzeige zeigt dann nur die Grunddaten).</summary>
    /// <param name="address">Bluetooth-Adresse „AA:BB:CC:DD:EE:FF“.</param>
    public static async Task<BtDetails> ReadAsync(string address)
    {
        try
        {
            var value = Convert.ToUInt64(address.Replace(":", ""), 16);
            var protocols = new List<string>();
            var cls = "";
            using (var classic = await WinBt.BluetoothDevice.FromBluetoothAddressAsync(value))
            {
                if (classic is not null)
                {
                    protocols.Add("Klassisch");
                    cls = BtDisplay.ClassText((int)classic.ClassOfDevice.MajorClass, (int)classic.ClassOfDevice.MinorClass);
                }
            }
            using (var le = await WinBt.BluetoothLEDevice.FromBluetoothAddressAsync(value))
            {
                if (le is not null)
                {
                    protocols.Add("Low Energy");
                }
            }
            var services = await Task.Run(() => BtDisplay.ServicesFrom(BluetoothBattery.InstanceIdsFor(address)));
            return new BtDetails(string.Join(" + ", protocols), cls, services);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException
                                       or UnauthorizedAccessException or ArgumentException or FormatException or OverflowException)
        {
            return BtDetails.None;
        }
    }
}
