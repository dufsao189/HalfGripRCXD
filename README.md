# Half Grip: RCXD

<img src="RCXD/icon.png" width="96" align="right" alt="RCXD icon">

A mod for **Half Grip Demo** that adds the **Possessed RC Car**, a Black Market module item. It takes one of the two module mounts on the dash, where Nitro, Magnet, Glue and Slow Motion go.

## How it works

RCXD works best with [Windshield](https://github.com/dufsao189/HalfGripWindshield), which makes your car's windows real glass, so you can throw the RC car out of one. Without Windshield, you right-click the car instead (see [Without Windshield](#without-windshield)).

1. **Open a window.** Wind a front window down with the crank on its door, or shoot the glass out. Shooting out your own glass costs your car 5 HP per window.
2. **Throw the car out.** Pull the RC car out of its crate on the dash, then:
   - let go of it over an open side window,
   - fling it up off the top of the screen, fast, and it goes over your shoulder and out of the open rear window,
   - or let go of it gently on the rear-view mirror, and it drops out of the open rear window you see there.

   Closed glass knocks it back. Dropped anywhere else, it goes back in the crate.
3. **It hunts.** Outside, it drives itself at the nearest enemy driver, leading them a little. With no enemy in range it drives down the track until it finds one.
4. **It blows up on contact** with any car and wrecks everything in the blast. That includes **your own car** once it has been out for 0.75 s, so don't drive into it.
5. **It has 1 HP.** One bullet from any gun kills it, yours or an enemy's.

### Without Windshield

If Windshield isn't installed, there are no windows to throw it from: **right-click the RC car** in its crate (or while you're holding it) and it's out on the road just ahead of your car, going a little faster than you. From there it hunts and blows up the same way. With Windshield installed, right-clicking does nothing and you throw it out of a window. The `Item / Launch` setting can choose either way regardless.

You get one RC car per race by default. It is about the size of a car's wheel, which makes it hard to see and hard to shoot.

The crate stays on the dash once the car is gone. **Pick up a refill box** on the road and a new RC car is summoned into it, rising out of the crate in a burst of fire. A crate that still has its car leaves the refill for your other items. To try it without hunting for a box, type `refill` in the game's dev console (needs cheats on).

## Install

You need [BepInEx 5](https://github.com/BepInEx/BepInEx) and [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 or newer. **[Windshield](https://github.com/dufsao189/HalfGripWindshield)** is recommended, for throwing the car out of a window; without it you right-click the car instead. The [HalfGripMods installer](https://github.com/4l3x4nd3r0/HalfGripMods) sets up BepInEx and HalfGripTools for you.

**With the HalfGripMods installer (Windows):** press **+ ADD** and paste both links, one at a time (or just the second, to play without Windshield):

```
https://github.com/dufsao189/HalfGripWindshield
```
```
https://github.com/dufsao189/HalfGripRCXD
```

**By hand (Windows, Linux, Steam Deck):** download `RCXD-<version>.zip` from the **[Releases page](https://github.com/dufsao189/HalfGripRCXD/releases/latest)**. It includes Windshield (leave the `Windshield` folder out to play without it). Unzip it into `BepInEx/HalfGripMods/` in the game folder, and you should end up with `BepInEx/HalfGripMods/RCXD/mod.json` and `BepInEx/HalfGripMods/Windshield/mod.json`. HalfGripTools compiles both the next time the game starts, so there's no DLL to download.

To update, replace the folders with the ones from the newest zip. To remove the mod, delete the `RCXD` folder, or switch it off in the game's mod manager.

The item turns up in the shop's Black Market. To try it straight away, enable cheats (open Settings, type `pirgflah`, Cheats tab), open the console with backtick, and give yourself the item with `giveitem possessed_rc_car`.

## Settings

All the numbers are in `BepInEx/config/halfgrip.rcxd.cfg`.

| Setting | Default | |
|---|---|---|
| Item / Cost | 50 | Shop price (the Vampire Volver is 50) |
| Item / CarsPerRace | 1 | RC cars per race |
| Item / Launch | Auto | `Auto`: thrown out of a window with Windshield installed, right-click without it. `Throw`: always by window (needs Windshield). `RightClick`: always by right-click |
| Item / RefillBoxes | true | A refill box picked up in a race summons a new RC car into an empty crate |
| RC Car / Size | 1.5 | Length in game units (a wheel is about 1.5 across) |
| RC Car / MaxSpeed | 130 | Units per second (cars top out near 100) |
| RC Car / Acceleration | 90 | Speed gained per second |
| RC Car / TurnRate | 200 | Degrees per second, doubled when closing in |
| RC Car / SeekRange | 400 | It goes for the nearest enemy within this distance |
| RC Car / Lifetime | 30 | Seconds before it goes off on its own |
| RC Car / BlastRadius | 6 | Cars within this distance are hit |
| RC Car / EnemyDamage | 9999 | Damage to enemies in the blast (wrecks any driver) |
| RC Car / PlayerDamage | 9999 | Damage to your car in the blast (wrecks it unless an item saves you) |
| RC Car / ArmTime | 0.75 | Seconds before it can hit your own car |
| RC Car / ShotDetonates | false | On: a shot sets off the full blast instead of just killing it |

## Good to know

- It does nothing in Multiplayer rooms.
- The windows, cranks and glass are Windshield's; its settings are in `halfgrip.windshield.cfg`. RCXD finds Windshield while the game runs, so it doesn't need it to load.
- All the art and sounds are drawn and synthesised in code. The mod ships no image or audio files.

## The code

Plain C# in [`RCXD/src`](RCXD/src), compiled by HalfGripTools when the game starts:

- `RcItem.cs`: the item, cloned from the game's Magnet.
- `Cockpit.cs`: the crate and the toy you throw (or right-click).
- `WindshieldShim.cs`: Windshield's shim, copied unchanged from its repo.
- `RcCar.cs`: the RC car on the road: driving, homing, the blast, being shot.
- `Patches.cs`: lets the player's and enemies' bullets hit the RC car.
- `Models.cs`, `Art.cs`, `Sfx.cs`: the 3D model, effects, pictures and sounds.
- `art/make_icon.py`: draws the mod's icon.

Compile-check without starting the game: `dotnet build tools/Check.csproj` (add `-p:GameDir=...` if the game isn't at the Linux Steam default).

## License

MIT, see [LICENSE](LICENSE).
