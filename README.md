# Half Grip: RCXD

A mod for **Half Grip Demo** that adds the **Possessed RC Car**, a Black Market module item. It takes one of the two module mounts on the dash, where Nitro, Magnet, Glue and Slow Motion go.

## How it works

RCXD needs the [Half Grip Windshield Framework](https://github.com/dufsao189/HalfGripWindshieldFramework), which makes your car's windows real glass.

1. **Open a window.** Wind a front window down with the crank on its door, or shoot the glass out. Shooting out your own glass costs your car 5 HP per window.
2. **Throw the car out.** Pull the RC car out of its crate on the dash, then:
   - let go of it over an open side window,
   - fling it up off the top of the screen, fast, and it goes over your shoulder and out of the open rear window,
   - or let go of it gently on the rear-view mirror, and it drops out of the open rear window you see there.

   Closed glass knocks it back. Dropped anywhere else, it goes back in the crate.
3. **It hunts.** Outside, it drives itself at the nearest enemy driver, leading them a little. With no enemy in range it drives down the track until it finds one.
4. **It blows up on contact** with any car and wrecks everything in the blast. That includes **your own car** once it has been out for 0.75 s, so don't drive into it.
5. **It has 1 HP.** One bullet from any gun kills it, yours or an enemy's.

You get one RC car per race by default. It is about the size of a car's wheel, which makes it hard to see and hard to shoot.

## Install

You need [BepInEx 5](https://github.com/BepInEx/BepInEx), [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 or newer, and the [Windshield Framework](https://github.com/dufsao189/HalfGripWindshieldFramework) in the game.

Copy the `RCXD` folder into `BepInEx/HalfGripMods/` in the game folder, so you end up with `BepInEx/HalfGripMods/RCXD/mod.json`. HalfGripTools compiles the mod the next time the game starts. There is no DLL to download.

To try it straight away: enable cheats (open Settings, type `pirgflah`, Cheats tab), open the console with backtick, and give yourself the item with `giveitem possessed_rc_car`.

## Settings

All the numbers are in `BepInEx/config/halfgrip.rcxd.cfg`.

| Setting | Default | |
|---|---|---|
| Item / Cost | 50 | Shop price (the Vampire Volver is 50) |
| Item / CarsPerRace | 1 | RC cars per race |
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
- The windows, cranks and glass are the Windshield Framework's; its settings are in `halfgrip.windshield.cfg`.
- All the art and sounds are drawn and synthesised in code. The mod ships no image or audio files.

## The code

Plain C# in [`RCXD/src`](RCXD/src), compiled by HalfGripTools when the game starts:

- `RcItem.cs`: the item, cloned from the game's Magnet.
- `Cockpit.cs`: the crate and the toy you throw.
- `WindshieldShim.cs`: the Windshield Framework's shim, copied unchanged from its repo.
- `RcCar.cs`: the RC car on the road: driving, homing, the blast, being shot.
- `Patches.cs`: lets the player's and enemies' bullets hit the RC car.
- `Models.cs`, `Art.cs`, `Sfx.cs`: the 3D model, effects, pictures and sounds.

Compile-check without starting the game: `dotnet build tools/Check.csproj` (add `-p:GameDir=...` if the game isn't at the Linux Steam default).

## License

MIT, see [LICENSE](LICENSE).
