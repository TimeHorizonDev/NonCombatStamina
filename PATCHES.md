# Harmony patches

NonCombatStamina uses transpilers to swap the game's `UseStamina` call, or the jump ground check, for a small helper. If a call can't be found, that method stays vanilla and a `Compatibility:` warning is logged. Combat detection uses prefix and postfix hooks. There are no finalizers.

Jötunn sends the admin-only settings and, when both sides have the mod, checks that the major and minor versions match. It has no hook for stamina use or the jump ground check, so those stay plain Harmony patches.

## What Jötunn does

| Piece of work | How |
| --- | --- |
| Synced settings | `ConfigurationManagerAttributes.IsAdminOnly` on `Enable Unlimited Stamina`, `Combat Grace Seconds`, `Ground Tolerance`, and every Advanced toggle. `SynchronizationManager` sends the server's values. Writing the synced value raises `SettingChanged`, which recomputes the cached ground tolerance. |
| Who can change them | A server admin. The server drops a change from anyone else. |
| Vanilla server | `[SynchronizationMode(AdminOnlyStrictness.IfOnServer)]`. When the server does not run this mod, those entries stay local, so each player's own config still applies. |
| Version check | `[NetworkCompatibility(CompatibilityLevel.VersionCheckOnly, VersionStrictness.Minor)]`. Checked only when both sides have the mod. A different patch is allowed. A vanilla client can join, and a client with the mod can join a vanilla server. |
| Dedicated server | Config is bound so the server can send it. Gameplay patches are not applied. The server loads no assets. |

| Target | Hook | Why |
| --- | --- | --- |
| `Player.CheckRun` | Transpiler | Swap `UseStamina` so running can be free out of combat. |
| `Player.OnSneaking` | Transpiler | Swap `UseStamina` so sneaking can be free out of combat. |
| `Player.OnJump` | Transpiler | Swap `UseStamina` so jumping can be free out of combat. |
| `Player.UpdateStats` | Transpiler | Swap the encumbered `UseStamina` call so encumbered movement can be free out of combat. |
| `Player.OnSwimming` | Transpiler | Swap `UseStamina` so swimming can be free out of combat when that setting is on. |
| `Player.UpdatePlacement` | Transpiler | Swap both build `UseStamina` calls so placing and removing pieces can be free out of combat. |
| `Attack.Update` | Transpiler | Swap `UseStamina` so axe and pickaxe swings can be free out of combat. Sneak attacks still cost stamina. |
| `SE_Stats.UpdateStatusEffect` | Transpiler | Swap `UseStamina` so Feather-fall sprint drain can be skipped when that setting is on. |
| `Sadle.UpdateRiding` | Transpiler | Swap the mount run `UseStamina` call so riding can be free out of combat. Mount swimming is unchanged. |
| `Character.Jump` | Transpiler | Swap only the `IsOnGround()` check in `Jump` for a short coyote-time window, so downhill jumps are more reliable. Other ground checks stay vanilla. |
| `Player.UpdateStats` | Postfix | Refresh combat-state signals used by the stamina helpers. |
| `Character.ApplyDamage` | Prefix | Count incoming damage (except fall damage) as combat. |
| `Character.Damage` | Prefix | Count damage you deal as combat. |
| `Humanoid.StartAttack` | Prefix | Count starting an attack as combat, and keep sneak-attack stamina vanilla. |
