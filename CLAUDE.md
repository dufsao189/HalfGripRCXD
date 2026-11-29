# CLAUDE.md

RCXD: a HalfGripTools source mod for Half Grip Demo that adds the Possessed RC Car (Black Market module item, id `rcxd.car`). The game compiles `RCXD/src/*.cs` at startup (C# 10, no DLL shipped). `RCXD/` is the folder players install into `BepInEx/HalfGripMods/`.

- Compile check: `dotnet build tools/Check.csproj`.
- Test: copy `RCXD/` into the game, `giveitem possessed_rc_car` (cheats on), read `BepInEx/LogOutput.log` (lines tagged `RCXD:`).
- The item is cloned from the Magnet (`GenericUpgrade`, `MountSlot.Module`); its `interiorPrefab` is a template GameObject under an inactive DontDestroyOnLoad holder, so only the game's copies on a mount run `RcBox`.
- Windows, cranks and glass shooting live in the Windshield Framework (~/.local/src/HalfGripWindshieldFramework, mod id `windshield`, required in mod.json). RCXD registers its toy through `RCXD/src/WindshieldShim.cs`, a verbatim copy of the framework's `shim/WindshieldShim.cs`: re-copy it when the framework's API version changes.
- Cockpit parts live in the module mount's local XY plane (the plane `Grabbable` works in).
- The RC car is not a physics body; shots reach it through the `Gun.FireRay` / `EnemyGun.FireRay` prefixes and `RcCar.HitBy`.
- Do nothing while `Net.InRoom`.
- Never change the item id after a release: saves store it.
- Repo name on GitHub: `HalfGripRCXD` (title "Half Grip: RCXD"). Not published yet.
