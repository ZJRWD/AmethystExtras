using System;
using HarmonyLib;

namespace AmethystExtras.Patches;

[HarmonyPatch(typeof(HudManager), "SetTouchType")]
internal static class AmethystNreSuppressTouchType
{
	private static bool Prefix(HudManager __instance)
	{
		try
		{
			if (__instance == null || HudManager.Instance == null)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		return true;
	}

	private static Exception Finalizer(Exception __exception)
	{
		return null;
	}
}
