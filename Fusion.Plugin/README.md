# Fusion Plugin SDK

SDK for building custom Photon Fusion server plugins.

## Structure

| Directory | Description |
|---|---|
| `Fusion.Plugin.Custom/` | Custom plugin project — your code goes here |
| `Fusion.Plugin.Types/` | Generated types and embedded NetworkObject database from Unity |
| `Lib/` | Prebuilt Fusion runtime binaries (Debug and Release) |
| `Photon.Server/` | Local Photon Server for development and testing |

## Getting Started

In Unity project:

1. Create `FusionPluginProjectSettings` asset in your Unity project.
2. Set `Plugin Sdk Path` to the path the SDK was extracted to.
3. Click `Export`

In the SDK:

1. Place your `.license` file in `Fusion.Plugin.Custom/Config`
2. Open `Fusion.Plugin.Custom.sln` in your IDE.
3. Build and run — the launch profile starts the local Photon Server with your plugin loaded.

## Extending

`CustomPlugin`, `CustomPluginFactory`, and `CustomServer` in `Fusion.Plugin.Custom/Core/` are all `partial` classes. Add your logic in separate files using partial methods:

- `CreateServerUser` — provide a custom `FusionServer` instance
- `CreatePluginUser` — provide a custom `IGamePlugin` instance
- `CreateRunnerUser` — provide a custom `NetworkRunner` instance
- `HasCustomLogicUser` — control whether custom logic is enabled

## Building

```
dotnet build -c Debug
dotnet build -c Release
```

## Running

Use the included launch profile (F5 in Visual Studio/Rider) or run the Photon Server directly:

```
Photon.Server/bin/PhotonServer.exe /run LoadBalancing
```
