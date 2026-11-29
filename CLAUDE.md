# CLAUDE.md

RCXD (mod id `rcxd`): a HalfGripTools source mod for Half Grip Demo adding the Possessed RC Car, a Black Market module item (item id `rcxd.car`; `giveitem possessed_rc_car`). The game compiles `RCXD/src/*.cs` at startup (C# 10, no DLL shipped). `RCXD/` is the folder players install.

- Compile check: `dotnet build tools/Check.csproj`. Test: copy `RCXD/` (and the framework's `Windshield/`) into `BepInEx/HalfGripMods/`, read `RCXD:` lines in `BepInEx/LogOutput.log`.
- Windows, cranks, glass and throw detection belong to the [Windshield Framework](https://github.com/dufsao189/HalfGripWindshieldFramework) (required). `RCXD/src/WindshieldShim.cs` is a verbatim copy of its `shim/WindshieldShim.cs`: re-copy it when the framework's API version changes, and never edit it here.
- The item is cloned from the Magnet (`GenericUpgrade`, `MountSlot.Module`). Its `interiorPrefab` is a template under an inactive DontDestroyOnLoad holder, so only the game's copies on a mount run `RcBox`.
- The RC car is not a physics body: bullets reach it through the `Gun.FireRay` / `EnemyGun.FireRay` prefixes and `RcCar.HitBy`.
- Refills: `RcBox` listens with `EffectCharge.Listen(this, EffectKind.Other, Refill)` (the game's `EffectRefill` signal, sent by road `EffectDrop` boxes and the dev console's `refill`). An empty crate takes it and `Summon()`s a toy with the fire coroutine; a full crate returns 0 so the refill goes to other items. Config `Item / RefillBoxes`.
- Do nothing while `Net.InRoom`. Never change the item id after a release, because saves store it.
- Release: bump `RCXD/mod.json` version, push `main`, zip `RCXD/` plus the current framework `Windshield/` (both at the top level, built with Python zipfile) as `RCXD-<ver>.zip`, `gh release create v<ver> --latest`. The installer downloads the latest release's tag, not `main`.
