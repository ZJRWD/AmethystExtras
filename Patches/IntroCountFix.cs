using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace AmethystExtras;

[HarmonyPatch(typeof(IntroCutscene), "BeginCrewmate")]
internal static class ExtrasIntroCrewCountPatch
{
	[HarmonyPostfix]
	private static void Postfix(IntroCutscene __instance)
	{
		Fix(__instance);
	}

	internal static void Fix(IntroCutscene intro)
	{
		try
		{
			if (intro == null || intro.ImpostorText == null)
			{
				return;
			}
			int impostors = 0;
			try
			{
				Il2CppSystem.Collections.Generic.List<PlayerControl> all = PlayerControl.AllPlayerControls;
				for (int i = 0; i < all.Count; i++)
				{
					PlayerControl p = all[i];
					if (p != null && p.Data != null && p.Data.Role != null && p.Data.Role.TeamType == RoleTeamTypes.Impostor)
					{
						impostors++;
					}
				}
			}
			catch
			{
			}
			if (impostors <= 0)
			{
				try
				{
					impostors = GameOptionsManager.Instance.currentNormalGameOptions.NumImpostors;
				}
				catch
				{
				}
			}
			if (impostors <= 0)
			{
				return;
			}
			string text = intro.ImpostorText.text;
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			string fixedText = Regex.Replace(text, "(?<!\\d)0(?!\\d)", impostors.ToString());
			if (fixedText != text)
			{
				intro.ImpostorText.text = fixedText;
			}
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(IntroCutscene), "BeginImpostor")]
internal static class ExtrasIntroImpostorCountPatch
{
	[HarmonyPostfix]
	private static void Postfix(IntroCutscene __instance)
	{
		ExtrasIntroCrewCountPatch.Fix(__instance);
	}
}
