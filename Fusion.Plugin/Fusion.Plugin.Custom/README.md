# Fusion.Plugin.Custom

Custom Fusion server plugin project. This is where you add your server-side game logic.

## Structure

- `Core/` — base partial classes (`CustomPlugin`, `CustomPluginFactory`, `CustomServer`). These wire up the Fusion plugin lifecycle and provide partial methods as extension points. Avoid modifying these directly — use partial classes instead.
- `Config/` — `plugin.config` (Photon plugin configuration), `log4net.config` (logging), and your Photon `.license` file.
- `Properties/launchSettings.json` — launch profile that starts the local Photon Server.

## How to Extend

All core classes are `partial`. Create new `.cs` files and implement the partial methods:

```csharp
namespace Fusion.Plugin;

partial class CustomServer {
  partial void CreateRunnerUser(NetworkProjectConfig config, NetAddress address, INetSocket socket, ref NetworkRunner result) {
    // your custom runner setup
  }
}
```

## Dependencies

- `Fusion.Plugin.Types` (project reference) — generated types from Unity
- Fusion runtime binaries from `../Lib/$(Configuration)/` (via `Fusion.Plugin.Dependencies.props`)
- Photon Server plugin SDK (`PhotonHivePlugin`, `Photon.Plugins.Common`) from `../Photon.Server/`
