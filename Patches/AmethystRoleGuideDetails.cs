using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using TMPro;

namespace AmethystExtras.Patches;

[HarmonyPatch(typeof(MatchInfoRolePanel), "SetPanel")]
internal static class AmethystRoleGuideDetails
{
	private static void Postfix(MatchInfoRolePanel __instance, RoleBehaviour role)
	{
		try
		{
			if (__instance == null || role == null || __instance.roleDescription == null)
			{
				return;
			}
			string text = Build(role.Role);
			if (!string.IsNullOrEmpty(text))
			{
				__instance.roleDescription.text = __instance.roleDescription.text + "\n<size=82%>" + text + "</size>";
			}
		}
		catch
		{
		}
	}

	private static string Build(RoleTypes type)
	{
		try
		{
			GameOptionsManager instance = GameOptionsManager.Instance;
			if (instance == null)
			{
				return string.Empty;
			}
			NormalGameOptionsV12 currentNormalGameOptions = instance.currentNormalGameOptions;
			if (currentNormalGameOptions == null)
			{
				return string.Empty;
			}
			RoleOptionsCollectionV12 val = currentNormalGameOptions.RoleOptions.TryCast<RoleOptionsCollectionV12>();
			if (val == null)
			{
				return string.Empty;
			}
			StringBuilder stringBuilder = new StringBuilder();
			switch (type)
			{
			case RoleTypes.Scientist:
			{
				if (val.TryGetRoleOptions<ScientistRoleOptionsV12>(RoleTypes.Scientist, out var roleData2))
				{
					Line(stringBuilder, StringNames.ScientistCooldown, Sec(roleData2.ScientistCooldown));
					Line(stringBuilder, StringNames.ScientistBatteryCharge, Sec(roleData2.ScientistBatteryCharge));
				}
				break;
			}
			case RoleTypes.Engineer:
			{
				if (val.TryGetRoleOptions<EngineerRoleOptionsV12>(RoleTypes.Engineer, out var roleData3))
				{
					Line(stringBuilder, StringNames.EngineerCooldown, Sec(roleData3.EngineerCooldown));
					Line(stringBuilder, StringNames.EngineerInVentCooldown, Sec(roleData3.EngineerInVentMaxTime));
				}
				break;
			}
			case RoleTypes.GuardianAngel:
			{
				if (val.TryGetRoleOptions<GuardianAngelRoleOptionsV12>(RoleTypes.GuardianAngel, out var roleData4))
				{
					Line(stringBuilder, StringNames.GuardianAngelCooldown, Sec(roleData4.GuardianAngelCooldown));
					Line(stringBuilder, StringNames.GuardianAngelDuration, Sec(roleData4.ProtectionDurationSeconds));
					Line(stringBuilder, StringNames.GuardianAngelImpostorSeeProtect, Bool(roleData4.ImpostorsCanSeeProtect));
				}
				break;
			}
			case RoleTypes.Shapeshifter:
			{
				if (val.TryGetRoleOptions<ShapeshifterRoleOptionsV12>(RoleTypes.Shapeshifter, out var roleData5))
				{
					Line(stringBuilder, StringNames.ShapeshifterCooldown, Sec(roleData5.ShapeshifterCooldown));
					Line(stringBuilder, StringNames.ShapeshifterDuration, Sec(roleData5.ShapeshifterDuration));
					Line(stringBuilder, StringNames.ShapeshifterLeaveSkin, Bool(roleData5.ShapeshifterLeaveSkin));
				}
				break;
			}
			case RoleTypes.Noisemaker:
			{
				if (val.TryGetRoleOptions<NoisemakerRoleOptionsV12>(RoleTypes.Noisemaker, out var roleData6))
				{
					Line(stringBuilder, StringNames.NoisemakerAlertDuration, Sec(roleData6.NoisemakerAlertDuration));
					Line(stringBuilder, StringNames.NoisemakerImpostorAlert, Bool(roleData6.NoisemakerImpostorAlert));
				}
				break;
			}
			case RoleTypes.Phantom:
			{
				if (val.TryGetRoleOptions<PhantomRoleOptionsV12>(RoleTypes.Phantom, out var roleData7))
				{
					Line(stringBuilder, StringNames.PhantomCooldown, Sec(roleData7.PhantomCooldown));
					Line(stringBuilder, StringNames.PhantomDuration, Sec(roleData7.PhantomDuration));
				}
				break;
			}
			case RoleTypes.Tracker:
			{
				if (val.TryGetRoleOptions<TrackerRoleOptionsV12>(RoleTypes.Tracker, out var roleData8))
				{
					Line(stringBuilder, StringNames.TrackerCooldown, Sec(roleData8.TrackerCooldown));
					Line(stringBuilder, StringNames.TrackerDuration, Sec(roleData8.TrackerDuration));
					Line(stringBuilder, StringNames.TrackerDelay, Sec(roleData8.TrackerDelay));
				}
				break;
			}
			case RoleTypes.Detective:
			{
				if (val.TryGetRoleOptions<DetectiveRoleOptionsV12>(RoleTypes.Detective, out var roleData9))
				{
					Line(stringBuilder, StringNames.DetectiveSuspectLimit, roleData9.DetectiveSuspectLimit.ToString("0"));
				}
				break;
			}
			case RoleTypes.Viper:
			{
				if (val.TryGetRoleOptions<ViperRoleOptionsV12>(RoleTypes.Viper, out var roleData10))
				{
					Line(stringBuilder, StringNames.ViperDissolveTime, Sec(roleData10.ViperDissolveTime));
				}
				break;
			}
			case RoleTypes.Judge:
			{
				if (val.TryGetRoleOptions<JudgeRoleOptionsV12>(RoleTypes.Judge, out var roleData11))
				{
					LineRaw(stringBuilder, Label(StringNames.JudgeTaskRequirement).TrimEnd('%', ' '), roleData11.JudgeTaskRequirementPercentage.ToString("0") + "%");
				}
				break;
			}
			case RoleTypes.SpiritGuide:
			{
				if (val.TryGetRoleOptions<SpiritGuideRoleOptionsV12>(RoleTypes.SpiritGuide, out var roleData))
				{
					Line(stringBuilder, StringNames.SpiritGuideCooldown, Sec(roleData.SpiritGuideCooldownSeconds));
				}
				break;
			}
			}
			return stringBuilder.ToString();
		}
		catch
		{
			return string.Empty;
		}
	}

	private static void LineRaw(StringBuilder sb, string label, string value)
	{
		if (!string.IsNullOrEmpty(label))
		{
			if (sb.Length > 0)
			{
				sb.Append("  ");
			}
			sb.Append(label).Append(' ').Append(value);
		}
	}
	private static void Line(StringBuilder sb, StringNames name, string value)
	{
		string text = Label(name);
		if (!string.IsNullOrEmpty(text))
		{
			if (sb.Length > 0)
			{
				sb.Append("  ");
			}
			sb.Append(text).Append(' ').Append(value);
		}
	}

	private static string Label(StringNames name)
	{
		try
		{
			TranslationController instance = DestroyableSingleton<TranslationController>.Instance;
			if (instance != null)
			{
				string text = instance.GetString(name);
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return name.ToString();
	}

	private static string Sec(float value)
	{
		if (float.IsNaN(value) || float.IsNegativeInfinity(value))
		{
			return "?";
		}
		if (float.IsPositiveInfinity(value) || value >= 1000000f)
		{
			return "∞";
		}
		return value.ToString("0.#") + "s";
	}

	private static string Bool(bool value)
	{
		return value ? "是" : "否";
	}
}
