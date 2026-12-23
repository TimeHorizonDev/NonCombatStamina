using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

//#pragma warning disable CS8618

internal static class PluginDetails
{
	public const string AUTHOR = "TimeHorizon";
	public const string NAME = "NonCombatStamina";
	public const string GUID = AUTHOR + "." + NAME;
	public const string VERSION = "1.0.2";
	public const string MINIMUM_JOTUNN_VERSION = "2.30.3";
	public const string DESC = "Unlimited stamina out of combat for running, jumping, sneaking, riding your mount, and using tools.";
}

[BepInPlugin(PluginDetails.GUID, PluginDetails.NAME, PluginDetails.VERSION)]
[BepInDependency(Jotunn.Main.ModGuid, PluginDetails.MINIMUM_JOTUNN_VERSION)]
// Checked only when both sides have the mod. A different patch still connects.
[NetworkCompatibility(CompatibilityLevel.VersionCheckOnly, VersionStrictness.Minor)]
// On a server that does not run this mod, each player's own settings stay in effect.
[SynchronizationMode(AdminOnlyStrictness.IfOnServer)]
public class NonCombatStamina : BaseUnityPlugin
{
	public static readonly ManualLogSource ModLogger = BepInEx.Logging.Logger.CreateLogSource(PluginDetails.NAME);
	public static bool IsDedicatedServer => SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;

	public enum ToleranceLevel
	{
		Default = 2,
		Loose = 3,
		Looser = 4,
		Loosest = 5
	}

	private static ConfigEntry<bool> _isStaminaUnlimited;
	private static ConfigEntry<ToleranceLevel> _toleranceLevel;
	private static ConfigEntry<float> _combatGraceSeconds;
	private static ConfigEntry<bool> _freeStaminaWhileRunning;
	private static ConfigEntry<bool> _freeStaminaWhileSneaking;
	private static ConfigEntry<bool> _freeStaminaWhileJumping;
	private static ConfigEntry<bool> _freeStaminaWhileEncumbered;
	private static ConfigEntry<bool> _freeStaminaWhileSwimming;
	private static ConfigEntry<bool> _freeStaminaWhileFloating;
	private static ConfigEntry<bool> _freeStaminaWhileRiding;
	private static ConfigEntry<bool> _freeStaminaWhileUsingTools;
	private static ConfigEntry<bool> _freeStaminaWhileBuilding;
	internal const float VanillaGroundTolerance = 0.2f;
	private static float _tolerance = VanillaGroundTolerance;

	internal static bool IsUnlimitedEnabled => _isStaminaUnlimited.Value;
	internal static float CombatGraceSeconds => _combatGraceSeconds.Value;
	internal static bool FreeStaminaWhileRiding => _freeStaminaWhileRiding.Value;
	internal static bool FreeStaminaWhileUsingTools => _freeStaminaWhileUsingTools.Value;

	[HarmonyPatch(typeof(Attack), nameof(Attack.Update))]
	public static class AttackUpdatePatch
	{
		/// <summary>
		/// When not in combat, don't use stamina for mining and chopping (Axes and Pickaxes skill
		/// swings that aren't sneak attacks). Swaps "callvirt UseStamina" for AttackStamina.UseAttackStamina,
		/// passing the Attack instance as an extra argument so the helper can check the weapon.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> AttackStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			List<CodeInstruction> codes = instructions.ToList();
			MethodInfo helper = AccessTools.Method(typeof(AttackStamina), nameof(AttackStamina.UseAttackStamina), new[] { typeof(Character), typeof(float), typeof(Attack) });

			for (int i = 0; i < codes.Count; i++)
			{
				if (IsUseStaminaCall(codes[i]))
				{
					// Stack before the call is (character, stamina). Push 'this' (the Attack) and call the 3-arg helper.
					// A label on the call itself would make the inserted ldarg.0 unreachable from that branch, so bail out.
					if (codes[i].labels.Count > 0 || codes[i].blocks.Count > 0)
					{
						break;
					}

					codes[i].opcode = OpCodes.Call;
					codes[i].operand = helper;
					codes.Insert(i, new CodeInstruction(OpCodes.Ldarg_0));
					return codes;
				}
			}

			ModLogger.LogWarning($"Compatibility: Could not patch the UseStamina call in {original?.DeclaringType?.Name}.{original?.Name}. Patch not applied.");
			return codes;
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.OnSneaking))]
	public static class OnSneakingPatch
	{
		/// <summary>
		/// Patch the OnSneaking method to call bool PlayerExtensions.IsStaminaUnlimited() to see if the player currently has
		/// unlimited stamina. Vanilla behavior reduces movement speed and creates a stamina cost. Both add a time cost to
		/// the action, with the stamina cost compromising combat readiness, a system which favors frustration over challenge.
		/// Frustration adds churn and is unnecessary here.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> SneakStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseSneakStamina));
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.OnJump))]
	public static class OnJumpPatch
	{
		/// <summary>
		/// Patch the OnJump method to call bool PlayerExtensions.IsStaminaUnlimited() to see if the player currently has
		/// unlimited stamina. Vanilla forces players to consume stamina during climbing, adding a time cost for players
		/// to frequently stop movement to recover. Systems that force players to stop playing for frequent rests are
		/// annoying. We retain the cost while in active combat, but no need for artifical time costs outside of that.
		/// It's not like there is a cleverly designed puzzle that climbers must navigate with a limited resource. That
		/// mini-game might be interesting, but is not really present with the current design. This does remove the
		/// stamina gate for larger mountains, but other gates already exist, so don't see the point in blocking the
		/// movement.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> JumpStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseJumpStamina));
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.CheckRun))]
	public static class CheckRunPatch
	{
		/// <summary>
		/// Allow unlimited stamina while running.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> RunStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseRunStamina));
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.UpdateStats), typeof(float))]
	public static class UpdateStatsPatch
	{
		/// <summary>
		/// Allow unlimited stamina while encumbered.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> EncumberedStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseEncumberedStamina));
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.OnSwimming))]
	public static class OnSwimmingPatch
	{
		/// <summary>
		/// Allow unlimited stamina while swimming when that option is on. Off by default, so swimming
		/// uses vanilla stamina unless the setting is enabled.
		/// </summary>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> SwimStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseSwimStamina));
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacement))]
	public static class UpdatePlacementPatch
	{
		/// <summary>
		/// Skip build stamina for placing and removing pieces when Free Stamina While Building is on.
		/// UpdatePlacement has two UseStamina(GetBuildStamina()) calls (remove, then place).
		/// </summary>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> BuildStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			return ReplaceUseStaminaCall(instructions, original, nameof(UseBuildStamina), replaceAll: true);
		}
	}

	[HarmonyPatch(typeof(SE_Stats), nameof(SE_Stats.UpdateStatusEffect))]
	public static class SEStatsUpdatePatch
	{
		/// <summary>
		/// When a slow-fall status effect charges m_staminaDrainPerSec, route that call through
		/// UseSlowFallStamina so Free Stamina While Floating can skip it. The vanilla Feather Cape
		/// currently has that drain at 0.
		/// </summary>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> SlowFallStaminaUse(IEnumerable<CodeInstruction> instructions, MethodBase original)
		{
			List<CodeInstruction> codes = instructions.ToList();
			MethodInfo helper = AccessTools.Method(typeof(NonCombatStamina), nameof(UseSlowFallStamina), new[] { typeof(Character), typeof(float), typeof(SE_Stats) });

			for (int i = 0; i < codes.Count; i++)
			{
				if (IsUseStaminaCall(codes[i]))
				{
					if (codes[i].labels.Count > 0 || codes[i].blocks.Count > 0)
					{
						break;
					}

					codes[i].opcode = OpCodes.Call;
					codes[i].operand = helper;
					codes.Insert(i, new CodeInstruction(OpCodes.Ldarg_0));
					return codes;
				}
			}

			ModLogger.LogWarning($"Compatibility: Could not patch the UseStamina call in {original?.DeclaringType?.Name}.{original?.Name}. Patch not applied.");
			return codes;
		}
	}

	/// <summary>
	/// Replace the first Character.UseStamina(float) call in the patched method with a call to the
	/// named helper. Both consume the same stack (instance, amount) and return void, so the surrounding
	/// IL, its labels and exception blocks are left untouched.
	/// If the call can't be found, the original code is returned unchanged and a warning is logged.
	/// </summary>
	/// <param name="instructions">List of instructions for the method to be patched.</param>
	/// <param name="original">The method being patched, used for logging.</param>
	/// <returns></returns>
	public static IEnumerable<CodeInstruction> ReplaceUseStaminaCall(IEnumerable<CodeInstruction> instructions, MethodBase original, string helperName, bool replaceAll = false)
	{
		List<CodeInstruction> codes = instructions.ToList();
		MethodInfo helper = AccessTools.Method(typeof(NonCombatStamina), helperName, new[] { typeof(Character), typeof(float) });
		int replaced = 0;

		for (int i = 0; i < codes.Count; i++)
		{
			if (IsUseStaminaCall(codes[i]))
			{
				codes[i].opcode = OpCodes.Call;
				codes[i].operand = helper;
				replaced++;
				if (!replaceAll)
				{
					return codes;
				}
			}
		}

		if (replaced == 0)
		{
			ModLogger.LogWarning($"Compatibility: Could not find a UseStamina call in {original?.DeclaringType?.Name}.{original?.Name}. Patch not applied.");
		}

		return codes;
	}

	/// <summary>
	/// Matches a virtual call to Character.UseStamina(float) or its Player override.
	/// </summary>
	internal static bool IsUseStaminaCall(CodeInstruction instruction)
	{
		if (instruction.opcode != OpCodes.Callvirt || !(instruction.operand is MethodInfo method))
		{
			return false;
		}

		if (method.Name != nameof(Character.UseStamina) || (method.DeclaringType != typeof(Character) && method.DeclaringType != typeof(Player)))
		{
			return false;
		}

		ParameterInfo[] parameters = method.GetParameters();
		return parameters.Length == 1 && parameters[0].ParameterType == typeof(float);
	}

	/// <summary>
	/// Replacement for Character.UseStamina(float) at the patched call sites. Skips the stamina charge only
	/// when the action toggle is on, the character is the local player, and they currently have unlimited
	/// stamina (out of combat and the master setting is enabled). Otherwise charges stamina as vanilla would.
	/// </summary>
	internal static void UseStaminaUnlessFree(Character character, float stamina, ConfigEntry<bool> enabled)
	{
		if (enabled.Value && character is Player player && ReferenceEquals(player, Player.m_localPlayer) && player.IsStaminaUnlimited())
		{
			return;
		}

		character.UseStamina(stamina);
	}

	public static void UseRunStamina(Character character, float stamina)
	{
		if (!(character is Player player) || !ReferenceEquals(player, Player.m_localPlayer) || !player.IsStaminaUnlimited())
		{
			character.UseStamina(stamina);
			return;
		}

		ConfigEntry<bool> toggle = IsFloating(character) ? _freeStaminaWhileFloating : _freeStaminaWhileRunning;
		if (toggle.Value)
		{
			return;
		}

		character.UseStamina(stamina);
	}

	public static void UseSneakStamina(Character character, float stamina)
	{
		UseStaminaUnlessFree(character, stamina, _freeStaminaWhileSneaking);
	}

	public static void UseJumpStamina(Character character, float stamina)
	{
		UseStaminaUnlessFree(character, stamina, _freeStaminaWhileJumping);
	}

	public static void UseEncumberedStamina(Character character, float stamina)
	{
		UseStaminaUnlessFree(character, stamina, _freeStaminaWhileEncumbered);
	}

	public static void UseSwimStamina(Character character, float stamina)
	{
		UseStaminaUnlessFree(character, stamina, _freeStaminaWhileSwimming);
	}

	public static void UseBuildStamina(Character character, float stamina)
	{
		UseStaminaUnlessFree(character, stamina, _freeStaminaWhileBuilding);
	}

	/// <summary>
	/// True when the character is airborne with a slow-fall / Feather fall effect
	/// (a status effect whose m_maxMaxFallSpeed caps downward speed, such as the Feather Cape).
	/// </summary>
	internal static bool IsFloating(Character character)
	{
		if (character.IsOnGround() || character.IsSwimming())
		{
			return false;
		}

		SEMan seman = character.GetSEMan();
		if (seman == null)
		{
			return false;
		}

		List<StatusEffect> effects = seman.GetStatusEffects();
		if (effects == null)
		{
			return false;
		}

		for (int i = 0; i < effects.Count; i++)
		{
			if (effects[i] is SE_Stats stats && stats.m_maxMaxFallSpeed > 0f)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Replacement for Character.UseStamina(float) in SE_Stats.UpdateStatusEffect.
	/// Skips a slow-fall effect's m_staminaDrainPerSec charge when Free Stamina While Floating
	/// is on. Vanilla Feather Cape leaves that drain at 0; this covers other or future effects.
	/// </summary>
	public static void UseSlowFallStamina(Character character, float stamina, SE_Stats stats)
	{
		if (stats != null && stats.m_maxMaxFallSpeed > 0f)
		{
			UseStaminaUnlessFree(character, stamina, _freeStaminaWhileFloating);
			return;
		}

		character.UseStamina(stamina);
	}

	private static readonly AccessTools.FieldRef<Character, float> s_lastGroundTouch = AccessTools.FieldRefAccess<Character, float>(nameof(Character.m_lastGroundTouch));

	/// <summary>
	/// Ground check used by the patched Character.Jump. Vanilla IsOnGround() is always honored. For the local
	/// player only, a jump is also allowed while the time since the last ground contact is within the configured
	/// tolerance (jump-only coyote time). A jump sets m_lastGroundTouch to 1, so the window is spent once per jump.
	/// </summary>
	public static bool IsOnGroundForJump(Character character)
	{
		if (character.IsOnGround())
		{
			return true;
		}

		return ReferenceEquals(character, Player.m_localPlayer) && s_lastGroundTouch(character) < _tolerance;
	}

	[HarmonyPatch(typeof(Character), nameof(Character.Jump))]
	public static class JumpPatch
	{
		/// <summary>
		/// The ability to Jump intermittently fails while running downhill or over small rises, such as
		/// at the coastline. The character briefly pops into the air, and vanilla IsOnGround() only allows
		/// 0.2 seconds since the last ground contact, so the jump is rejected.
		/// 
		/// Rather than loosening IsOnGround() everywhere (which also changes air control, friction, dodge,
		/// fall tracking and more), this replaces only the IsOnGround() call inside Character.Jump with
		/// IsOnGroundForJump(Character), giving the local player a short coyote-time window for jumps.
		/// </summary>
		/// <param name="instructions">List of instructions for the method to be patched.</param>
		/// <returns></returns>
		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> JumpGroundCheck(IEnumerable<CodeInstruction> instructions)
		{
			// Swap "call Character::IsOnGround()" for "call IsOnGroundForJump(Character)". Both consume the
			// instance and push a bool, so the surrounding IL and its labels are unchanged.
			List<CodeInstruction> codes = instructions.ToList();
			MethodInfo isOnGround = AccessTools.Method(typeof(Character), nameof(Character.IsOnGround), Type.EmptyTypes);
			MethodInfo helper = AccessTools.Method(typeof(NonCombatStamina), nameof(IsOnGroundForJump), new[] { typeof(Character) });

			for (int i = 0; i < codes.Count; i++)
			{
				if ((codes[i].opcode == OpCodes.Call || codes[i].opcode == OpCodes.Callvirt) && Equals(codes[i].operand, isOnGround))
				{
					codes[i].opcode = OpCodes.Call;
					codes[i].operand = helper;
					return codes;
				}
			}

			ModLogger.LogWarning("Compatibility: Could not find the IsOnGround call in Character.Jump. Jump tolerance not applied.");
			return codes;
		}
	}

	private readonly Harmony _harmony = new Harmony(PluginDetails.GUID);
	public void Awake()
	{
		// Config is set up on clients and dedicated servers alike, so a server running the
		// mod can send its values. Gameplay patches are client-only.
		_isStaminaUnlimited = Config.Bind("General", "Enable Unlimited Stamina", true, SyncedSetting("Enable unlimited stamina when out of combat. Individual actions are controlled in the Advanced section. Synced with the server."));

		_combatGraceSeconds = Config.Bind("General", "Combat Grace Seconds", 4f, SyncedSetting("Seconds after the last combat signal before stamina becomes unlimited again. Synced with the server.", new AcceptableValueRange<float>(0f, 60f)));

		_toleranceLevel = Config.Bind("General", "Ground Tolerance", ToleranceLevel.Loose, SyncedSetting("Allow a jump to trigger after losing ground contact for a short duration. Default = vanilla 0.2s, Loose = 0.3s, Looser = 0.4s, Loosest = 0.5s. Synced with the server."));
		_tolerance = (float)_toleranceLevel.Value / 10f;
		_toleranceLevel.SettingChanged += OnChangedTolerance;

		_freeStaminaWhileRunning = Config.Bind("Advanced", "Free Stamina While Running", true, AdvancedSyncedSetting("When on, running costs no stamina while out of combat. When off, running uses vanilla stamina. Sprinting while gliding with Feather fall is controlled by Free Stamina While Floating. Synced with the server."));

		_freeStaminaWhileSneaking = Config.Bind("Advanced", "Free Stamina While Sneaking", true, AdvancedSyncedSetting("When on, sneaking costs no stamina while out of combat. When off, sneaking uses vanilla stamina. Synced with the server."));

		_freeStaminaWhileJumping = Config.Bind("Advanced", "Free Stamina While Jumping", true, AdvancedSyncedSetting("When on, jumping costs no stamina while out of combat. When off, jumping uses vanilla stamina. Synced with the server."));

		_freeStaminaWhileEncumbered = Config.Bind("Advanced", "Free Stamina While Encumbered", true, AdvancedSyncedSetting("When on, moving while encumbered costs no stamina while out of combat. When off, encumbered movement uses vanilla stamina. Synced with the server."));

		_freeStaminaWhileSwimming = Config.Bind("Advanced", "Free Stamina While Swimming", false, AdvancedSyncedSetting("When on, swimming costs no stamina while out of combat. When off (the default), swimming uses vanilla stamina. Synced with the server."));

		_freeStaminaWhileFloating = Config.Bind("Advanced", "Free Stamina While Floating", false, AdvancedSyncedSetting("When on, sprinting while gliding with Feather fall (the Feather Cape) costs no stamina while out of combat. When off (the default), that stamina is charged as in vanilla. Synced with the server."));

		_freeStaminaWhileRiding = Config.Bind("Advanced", "Free Stamina While Riding", true, AdvancedSyncedSetting("When on, running on your mount costs no stamina while you are the rider and out of combat. Mount swimming still uses vanilla stamina. Synced with the server."));

		_freeStaminaWhileUsingTools = Config.Bind("Advanced", "Free Stamina While Using Tools", true, AdvancedSyncedSetting("When on, axe and pickaxe swings cost no stamina while out of combat. Sneak attacks always cost stamina. Synced with the server."));

		_freeStaminaWhileBuilding = Config.Bind("Advanced", "Free Stamina While Building", true, AdvancedSyncedSetting("When on, placing and removing pieces costs no stamina while out of combat. Synced with the server."));

		if (IsDedicatedServer)
		{
			ModLogger.LogInfo("Dedicated server: hosting config sync only, gameplay patches not applied.");
			return;
		}

		_harmony.PatchAll(Assembly.GetExecutingAssembly());
	}

	private static ConfigDescription SyncedSetting(string description)
	{
		return SyncedSetting(description, null);
	}

	private static ConfigDescription SyncedSetting(string description, AcceptableValueBase acceptableValues)
	{
		ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes();
		attributes.IsAdminOnly = true;
		return new ConfigDescription(description, acceptableValues, attributes);
	}

	private static ConfigDescription AdvancedSyncedSetting(string description)
	{
		ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes();
		attributes.IsAdminOnly = true;
		attributes.IsAdvanced = true;
		return new ConfigDescription(description, null, attributes);
	}

	private static void OnChangedTolerance(object sender, EventArgs e)
	{
		// Also fires when the synced value is applied. IsOnGroundForJump reads _tolerance on
		// every call, so no re-patch is needed.
		_tolerance = (float)_toleranceLevel.Value / 10f;
	}
}
