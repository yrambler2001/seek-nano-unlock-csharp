using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace UsbControlTransferTool;

internal static class NativeMethods {
  #region Structures
  [StructLayout(LayoutKind.Sequential)]
  internal struct SP_DEVINFO_DATA {
    public uint cbSize;
    public Guid ClassGuid;
    public uint DevInst;
    public IntPtr Reserved;
  }

  [StructLayout(LayoutKind.Sequential)]
  internal struct SP_DEVICE_INTERFACE_DATA {
    public uint cbSize;
    public Guid InterfaceClassGuid;
    public uint Flags;
    private IntPtr Reserved;
  }

  [StructLayout(LayoutKind.Sequential)]
  public struct WINUSB_SETUP_PACKET {
    public byte RequestType;
    public byte Request;
    public ushort Value;
    public ushort Index;
    public ushort Length;
  }
  #endregion

  #region Constants
  internal const uint DIGCF_PRESENT = 0x00000002;
  internal const uint DIGCF_ALLCLASSES = 0x00000004;
  internal const uint DIGCF_DEVICEINTERFACE = 0x00000010;
  internal const int DIREG_DEV = 0x00000001;
  internal const int KEY_READ = 0x20019;
  internal const uint GENERIC_READ = 0x80000000;
  internal const uint GENERIC_WRITE = 0x40000000;
  internal const uint FILE_SHARE_READ = 1;
  internal const uint FILE_SHARE_WRITE = 2;
  internal const uint OPEN_EXISTING = 3;
  internal const uint FILE_ATTRIBUTE_NORMAL = 0x80;
  internal const uint FILE_FLAG_OVERLAPPED = 0x40000000;
  internal static readonly IntPtr INVALID_HANDLE_VALUE = new(-1);
  internal const int ERROR_NO_MORE_ITEMS = 259;
  #endregion

  #region P/Invoke Functions
  // setupapi.dll
  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, string? Enumerator, IntPtr hwndParent, uint Flags);

  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, string? Enumerator, IntPtr hwndParent, uint Flags);

  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DevInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

  [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Auto)]
  internal static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, out uint RequiredSize, IntPtr DeviceInfoData);

  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

  [DllImport("setupapi.dll", SetLastError = true)]
  internal static extern IntPtr SetupDiOpenDevRegKey(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Scope, uint HwProfile, uint KeyType, uint samDesired);

  // advapi32.dll
  [DllImport("advapi32.dll", EntryPoint = "RegQueryValueEx", SetLastError = true)]
  public static extern int RegQueryValueEx(IntPtr hKey, string lpValueName, int lpReserved, out uint lpType, IntPtr lpData, ref uint lpcbData);

  [DllImport("advapi32.dll", SetLastError = true)]
  internal static extern int RegCloseKey(IntPtr hKey);

  // kernel32.dll
  [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
  public static extern SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

  // winusb.dll
  [DllImport("winusb.dll", SetLastError = true)]
  public static extern bool WinUsb_Initialize(SafeFileHandle DeviceHandle, out IntPtr InterfaceHandle);

  [DllImport("winusb.dll", SetLastError = true)]
  public static extern bool WinUsb_Free(IntPtr InterfaceHandle);

  [DllImport("winusb.dll", SetLastError = true)]
  public static extern bool WinUsb_ControlTransfer(IntPtr InterfaceHandle, WINUSB_SETUP_PACKET SetupPacket, byte[]? Buffer, uint BufferLength, out uint LengthTransferred, IntPtr Overlapped);
  #endregion
}