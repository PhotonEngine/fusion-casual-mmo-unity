## Introduction

This project is both the target of export from Unity (types, prefabs, scenes) and a place where custom logic can be implemented.

## Working with the code

### Partial types

All exported types are declared as partial, so plugin logic can be implemented in another partial declarations such as:

```csharp
namespace Foo;

// assumes there is an exported type Foo.Enemy and it has Health property and parameterless RPC_Kill.
partial class Enemy {
  const int MaxHealth = 100;
  
  public override void FixedUpdateNetwork() {
    // ensure health stays within range
    if (Health > MaxHealth) {
      Health = MaxHealth;
    }
  }
  
  partial void RPC_Kill(ref RpcInfo info) {
    // ensure RPC is only passed to clients if conditions are right
    if (Health > 0) {
      info.Cancel();
      return;
    }
    ...
  }
}
```

### Linked scripts

Files can also be linked straight from the Unity project. If a .cs file has `FusionPluginInclude` label applied, it will be included *as is* in this project. In this case:
- `[Networked]` properties need to be included in `#if !FUSION_PLUGIN` scope
- RPCs can be only included as-is if they have `[PluginCodeExportSettings]` attribute and their last parameter is as follows: `RpcInfo info = default`. Otherwise, follow same rules as with `[Networked]` properties.

```csharp
namespace Foo {
  public class Enemy : NetworkBehaviour {
    const int MaxHealth = 100;
  
#if !FUSION_PLUGIN
    [Networked] public int Health { get; set; }
#endif
    
    public override void FixedUpdateNetwork() {
      // will execute both for clients and for the plugin
      if (Health > MaxHealth) {
        Health = MaxHealth;
      }
    }
    
    [Rpc, PluginCodeExportSettings(PluginExportOptions.Export)]
    public void RPC_Kill(RpcInfo info = default) {
#if FUSION_PLUGIN
      if (Health > 0) {
        info.Cancel();
        return;
      }
#endif
      ...
    }
  }
}
```

### Including non-networked types

Non-networked structs and enums will be included in the generated file if they have `[PluginCodeExportSettings]` attribute. If fields and auto-properties of structs are to be included, also mark them with the same attribute.

```csharp
namespace Foo {
  [PluginCodeExportSettings(PluginExportOptions.Export)]
  public struct Bar {
    [PluginCodeExportSettings(PluginExportOptions.Export)]
    public int FieldA; // will be included in the plugin-generated code
    public int FieldB; // will not be included
    
    [PluginCodeExportSettings(PluginExportOptions.Export)]
    public int PropA { get; set; } // will be included
    public int PropB { get; set; } // will not be included
  }
}
```

### Type replacements

To simplify the resulting code, following types are replaced whenever used in properties/RPC arguments:
- `NetworkObject` -> `NetworkId`
- `NetworkBehaviour` -> `NetworkBehaviourId`
- `bool` -> `NetworkBool`
- basic Unity types (`Vector2`, `Vector3`, `Vector4`, `Quaterion`, `Color`, `Color32` etc.) -> their Fusion mirror types in the `Fusion` namespace

## Network Object DB

The exporter on Unity side exports all networked prefab and scene data into `NetworkObjectDB.json` file. This file is set as an Embedded Resource, so it becomes a part of the DLL itself. To obtain a `Stream` to the data, use `GeneratedUtils.OpenNetworkObjectDBStream`.

The default deserializer is based on Newtonsoft's Json.NET.