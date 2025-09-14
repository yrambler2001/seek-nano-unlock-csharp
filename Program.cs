using System;
using System.Globalization;
using UsbControlTransferTool;

internal static class Program {
  /// <summary>
  /// The main entry point for the application.
  /// </summary>
  /// <param name="args">Command-line arguments: VendorID and ProductID in hexadecimal format.</param>
  public static void Main(string[] args) {
    ushort vendorId = 0x289D;
    ushort productId = 0x0011;

    if (args.Length != 2) {
      Console.WriteLine("Usage: UsbControlTransferTool.exe <VendorID> <ProductID>");
      Console.WriteLine("Example: UsbControlTransferTool.exe 289D 0011");
      Console.WriteLine("Using default <VendorID> <ProductID>");
    }
    else if (!ushort.TryParse(args[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out vendorId) ||
        !ushort.TryParse(args[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out productId)) {
      Console.WriteLine("Error: Invalid VendorID or ProductID. Please provide them as hexadecimal values.");
      return;
    }

    WinUsbDevice? device = null;
    try {
      Console.WriteLine($"Searching for device with VID: 0x{vendorId:X4}, PID: 0x{productId:X4}...");

      // Find the specified USB device.
      var deviceInfo = WinUsbDeviceManager.FindDevice(vendorId, productId);

      if (deviceInfo == null) {
        Console.WriteLine("Device not found. Please ensure it is connected and the WinUSB driver is installed.");
        return;
      }

      Console.WriteLine($"Device found: {deviceInfo.DevicePath}");
      Console.WriteLine("Opening device handle...");
      device = new WinUsbDevice(deviceInfo);

      // Define the control transfer parameters.
      // These values are specific to the target device's protocol.
      const byte requestType = 0x50; // Direction: Host-to-Device, Type: Vendor, Recipient: Device
      const byte request = 0x37;
      const ushort value = 0x0000;
      const ushort index = 0x0000;
      byte[] data = { 0xfc, 0x00, 0x04, 0x00 };

      Console.WriteLine("Sending control transfer command...");
      device.ControlTransferOut(requestType, request, value, index, data);
      Console.WriteLine("Command sent successfully.");
    }
    catch (Exception ex) {
      Console.ForegroundColor = ConsoleColor.Red;
      Console.WriteLine($"An error occurred: {ex.Message}");
      Console.ResetColor();
    }
    finally {
      // Clean up and close the device handle.
      device?.Dispose();
      Console.WriteLine("Device connection closed.");
      Console.WriteLine("\nPress any key to exit...");
      Console.ReadKey();
    }
  }
}