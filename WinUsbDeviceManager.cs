using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace UsbControlTransferTool;

/// <summary>
/// Contains information about an enumerated WinUSB device.
/// </summary>
public class WinUsbEnumeratedDevice {
  public string DevicePath {
    get;
  }
  public ushort VendorId {
    get;
  }
  public ushort ProductId {
    get;
  }
  public byte UsbInterface {
    get;
  }

  internal WinUsbEnumeratedDevice(string devicePath) {
    DevicePath = devicePath;
    Match m = Regex.Match(DevicePath, @"vid_([\da-f]{4})", RegexOptions.IgnoreCase);
    if (m.Success) { VendorId = Convert.ToUInt16(m.Groups[1].Value, 16); }

    m = Regex.Match(DevicePath, @"pid_([\da-f]{4})", RegexOptions.IgnoreCase);
    if (m.Success) { ProductId = Convert.ToUInt16(m.Groups[1].Value, 16); }

    m = Regex.Match(DevicePath, @"mi_([\da-f]{2})", RegexOptions.IgnoreCase);
    if (m.Success) { UsbInterface = Convert.ToByte(m.Groups[1].Value, 16); }
  }
}

/// <summary>
/// Provides methods for enumerating and finding WinUSB devices by searching the registry.
/// </summary>
public static class WinUsbDeviceManager {
  public static WinUsbEnumeratedDevice? FindDevice(ushort vendorId, ushort productId) {
    return EnumerateAllDevices().FirstOrDefault(dev => dev.VendorId == vendorId && dev.ProductId == productId);
  }

  public static IEnumerable<WinUsbEnumeratedDevice> EnumerateAllDevices() {
    var guids = EnumerateAllWinUsbGuids();
    foreach (var guidString in guids) {
      if (Guid.TryParse(guidString, out var guid)) {
        foreach (var device in EnumerateDevicesByInterface(guid)) {
          yield return device;
        }
      }
    }
  }

  private static IEnumerable<string> EnumerateAllWinUsbGuids() {
    var guids = new List<string>();
    IntPtr devInfoSet = NativeMethods.SetupDiGetClassDevs(
        IntPtr.Zero, null, IntPtr.Zero, NativeMethods.DIGCF_ALLCLASSES | NativeMethods.DIGCF_PRESENT);

    if (devInfoSet == NativeMethods.INVALID_HANDLE_VALUE) {
      return Enumerable.Empty<string>();
    }

    try {
      for (uint i = 0; ; i++) {
        var devInfoData = new NativeMethods.SP_DEVINFO_DATA();
        devInfoData.cbSize = (uint)Marshal.SizeOf(devInfoData);

        if (!NativeMethods.SetupDiEnumDeviceInfo(devInfoSet, i, ref devInfoData)) {
          if (Marshal.GetLastWin32Error() == NativeMethods.ERROR_NO_MORE_ITEMS) break;
          continue;
        }

        string? guid = RetrieveDeviceProperty(devInfoSet, devInfoData, "DeviceInterfaceGUIDs") ??
                       RetrieveDeviceProperty(devInfoSet, devInfoData, "DeviceInterfaceGUID");

        if (!string.IsNullOrEmpty(guid)) {
          guids.Add(guid);
        }
      }
    }
    finally {
      NativeMethods.SetupDiDestroyDeviceInfoList(devInfoSet);
    }
    return guids.Distinct();
  }

  private static IEnumerable<WinUsbEnumeratedDevice> EnumerateDevicesByInterface(Guid deviceInterface) {
    IntPtr devInfoSet = NativeMethods.SetupDiGetClassDevs(
        ref deviceInterface, null, IntPtr.Zero, NativeMethods.DIGCF_DEVICEINTERFACE | NativeMethods.DIGCF_PRESENT);

    if (devInfoSet == NativeMethods.INVALID_HANDLE_VALUE) yield break;

    try {
      for (uint i = 0; ; i++) {
        var interfaceData = new NativeMethods.SP_DEVICE_INTERFACE_DATA();
        interfaceData.cbSize = (uint)Marshal.SizeOf(interfaceData);

        if (!NativeMethods.SetupDiEnumDeviceInterfaces(devInfoSet, IntPtr.Zero, ref deviceInterface, i, ref interfaceData)) {
          if (Marshal.GetLastWin32Error() == NativeMethods.ERROR_NO_MORE_ITEMS) break;
          continue;
        }

        string? devicePath = GetDevicePath(devInfoSet, interfaceData);
        if (devicePath != null) {
          yield return new WinUsbEnumeratedDevice(devicePath);
        }
      }
    }
    finally {
      NativeMethods.SetupDiDestroyDeviceInfoList(devInfoSet);
    }
  }

  private static string? RetrieveDeviceProperty(IntPtr devInfo, NativeMethods.SP_DEVINFO_DATA devInfoData, string property) {
    IntPtr hKey = NativeMethods.SetupDiOpenDevRegKey(devInfo, ref devInfoData, 1, 0, NativeMethods.DIREG_DEV, NativeMethods.KEY_READ);
    if (hKey == NativeMethods.INVALID_HANDLE_VALUE) return null;

    try {
      uint outLength = 0;
      if (NativeMethods.RegQueryValueEx(hKey, property, 0, out _, IntPtr.Zero, ref outLength) != 0 || outLength == 0) {
        return null;
      }

      IntPtr mem = Marshal.AllocHGlobal((int)outLength);
      try {
        if (NativeMethods.RegQueryValueEx(hKey, property, 0, out _, mem, ref outLength) == 0) {
          return ReadNullTerminatedAsciiString(mem, (int)outLength);
        }
      }
      finally {
        Marshal.FreeHGlobal(mem);
      }
    }
    finally {
      NativeMethods.RegCloseKey(hKey);
    }
    return null;
  }

  private static string? GetDevicePath(IntPtr devInfoSet, NativeMethods.SP_DEVICE_INTERFACE_DATA interfaceData) {
    NativeMethods.SetupDiGetDeviceInterfaceDetail(devInfoSet, ref interfaceData, IntPtr.Zero, 0, out uint requiredSize, IntPtr.Zero);
    if (requiredSize == 0) return null;

    IntPtr detailData = Marshal.AllocHGlobal((int)requiredSize);
    try {
      Marshal.WriteInt32(detailData, (IntPtr.Size == 8) ? 8 : (4 + Marshal.SystemDefaultCharSize));

      if (NativeMethods.SetupDiGetDeviceInterfaceDetail(devInfoSet, ref interfaceData, detailData, requiredSize, out _, IntPtr.Zero)) {
        return Marshal.PtrToStringAuto(IntPtr.Add(detailData, 4));
      }
    }
    finally {
      Marshal.FreeHGlobal(detailData);
    }
    return null;
  }

  private static string ReadNullTerminatedAsciiString(IntPtr source, int length) {
    byte[] buffer = new byte[length];
    Marshal.Copy(source, buffer, 0, length);
    int nullPos = Array.IndexOf(buffer, (byte)0);
    if (nullPos < 0) nullPos = length;
    return Encoding.ASCII.GetString(buffer, 0, nullPos);
  }
}