using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using HarmonyLib;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmethystExtras;

[BepInPlugin("amethyst.extras", "Amethyst Extras", "0.1.0")]
[BepInProcess("Among Us.exe")]
[BepInDependency("amethyst.mod", BepInDependency.DependencyFlags.SoftDependency)]
public sealed class ExtrasPlugin : BasePlugin
{
	private Harmony _harmony;

	public override void Load()
	{
		_harmony = new Harmony("amethyst.extras");
		ExtrasUi.Init(Config.Bind("UI", "ButtonX", 18f, "Floating Extras button X"), Config.Bind("UI", "ButtonY", 18f, "Floating Extras button Y"));
		try
		{
			_harmony.PatchAll(Assembly.GetExecutingAssembly());
		}
		catch (Exception ex)
		{
			Log.LogWarning("[Extras] PatchAll failed: " + ex.Message);
		}
		try
		{
			Type type = AccessTools.TypeByName("Amethyst.Api.AmethystZoomApi");
			MethodInfo methodInfo = type?.GetMethod("UiOwnsWheel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo != null)
			{
				_harmony.Patch(methodInfo, postfix: new HarmonyMethod(typeof(ZoomHook), "Postfix"));
				Log.LogInfo("[Extras] zoom hook installed");
			}
			else
			{
				Log.LogWarning("[Extras] AmethystZoomApi.UiOwnsWheel not found; zoom hook skipped");
			}
		}
		catch (Exception ex2)
		{
			Log.LogWarning("[Extras] zoom hook failed: " + ex2.Message);
		}
		try
		{
			Type type2 = AccessTools.TypeByName("Amethyst.Patches.AmethystForceImpostor");
			MethodInfo methodInfo2 = type2?.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (methodInfo2 != null)
			{
				_harmony.Patch(methodInfo2, prefix: new HarmonyMethod(typeof(ForceImpostorHook), "Prefix"));
				Log.LogInfo("[Extras] force-impostor loophole disabled");
			}
		}
		catch (Exception ex3)
		{
			Log.LogWarning("[Extras] force-impostor disable failed: " + ex3.Message);
		}
		ClassInjector.RegisterTypeInIl2Cpp<ExtrasBehaviour>();
		AddComponent<ExtrasBehaviour>();
		ClassInjector.RegisterTypeInIl2Cpp<AmethystExtras.Patches.AmethystGuardPlusTick>();
		AddComponent<AmethystExtras.Patches.AmethystGuardPlusTick>();
		Log.LogInfo("[Extras] loaded");
	}
}

public sealed class ExtrasBehaviour : MonoBehaviour
{
	private int _lastHeight = -1;

	public void OnGUI()
	{
		ExtrasUi.Draw();
	}

	private static Type _menuType;
	private static FieldInfo _openedField;
	private static FieldInfo _menuScaleField;

	public void Update()
	{
		try
		{
			if (_menuType == null)
			{
				_menuType = AccessTools.TypeByName("Amethyst.AmethystMenu");
				_openedField = _menuType?.GetField("Opened", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			bool opened = _openedField != null && (bool)_openedField.GetValue(null);
			ExtrasUi.AmethystOpened = opened;
			if (opened)
			{
				ExtrasUi.Open = false;
			}
			ExtrasUi.UpdateButton();
			MenuInputLock.Apply(opened || ExtrasUi.Open);
		}
		catch
		{
		}
		try
		{
			int height = Screen.height;
			if (height <= 0 || height == _lastHeight)
			{
				return;
			}
			_lastHeight = height;
			if (_menuScaleField == null)
			{
				Type type = AccessTools.TypeByName("Amethyst.AmethystConfig");
				_menuScaleField = type?.GetField("MenuScale", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			ConfigEntry<float> configEntry = _menuScaleField?.GetValue(null) as ConfigEntry<float>;
			if (configEntry != null)
			{
				float value = 1080f / (float)height;
				if (Mathf.Abs(configEntry.Value - value) > 0.001f)
				{
					configEntry.Value = value;
				}
			}
		}
		catch
		{
		}
	}
}

internal static class ZoomHook
{
	public static void Postfix(ref bool __result)
	{
		if (__result)
		{
			return;
		}
		try
		{
			FriendsListUI friendsListUI = Object.FindObjectOfType<FriendsListUI>();
			if (friendsListUI != null && friendsListUI.IsOpen)
			{
				__result = true;
				return;
			}
			OptionsMenuBehaviour optionsMenuBehaviour = Object.FindObjectOfType<OptionsMenuBehaviour>();
			if (optionsMenuBehaviour != null && optionsMenuBehaviour.IsOpen)
			{
				__result = true;
				return;
			}
			LobbyViewSettingsPane lobbyViewSettingsPane = Object.FindObjectOfType<LobbyViewSettingsPane>();
			if (lobbyViewSettingsPane != null && lobbyViewSettingsPane.gameObject.activeInHierarchy)
			{
				__result = true;
				return;
			}
			if (GameSettingMenu.Instance != null && GameSettingMenu.Instance.isActiveAndEnabled)
			{
				__result = true;
				return;
			}
			if (LobbyInfoPane.Instance != null && LobbyInfoPane.Instance.IsPaneActive)
			{
				__result = true;
			}
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(MeetingHud), "Update")]
internal static class MeetingFixUpdatePatch
{
	[HarmonyPostfix]
	private static void Postfix(MeetingHud __instance)
	{
		MeetingFix.Tick(__instance);
	}
}

internal static class MeetingFix
{
	private static readonly HashSet<int> FixedAreas = new HashSet<int>();

	private static MeetingHud _hud;

	private static float _zeroSince = -1f;

	private static float _lastRescue = -1f;

	internal static void Tick(MeetingHud hud)
	{
		try
		{
			if (hud == null || hud.playerStates == null)
			{
				return;
			}
			if (!ReferenceEquals(hud, _hud))
			{
				_hud = hud;
				_zeroSince = -1f;
				_lastRescue = -1f;
				FixedAreas.Clear();
			}
			AmongUsClient client = AmongUsClient.Instance;
			if (client == null)
			{
				return;
			}
			bool isVoting = hud.state == MeetingHud.MeetingStates.NotVoted || hud.state == MeetingHud.MeetingStates.Voted;
			bool changed = false;
			for (int i = 0; i < hud.playerStates.Length; i++)
			{
				PlayerVoteArea area = hud.playerStates[i];
				if (area == null)
				{
					continue;
				}
				byte id = area.PlayerId.Value;
				PlayerControl local = PlayerControl.LocalPlayer;
				if (local != null && local.PlayerId == id)
				{
					continue;
				}
				NetworkedPlayerInfo info = null;
				try
				{
					info = ((GameData.Instance != null) ? GameData.Instance.GetPlayerById(id) : null);
				}
				catch
				{
				}
				if (!IsGone(client, info))
				{
					continue;
				}
				Apply(area);
				if (FixedAreas.Add(id) && isVoting && client.AmHost)
				{
					changed = true;
				}
			}
			if (changed)
			{
				try
				{
					hud.CheckForEndVoting();
				}
				catch
				{
				}
			}
			if (!isVoting || !client.AmHost)
			{
				_zeroSince = -1f;
				return;
			}
			float now = Time.realtimeSinceStartup;
			bool noVotes = false;
			try
			{
				noVotes = hud.GetVotesRemaining() <= 0;
			}
			catch
			{
			}
			if (!noVotes)
			{
				_zeroSince = -1f;
				return;
			}
			if (_zeroSince < 0f)
			{
				_zeroSince = now;
			}
			else if (now - _zeroSince > 2.5f && now - _lastRescue > 5f)
			{
				_lastRescue = now;
				try
				{
					hud.CheckForEndVoting();
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private static bool IsGone(AmongUsClient client, NetworkedPlayerInfo info)
	{
		if (info == null)
		{
			return false;
		}
		if (info.Disconnected)
		{
			return true;
		}
		try
		{
			if (client.allClients == null || client.allClients.Count <= 1)
			{
				return false;
			}
			int clientId = info.ClientId;
			if (clientId < 0 || clientId == client.ClientId)
			{
				return false;
			}
			for (int i = 0; i < client.allClients.Count; i++)
			{
				ClientData clientData = client.allClients[i];
				if (clientData != null && clientData.Id == clientId)
				{
					return false;
				}
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void Apply(PlayerVoteArea area)
	{
		try
		{
			GameObject gameObject = area.gameObject;
			if (gameObject != null && !gameObject.activeSelf)
			{
				gameObject.SetActive(value: true);
			}
			if (!area.AmDead)
			{
				area.SetDead(isDead: true);
			}
			if (area.Buttons != null && area.Buttons.activeSelf)
			{
				area.Buttons.SetActive(value: false);
			}
			if (area.ThumbsDown != null && area.ThumbsDown.gameObject.activeSelf)
			{
				area.ThumbsDown.gameObject.SetActive(value: false);
			}
			Transform transform = area.transform.Find("votePlayerBase");
			if (transform != null && transform.gameObject.activeSelf)
			{
				transform.gameObject.SetActive(value: false);
			}
			Transform transform2 = area.transform.Find("deadX_border");
			if (transform2 != null && transform2.gameObject.activeSelf)
			{
				transform2.gameObject.SetActive(value: false);
			}
			area.ClearForResults();
		}
		catch
		{
		}
	}
}

internal static class ForceImpostorHook
{
	public static bool Prefix()
	{
		return false;
	}
}
internal static class MenuInputLock
{
	private static readonly List<PassiveUiElement> Disabled = new List<PassiveUiElement>();

	private static bool _locked;

	public static void Apply(bool open)
	{
		if (open == _locked)
		{
			return;
		}
		_locked = open;
		try
		{
			if (open)
			{
				Disabled.Clear();
				Il2CppArrayBase<PassiveUiElement> all = Resources.FindObjectsOfTypeAll<PassiveUiElement>();
				for (int i = 0; i < all.Length; i++)
				{
					PassiveUiElement element = all[i];
					if (!(element == null) && element.enabled && element.gameObject.activeInHierarchy)
					{
						element.enabled = false;
						Disabled.Add(element);
					}
				}
			}
			else
			{
				for (int j = 0; j < Disabled.Count; j++)
				{
					PassiveUiElement element2 = Disabled[j];
					if (element2 != null)
					{
						element2.enabled = true;
					}
				}
				Disabled.Clear();
			}
		}
		catch
		{
		}
	}
}