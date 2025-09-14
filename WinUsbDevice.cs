using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace UsbControlTransferTool;

/// <summary>
/// Represents a WinUSB device and provides methods for interaction.
/// </summary>
public sealed class WinUsbDevice : IDisposable {
  private readonly SafeFileHandle _deviceHandle;
  private IntPtr _winusbHandle;

  /// <summary>
  /// Initializes a new instance of the <see cref="WinUsbDevice"/> class and opens a handle to the device.
  /// </summary>
  /// <param name="deviceInfo">The device information of the USB device to open.</param>
  /// <exception cref="ArgumentNullException">Thrown if deviceInfo is null.</exception>
  /// <exception cref="Win32Exception">Thrown if the device handle cannot be created or WinUSB cannot be initialized.</exception>
  public WinUsbDevice(WinUsbEnumeratedDevice deviceInfo) {
    ArgumentNullException.ThrowIfNull(deviceInfo);

    _deviceHandle = NativeMethods.CreateFile(
        deviceInfo.DevicePath,
        NativeMethods.GENERIC_READ | NativeMethods.GENERIC_WRITE,
        NativeMethods.FILE_SHARE_READ | NativeMethods.FILE_SHARE_WRITE,
        IntPtr.Zero,
        NativeMethods.OPEN_EXISTING,
        NativeMethods.FILE_ATTRIBUTE_NORMAL | NativeMethods.FILE_FLAG_OVERLAPPED,
        IntPtr.Zero
    );

    if (_deviceHandle.IsInvalid) {
      throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create file handle for the device.");
    }

    if (!NativeMethods.WinUsb_Initialize(_deviceHandle, out _winusbHandle)) {
      throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not initialize WinUSB.");
    }
  }

  /// <summary>
  /// Sends a control transfer OUT request to the device.
  /// </summary>
  /// <param name="requestType">The request type for the setup packet.</param>
  /// <param name="request">The request identifier.</param>
  /// <param name="value">The value for the setup packet.</param>
  /// <param name="index">The index for the setup packet.</param>
  /// <param name="data">The data payload to send. Can be null if there is no data stage.</param>
  /// <exception cref="Win32Exception">Thrown if the control transfer fails.</exception>
  public void ControlTransferOut(byte requestType, byte request, ushort value, ushort index, byte[]? data) {
    var setupPacket = new NativeMethods.WINUSB_SETUP_PACKET {
      RequestType = requestType,
      Request = request,
      Value = value,
      Index = index,
      Length = (ushort)(data?.Length ?? 0)
    };

    uint length = (uint)(data?.Length ?? 0);

    if (!NativeMethods.WinUsb_ControlTransfer(_winusbHandle, setupPacket, data, length, out _, IntPtr.Zero)) {
      throw new Win32Exception(Marshal.GetLastWin32Error(), "Control transfer failed.");
    }
  }

  /// <summary>
  /// Releases all resources used by the <see cref="WinUsbDevice"/>.
  /// </summary>
  public void Dispose() {
    if (_winusbHandle != IntPtr.Zero) {
      NativeMethods.WinUsb_Free(_winusbHandle);
      _winusbHandle = IntPtr.Zero;
    }
    _deviceHandle.Dispose();
    GC.SuppressFinalize(this);
  }
}