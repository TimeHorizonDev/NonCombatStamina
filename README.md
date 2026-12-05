# NonCombatStamina

NonCombatStamina gives you unlimited stamina while you are out of combat, so running, jumping, sneaking, riding, chopping, mining, and building stay fluid. Combat still uses stamina as usual. Individual actions can be toggled, and a short grace window keeps stamina in play after a fight.

Jumping on uneven terrain is a little more forgiving, which helps at higher run speeds.

## Features

- **Out-of-combat stamina.** While you are out of combat, these stamina costs are skipped when their setting is on:
  - Running (on by default)
  - Sneaking (on by default)
  - Jumping (on by default)
  - Moving while encumbered (on by default)
  - Running on your mount, when you are the rider (on by default)
  - Using tools (Axe, Pickaxe) to chop or mine (on by default)
  - Placing and removing pieces (on by default)
  - Swimming (off by default)
  - Sprinting while gliding with Feather fall, such as the Feather Cape (off by default)
- **Sneak attacks use vanilla stamina.** Any attack started while crouched uses stamina as usual.
- **Combat detection with a grace window.** You count as in combat while any of these is happening, and for `Combat Grace Seconds` (default 4) afterwards:
  - A creature has sensed or targeted you, including fleeing animals such as deer.
  - You are blocking or drawing a bow.
  - You take damage of any kind except fall damage: hits from creatures or players, fire, poison, smoke, Ashlands lava, drowning, freezing and other environmental damage.
  - You damage a creature or another player.
- **Jump coyote time.** When running downhill or over small bumps, the Ground Tolerance setting lets you still jump for a short time after leaving the ground. This only changes the jump check for your own character.
- **Attacks still need stamina.** You need enough stamina to start an attack, and with an empty bar you can run again once a little stamina has returned. The same applies to your mount.
- **Tool swings follow the weapon skill.** Free axe and pickaxe swings include any weapon that uses the Axes or Pickaxes skill, so battleaxes swing free out of combat too.

## Installation

- **Mod manager (recommended):** install with Gale or r2modman. BepInExPack Valheim is required.
- **Manual:** install BepInExPack Valheim, then copy `NonCombatStamina.dll` into `BepInEx/plugins`.
- **Server (optional):** install it on the dedicated server too if you want the server to control the settings. See [Server setup](#server-setup).

## Configuration

The config file is `BepInEx/config/TimeHorizon.NonCombatStamina.cfg`, created on first launch. Settings are in the `[General]` and `[Advanced]` sections and can be changed in game with a configuration manager; changes apply immediately. The Advanced settings are hidden by default in Configuration Manager until you show advanced settings.

| Setting | Default | Synced | Description |
| --- | --- | --- | --- |
| `Lock Configuration` | `true` | Server controls it | Set on the server. When on, the server's values are enforced and only server admins can change them. When off, players can change the synced settings in game and the change applies to everyone on the server. |
| `Enable Unlimited Stamina` | `true` | Yes | Enable unlimited stamina when out of combat. Individual actions are controlled in the Advanced section. |
| `Combat Grace Seconds` | `4` | Yes | Seconds after the last combat signal before stamina becomes unlimited again (0 to 60). |
| `Ground Tolerance` | `Loose` | Yes | Allow a jump to trigger after losing ground contact for a short duration. `Default` = vanilla 0.2 s, `Loose` = 0.3 s, `Looser` = 0.4 s, `Loosest` = 0.5 s. |

`[Advanced]` settings only apply when `Enable Unlimited Stamina` is on and you are out of combat:

| Setting | Default | Synced | Description |
| --- | --- | --- | --- |
| `Free Stamina While Running` | `true` | Yes | When on, running costs no stamina while out of combat. When off, running uses vanilla stamina. Sprinting while gliding with Feather fall is controlled by `Free Stamina While Floating`. |
| `Free Stamina While Sneaking` | `true` | Yes | When on, sneaking costs no stamina while out of combat. When off, sneaking uses vanilla stamina. |
| `Free Stamina While Jumping` | `true` | Yes | When on, jumping costs no stamina while out of combat. When off, jumping uses vanilla stamina. |
| `Free Stamina While Encumbered` | `true` | Yes | When on, moving while encumbered costs no stamina while out of combat. When off, encumbered movement uses vanilla stamina. |
| `Free Stamina While Swimming` | `false` | Yes | When on, swimming costs no stamina while out of combat. When off (the default), swimming uses vanilla stamina. |
| `Free Stamina While Floating` | `false` | Yes | When on, sprinting while gliding with Feather fall (the Feather Cape) costs no stamina while out of combat. When off (the default), that stamina is charged as in vanilla. |
| `Free Stamina While Riding` | `true` | Yes | When on, running on your mount costs no stamina while you are the rider and out of combat. Mount swimming uses vanilla stamina. |
| `Free Stamina While Using Tools` | `true` | Yes | When on, axe and pickaxe swings cost no stamina while out of combat. Sneak attacks always use vanilla stamina. |
| `Free Stamina While Building` | `true` | Yes | When on, placing and removing pieces costs no stamina while out of combat. |

## Server setup

The mod works on your client alone. Install it on a dedicated server as well if you want the server to set and enforce the rules for everyone. Config sync uses [ServerSync](https://github.com/blaxxun-boop/ServerSync), which is built into `NonCombatStamina.dll`; there is nothing extra to install.

1. Install NonCombatStamina on the server the same way as on a client (`BepInEx/plugins`). On a dedicated server it hosts the settings.
2. Start the server once to create `BepInEx/config/TimeHorizon.NonCombatStamina.cfg`, then stop it and edit the values. For example, `Combat Grace Seconds = 10` for a longer grace window, or `Enable Unlimited Stamina = false` to switch the mod off for everyone.
3. Leave `Lock Configuration = true` (the default) to enforce the values. Start the server.

What players see:

- **Server with the mod, locked:** when a player with the mod joins, the server's values are used for `Enable Unlimited Stamina`, `Combat Grace Seconds`, `Ground Tolerance` and the Advanced section toggles. Those settings are locked in game for regular players; server admins (listed in `adminlist.txt`) can change them, and their changes go to everyone. Each player's own config file stays as it is and applies again after they leave.
- **Server with the mod, unlocked:** players still receive the server's values on join, but anyone can change the synced settings in game, and the change is sent to the server and every connected player.
- **Server running vanilla:** each player's own config applies.
- **Player on a vanilla client:** can join a server that runs the mod and plays with vanilla stamina.
- **Version check:** when both sides run the mod, each must meet the other's minimum compatible version. This release still works with 1.0.1. A mismatch disconnects the player with a message naming the version needed.
- **Hosting from the game (no dedicated server):** the host's own settings are sent to the other players, and the host plays with the mod as usual.

## Compatibility

- **Client and server.** Install it on your own game. Installing it on the server is optional and adds config sync and locking (see [Server setup](#server-setup)).
- **Works on vanilla servers.** Stamina is handled on your client (and on your mount while you ride it), so the server can run without the mod.
- **Optional for players.** A server running the mod controls the settings for players who have it. Other players can join and use vanilla stamina.
- **Other stamina or movement mods.** NonCombatStamina adjusts the game's stamina checks for movement, tools, building, riding, and jumping. Another mod that also changes those same checks may overlap. If a check this mod expects is missing, that action stays vanilla and a Compatibility warning is written to `BepInEx/LogOutput.log`.
- **AzuAreaRepair.** Azumatt's AzuAreaRepair works alongside this mod. Repairs use their normal stamina cost.

## More mods by TimeHorizon

<!-- pack:more-mods -->
- **Varða Skyroads** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/VardaSkyroads), [GitHub](https://github.com/TimeHorizonDev/VardaSkyroads)): a fixed network of guarded, rune-carved cairns; defeat a stone's guard, rise up its beam, and fly to the stones you know.
- **ForsakenAnywhere** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/ForsakenAnywhere), [GitHub](https://github.com/TimeHorizonDev/ForsakenAnywhere)): build an Eikthyr offering altar and Forsaken trophy stones anywhere, for random-spawn playthroughs.
- **KeepQuickbar** ([Hexium](https://valheim.hexium.gg/mods/TimeHorizon/KeepQuickbar), [GitHub](https://github.com/TimeHorizonDev/KeepQuickbar)): keep your whole quickbar on death when the world keeps equipped items.
<!-- /pack:more-mods -->

## Building from source

This project targets .NET Framework 4.8 and needs a Valheim install with BepInEx plus publicized `assembly_valheim` and `assembly_utils` assemblies.

1. Copy `Environment.props.example` to `Environment.props` and set `ValheimDir` (and the other paths if yours differ). `Environment.props` is git-ignored.
2. Build the Release configuration with Visual Studio or MSBuild (`msbuild NonCombatStamina.csproj /restore /p:Configuration=Release`).
3. The output is `bin\Release\NonCombatStamina.dll`, with ServerSync already merged in.
4. To build store zips, run the shared pack script from the author's tools folder next to the project (`..\Build`): `..\Build\Publish\Pack-Mod.ps1 -Mod NonCombatStamina` (Hexium and Thunderstore), or add `-Store Hexium` / `-Store Thunderstore`. This mod's packing settings are in `pack.json`. Each zip is written to `..\_Publish\TimeHorizon-NonCombatStamina-<version>-<Store>.zip`. The store README is generated at pack time with that store's links only.

If `Environment.props` is missing, the project falls back to `..\..\ValheimDev` relative to the project directory, with the usual `valheim_Data\Managed`, `publicized_assemblies`, `BepInEx\core` and `unstripped_corlib` layout.

## Bugs and suggestions

Share bug reports on [Issues](https://github.com/TimeHorizonDev/ValheimMods/issues) and ideas on [Discussions](https://github.com/TimeHorizonDev/ValheimMods/discussions).

## License

NonCombatStamina is released under the MIT License. See [LICENSE](LICENSE).

This package includes [ServerSync](https://github.com/blaxxun-boop/ServerSync) by blaxxun-boop, licensed under MIT No Attribution (MIT-0). The license text is in `libs/ServerSync.LICENSE.txt`. ServerSync is merged into `NonCombatStamina.dll` at build time.
