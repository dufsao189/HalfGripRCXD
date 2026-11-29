# Half Grip: RCXD

A mod for **Half Grip Demo** that adds the **Possessed RC Car**, a Black Market module item. It takes one of the two module mounts on the dash, where Nitro, Magnet, Glue and Slow Motion go.

## How it works

1. **Open a side window.** Each edge of the cockpit view now has a side window with a crank under it. Grab a crank and circle the cursor around it to wind the glass down (2 turns, either direction). Or shoot the glass out: it shatters, stays open for the rest of the race, and costs your car 5 HP.
2. **Throw the car out.** Pull the RC car out of its crate on the dash and let go of it over the open window, or fling it there. Closed glass bounces it back, and if you drop it anywhere else it goes back in the crate.
3. **It hunts.** Outside, it lands beside you and drives itself at the nearest enemy driver, leading them a little. With no enemy in range it drives down the track until it finds one.
4. **It blows up on contact** with any car and wrecks everything in the blast. That includes **your own car** once it has been out for 0.75 s, so don't drive into it.
5. **It has 1 HP.** One bullet from any gun kills it, yours or an enemy's.

You get one RC car per race by default. It is about the size of a car's wheel, which makes it hard to see and hard to shoot.

## Install

You need [BepInEx 5](https://github.com/BepInEx/BepInEx) and [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 or newer in the game.

Copy the `RCXD` folder into `BepInEx/HalfGripMods/` in the game folder, so you end up with `BepInEx/HalfGripMods/RCXD/mod.json`. HalfGripTools compiles the mod the next time the game starts. There is no DLL to download.

To try it straight away: enable cheats (open Settings, type `pirgflah`, Cheats tab), open the console with backtick, and give yourself the item with `giveitem possessed_rc_car`.

## Settings

All the numbers are in `BepInEx/config/halfgrip.rcxd.cfg`.

| Setting | Default | |
|---|---|---|
| Item / Cost | 50 | Shop price (the Vampire Volver is 50) |
| Item / CarsPerRace | 1 | RC cars per race |
| Windows / CrankTurns | 2 | Turns to wind a window fully down |
| Windows / OpenEnough | 0.75 | How far down a window must be to throw through it |
| Windows / ShootableWindows | true | Shooting a window shatters it |
| Windows / ShatterDamage | 5 | HP your car loses per window shot out |
| Windows / WindowWidth, WindowBottom, WindowTop, CrankHeight | 0.06, 0.40, 0.92, 0.30 | Where the windows and cranks sit, as shares of the screen |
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
- The windows are the mod's own. The game has no windows that open, so they are drawn over the edges of the view.
- All the art and sounds are drawn and synthesised in code. The mod ships no image or audio files.

## The code

Plain C# in [`RCXD/src`](RCXD/src), compiled by HalfGripTools when the game starts:

- `RcItem.cs`: the item, cloned from the game's Magnet.
- `Cockpit.cs`: the crate, the side windows, the cranks and the toy you throw.
- `RcCar.cs`: the RC car on the road: driving, homing, the blast, being shot.
- `Patches.cs`: hooks into the player's and enemies' gun shots.
- `Models.cs`, `Art.cs`, `Sfx.cs`: the 3D model, effects, pictures and sounds.

Compile-check without starting the game: `dotnet build tools/Check.csproj` (add `-p:GameDir=...` if the game isn't at the Linux Steam default).

## License

MIT, see [LICENSE](LICENSE).
