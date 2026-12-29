# NonCombatStamina

This mod retains stamina management as a combat mechanic, but frees up player stamina for other non-combat related actions, such as running, jumping, mining, etc. Stamina usage is also retained for actions that have limits built into the design, such as swimming or floating. However, these can be toggled in advanced options.

Mining or chopping without any creatures nearby would normally drain a player's stamina. Stamina recovery is very slow in vanilla so this results in the player stopping all activity during the recovery period. Sitting there doing nothing in a game is quite boring. Since this forced wait occurs frequently, players end up spending a significant amount of time doing nothing. The side-effect of this design is also that players can be jumped by fresh spawns with no stamina available to fight, creating an edge-case that we find unfair. While this can be managed by forcing yourself to stop all activity more frequently to reserve a small amount of combat stamina, it just isn't fun to play that way.

This mod incorporates existing combat detection mechanics with a grace period and allows for unlimited stamina while out of combat. Note that vanilla still has a spawn system with random elements that can produce non-stop waves of creatures to harass your peaceful mining experience. This mod cannot help with that.

Default configuration also allows for unlimited climbing while out of combat. This can improve the experience in the Mountains and Mistlands biomes. Side effect is that steep mountains can be climbed regardless of stamina pool size. If you prefer to jump from rock to rock with frequent rest periods, this can be re-enabled. The same applies to encumbered movement. There's already a time-cost and risk associated with slower movement, so I've kept that enabled by default.

It also adds a small adjustment for jump tolerance. Running across uneven terrain can produce occassional failures to jump as the player briefly loses contact with the ground. It becomes worse with mods that increase player run speed. Increase the jump tolerance further to reduce the occurance of this issue.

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

## Installation

- **Mod manager (recommended):** install with Gale or r2modman. BepInExPack Valheim and Jötunn are required.
- **Manual:** install BepInExPack Valheim and Jötunn, then copy `NonCombatStamina.dll` into `BepInEx/plugins`.
- **Server (optional):** install Jötunn and NonCombatStamina on the dedicated server too if you want the server to set the settings. See [Server setup](#server-setup).

## Configuration

The config file is `BepInEx/config/TimeHorizon.NonCombatStamina.cfg`, created on first launch. Settings are in the `[General]` and `[Advanced]` sections and can be changed in game with a configuration manager; changes apply immediately. The Advanced settings are hidden by default in Configuration Manager until you show advanced settings. On a server that runs this mod, the synced settings come from the server and only a server admin can change them. Your own file is used again after you leave.

| Setting | Default | Synced | Description |
| --- | --- | --- | --- |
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

The mod works on your client alone. Install it on a dedicated server as well if you want the server to set the rules for everyone. Jötunn is required: install Jötunn on clients and on the server. When both sides have Jötunn, they need the same Jötunn version.

1. Install Jötunn and NonCombatStamina on the server the same way as on a client (`BepInEx/plugins`). On a dedicated server it hosts the settings.
2. Start the server once to create `BepInEx/config/TimeHorizon.NonCombatStamina.cfg`, then stop it and edit the values. For example, `Combat Grace Seconds = 10` for a longer grace window, or `Enable Unlimited Stamina = false` to switch the mod off for everyone.
3. Start the server.

What players see:

- **Server with the mod:** when a player with the mod joins, the server's values are used for `Enable Unlimited Stamina`, `Combat Grace Seconds`, `Ground Tolerance` and the Advanced section toggles. Regular players cannot change those settings. A server admin (listed in `adminlist.txt`) can change them, and the change applies to everyone. Each player's own config file stays as it is and applies again after they leave.
- **Server running vanilla:** each player's own config applies.
- **Player on a vanilla client:** can join a server that runs the mod and plays with vanilla stamina.
- **Version check:** when both sides run the mod, the major and minor version must match. A different patch is allowed, so this release still works with 1.0.1. A mismatch disconnects the player and names the version that is needed.
- **Hosting from the game (no dedicated server):** the host's own settings are sent to the other players, and the host plays with the mod as usual. The host needs Jötunn as well.

## Compatibility

- **Client and server.** Install it on your own game. Installing it on the server is optional and lets the server set the synced settings (see [Server setup](#server-setup)). Jötunn is required either way.
- **Works on vanilla servers.** Stamina is handled on your client (and on your mount while you ride it), so the server can run without the mod.
- **Optional for players.** A server running the mod controls the settings for players who have it. Other players can join and use vanilla stamina.
- **Other stamina or movement mods.** NonCombatStamina adjusts the game's stamina checks for movement, tools, building, riding, and jumping. Another mod that also changes those same checks may overlap. If a check this mod expects is missing, that action stays vanilla and a Compatibility warning is written to `BepInEx/LogOutput.log`.
- **AzuAreaRepair.** Azumatt's AzuAreaRepair works alongside this mod. Repairs use their normal stamina cost.

## Building from source

This project targets .NET Framework 4.8 and needs a Valheim install with BepInEx plus publicized `assembly_valheim` and `assembly_utils` assemblies.

1. Copy `Environment.props.example` to `Environment.props` and set `ValheimDir` (and the other paths if yours differ). `Environment.props` is git-ignored.
2. Build the Release configuration with Visual Studio or MSBuild (`msbuild NonCombatStamina.csproj /restore /p:Configuration=Release`).
3. The output is `bin\Release\NonCombatStamina.dll`. Jötunn is referenced and is not copied into the DLL; players install Jötunn separately.
4. To build store zips, run the shared pack script from the author's tools folder next to the project (`..\Build`): `..\Build\Publish\Pack-Mod.ps1 -Mod NonCombatStamina` (Hexium and Thunderstore), or add `-Store Hexium` / `-Store Thunderstore`. This mod's packing settings are in `pack.json`. Each zip is written to `..\_Publish\TimeHorizon-NonCombatStamina-<version>-<Store>.zip`. The store README is generated at pack time with that store's links only.

If `Environment.props` is missing, the project falls back to `..\..\ValheimDev` relative to the project directory, with the usual `valheim_Data\Managed`, `publicized_assemblies`, `BepInEx\core`, `unstripped_corlib` and `BepInEx\plugins\ValheimModding-Jotunn` layout.

## Bugs and suggestions

Share bug reports on [Issues](https://github.com/TimeHorizonDev/ValheimMods/issues) and ideas on [Discussions](https://github.com/TimeHorizonDev/ValheimMods/discussions).

## License

NonCombatStamina is released under the MIT License. See [LICENSE](https://github.com/TimeHorizonDev/NonCombatStamina/blob/main/LICENSE).
