# Turki Control

**Use a PS5 DualSense controller in Windows games that expect an Xbox 360 controller.** Turki Control reads USB or Bluetooth input and maps sticks, triggers, the D-pad and buttons to a virtual Xbox 360 controller using ViGEmBus. The mapping runs locally, with no account, server or database.

**تركي كنترول** يحوّل مدخلات يد بلايستيشن 5 إلى يد Xbox 360 افتراضية على ويندوز. شبّك اليد بالسلك أو بالبلوتوث، شغّل البرنامج واضغط أي زر. إذا كان التعريف غير موجود، راجع طلب تثبيته أولًا.

## [Download TurkiControl.exe for Windows x64](https://github.com/Hxaal/TurkiControl/releases/download/v0.2.4/TurkiControl.exe)

1. Use Windows x64 with .NET Framework 4.8. Download the executable under Releases. The source archives are for developers.
2. Connect your DualSense via USB or pair it in Windows Bluetooth settings.
3. Launch TurkiControl.exe. If ViGEmBus is missing, the app offers to run its bundled installer. Installing the driver requires administrator approval. Declining leaves virtual output unavailable.
4. Press a controller button and keep the app open. Check the virtual controller in Windows Game Controllers (joy.cpl) before opening a game.

If a game registers two inputs, close other remappers or disable duplicate input mapping in the game. Compatibility varies. Check the rules of your game before using virtual input.

## Security and limitations

The application executable is unsigned. Compare its SHA-256 against the release notes before running. The bundled driver installer is signed by Nefarius Software Solutions e.U. ViGEmBus is retired and no longer maintained. Review the risks of installing an unsupported driver before approving setup.

The application extracts its dependencies under the current user's local application data folder and checks their SHA-256 hashes. The diagnostic report can be copied locally with consent. No telemetry or online activation is included.

This release passed 12 synthetic report mapping tests. Physical USB and Bluetooth hardware, driver installation and games were not tested for this release.

## Build from source

On Windows x64, create a local vendor folder alongside build.cmd. Supply these unmodified inputs. The build does not download dependencies.

| File inside vendor | Source | SHA-256 |
| --- | --- | --- |
| Nefarius.ViGEm.Client.dll | [NuGet 1.21.256](https://www.nuget.org/packages/Nefarius.ViGEm.Client/1.21.256), lib/netstandard2.0 | 4458301000B732D115521E99F9936F4EDB70D6CEB3036EF158715E0E6B8902E0 |
| ViGEmBus_1.22.0.exe | [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0) | 89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A |

Run **build.cmd** from Command Prompt. It uses the .NET Framework C# compiler, embeds the two dependencies and NOTICE.txt, then runs the test mode without installing a driver. Use dist/TurkiControl.exe only after the build passes.

## Attribution

Independent compatibility project. Sony, PlayStation, DualSense, Microsoft and Xbox names identify compatible products. No affiliation or endorsement is implied. See [NOTICE.txt](NOTICE.txt) for third-party licenses. These licenses apply to the named components only.
