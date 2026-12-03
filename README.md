# Nobody Mobile eShop

Open the game's **My Shop** dashboard from the phone in **Nobody - The Turnaround**. The purple **eShop** icon opens the same shop you use on the PC at home. The orange **dBay** phone app still opens Goods and My orders for stock purchases.

## Install and use

1. Install [BepInEx 6 IL2CPP](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html) on a Windows copy of the game and run it once to generate the interop files.
2. Close the game and back up your save.
3. Download `NobodyMobileEShop-v1.0.0.zip` from [Releases](https://github.com/Nobody221126/NobodyMobileEShop/releases/tag/v1.0.0) and extract it into the game folder.
4. Check that the plugin is at `BepInEx/plugins/NobodyMobileEShop.dll`.
5. Load your save and tap the purple **eShop** icon on the phone's home screen.

The shortcut requires an active online shop and the game's PC dBay item check. It lets you open that shop away from home. To uninstall, close the game and remove `NobodyMobileEShop.dll`.

## Compatibility and testing

Tested on Windows with BepInEx `6.0.0-be.791` and the game build whose `GameAssembly.dll` SHA-256 begins with `881f05823ff3`. [Ship All](https://github.com/Nobody221126/NobodyOrderAutomation) is optional. A combined test used Ship All 1.1.0.

The sandbox checks covered opening My Shop from both routes, the daily announcement, a Fund withdrawal, approval of one return, a one-hour livestream, and reopening eShop after a Ship All batch. The original dBay Goods and My orders views were also checked. Staff training was not separately tested. Game updates may change the interop APIs.

For a bug report, include your game build, BepInEx and mod versions, steps to reproduce, and the relevant lines from `BepInEx/LogOutput.log`. Omit personal information and save data.

## Build from source

Use .NET 8 SDK and a game installation that already has generated BepInEx IL2CPP interop assemblies:

```powershell
.\build.ps1 -GameDir 'X:\Path\To\Nobody'
```

The test harness runs on .NET 8, and the plugin targets .NET 6. Game files, BepInEx, and generated interop assemblies are supplied by the user's installation.

## Source, license, and third parties

The source is public for inspection and auditing. The [Source-Available License](LICENSE) permits personal, non-commercial use of official releases and private local modifications. Redistribution, re-uploading, monetization, and public release of modified versions require prior written permission from Nobody221126.

See the [third-party notices](THIRD_PARTY_NOTICES.md) for the licenses of BepInEx and Il2CppInterop and for the game and Unity notices.

## Development

OpenAI Codex generated substantial portions of the plugin code, tests, and documentation and assisted with debugging. The phone artwork is an original graphic drawn programmatically for this mod. The human author specified and tested the feature in-game.

This is an unofficial community mod, with no affiliation to the developers or publishers of Nobody - The Turnaround, Unity, or BepInEx.
