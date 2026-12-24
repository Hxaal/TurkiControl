# Turki Control
Offline Windows x64 DualSense to Xbox 360 controller bridge, adapted from 0.2.4. Reads USB and Bluetooth reports via Windows Raw Input and maps sticks, triggers and buttons to a virtual controller.

## Build and check
Use a .NET Framework 4.8 developer prompt in this directory.

    csc /platform:x64 /out:TurkiControl.exe Bridge.cs
    TurkiControl.exe test

The test exercises the report parser without hardware. For live output, use an existing ViGEmBus installation and place the matching trusted Nefarius.ViGEm.Client.dll beside the executable. The bridge checks the client SHA-256 before loading it. The driver and library are third-party components and are excluded.

The offline build omits the installer, server and activation code. Use Driver status to check for the driver. Hardware behavior requires separate verification.
