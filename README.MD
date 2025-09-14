# Tool

A simple .NET console application for sending a USB control transfer command to a specified device using WinUSB.

It allows to use https://github.com/JoeC-de/ThermoVision_JoeC https://joe-c.de/software/thermovision (and maybe other things) with the Seek Nano 300 or 200

See also https://github.com/yrambler2001/seek-nano-unlock-nodejs

## 📝 Description

This tool demonstrates how to find a USB device by its Vendor ID (VID) and Product ID (PID) and send it an "OUT" control transfer using P/Invoke calls to `winusb.dll` and `setupapi.dll`.

It is designed as a clear, well-documented example for interacting with custom USB hardware on Windows without needing a complex kernel-mode driver.

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download) or later
- Windows Operating System
- A USB device associated with the WinUSB driver. You can use a tool like [Zadig](https://zadig.akeo.ie/) to replace the device's driver with `winusb.sys`.

### Building

1.  Clone the repository:
    ```sh
    git clone https://github.com/yrambler2001/seek-nano-unlock-csharp
    ```
2.  Navigate to the project directory:
    ```sh
    cd seek-nano-unlock-csharp
    ```
3.  Build the project:
    ```sh
    dotnet build --configuration Release
    ```

## 💻 Usage

Run the executable from the command line, optionally providing the Vendor ID and Product ID as hexadecimal arguments.

**Syntax:**

```sh
UsbControlTransferTool.exe <VendorID> <ProductID>
```

**Example:**

This example targets a device with VID `0x289D` and PID `0x0011`

```sh
.\bin\Release\net8.0\UsbControlTransferTool.exe 289D 0011
```

or

```sh
.\bin\Release\net8.0\UsbControlTransferTool.exe
```

If the device is found, the tool will send a predefined control transfer command.

## 🔧 Code Overview

- **Program.cs**: Handles command-line arguments and orchestrates the main application logic.
- **WinUsbDevice.cs**: A wrapper class that manages the device handle and provides methods for USB operations like `ControlTransferOut`.
- **WinUsbDeviceManager.cs**: Contains the logic for enumerating and finding WinUSB devices on the system.
- **NativeMethods.cs**: Contains all the P/Invoke signatures, constants, and structures for interacting with the native Windows APIs (`winusb.dll`, `setupapi.dll`).
