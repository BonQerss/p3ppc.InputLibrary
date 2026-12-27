# Persona 3 Portable Input Library

A Reloaded-II library mod that shares Persona 3 Portable's keyboard and controller input with other mods, and lets them take a button so the game never sees it.

It does nothing on its own. Install it when a mod lists it as a dependency.

## How it works

The library hooks the function where P3P applies its keybinds. Keyboard and controller input come through as the same game button flags, so mods follow the player's own keyboard layout. Physical keys aren't reported.

| Button | Value | | Button | Value |
| --- | --- | --- | --- | --- |
| Select | `0x0001` | | L2 | `0x0100` |
| L3 | `0x0002` | | R2 | `0x0200` |
| R3 | `0x0004` | | L1 | `0x0400` |
| Start | `0x0008` | | R1 | `0x0800` |
| Up | `0x0010` | | Triangle | `0x1000` |
| Right | `0x0020` | | Circle | `0x2000` |
| Down | `0x0040` | | Cross | `0x4000` |
| Left | `0x0080` | | Square | `0x8000` |

They're also available as the `InputType` enum.

## Using it in a mod

1. Add the package:

   ```xml
   <PackageReference Include="p3ppc.InputLibrary.Interfaces" Version="2.0.0" />
   ```

2. Add `p3ppc.InputLibrary` to `ModDependencies` in your `ModConfig.json`, so it loads first. To let Reloaded-II download it for players, also add it to `PluginData.GameBananaDependencies`:

   ```json
   "GameBananaDependencies": {
     "IdToConfigMap": {
       "p3ppc.InputLibrary": {
         "Config": { "ItemType": "Mod", "ItemId": 744616 },
         "ReleaseMetadataName": "p3ppc.InputLibrary.ReleaseMetadata.json"
       }
     }
   }
   ```

3. Get the controller and subscribe:

   ```csharp
   using p3ppc.InputLibrary.Interfaces;

   if (context.ModLoader.GetController<IInputHook>()?.TryGetTarget(out var input) == true)
   {
       _input = input;
       _input.OnInput += OnInput;
   }
   ```

## The API

```csharp
public interface IInputHook
{
    event OnInputEvent OnInput;
    void Consume(int buttons);
    int Held { get; }
}

public delegate void OnInputEvent(int input, bool risingEdge, bool keyboard);
```

- `OnInput` fires when a device's buttons change. `input` is everything that device holds now, `risingEdge` is true unless that's nothing, and `keyboard` says which device it was. Holding a button doesn't repeat the event.
- `Consume(buttons)` hides those buttons from the game until they're released. Call it from inside `OnInput` and the game won't see the press at all.
- `Held` is what the keyboard and controller hold together.

To react to a fresh press, keep the last mask per device:

```csharp
private int _keyboard, _controller;

private void OnInput(int input, bool risingEdge, bool keyboard)
{
    ref int last = ref keyboard ? ref _keyboard : ref _controller;
    int pressed = input & ~last;
    last = input;

    if ((pressed & (int)InputType.R2) != 0)
    {
        _input.Consume((int)InputType.R2);
        // ...
    }
}
```

`OnInput` runs while the game reads the pad, so keep it short and leave the real work to your own game hooks.

## Credits

- seyleonhart, for `p4g64.InputLibrary64`, which this started as a port of
- rirurin, for the original Input Library

## License

MIT. See [LICENSE](LICENSE).
