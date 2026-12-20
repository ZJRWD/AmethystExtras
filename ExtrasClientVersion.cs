using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;

namespace AmethystExtras;

internal static class ExtrasClientVersion
{
	private const string DefaultVersion = "1.2.8hotfix1";

	private static ConfigEntry<string> _config;

	private static string _version = "thyst " + DefaultVersion;
	private static string _display = DefaultVersion;

	private static MethodInfo _writeModList;

	internal static void Init(ConfigEntry<string> config)
	{
		_config = config;
		Refresh();
	}

	private static void Refresh()
	{
		string text = ((_config != null) ? (_config.Value ?? string.Empty) : string.Empty).Trim();
		text = text.Replace("<", string.Empty).Replace(">", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
		if (text.Length > 32)
		{
			text = text.Substring(0, 32);
		}
		_display = text;
		_version = "thyst " + text;
	}

	internal static string DisplayText => _display;

	internal static void SetCustom(string text)
	{
		text = (text ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty).Replace("\\r", string.Empty).Replace("\\n", string.Empty);
		if (text.Length > 24) text = text.Substring(0, 24);
		if (_config != null) _config.Value = text;
		Refresh();
	}

	internal static void Install(Harmony harmony)
	{
		try
		{
			Type type = AccessTools.TypeByName("Amethyst.AmethystModClientDetection");
			if (type == null)
			{
				return;
			}
			MethodInfo probe = type.GetMethod("SendProbe", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo reply = type.GetMethod("SendReply", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo version = type.GetMethod("GetVersion", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (probe != null)
			{
				harmony.Patch(probe, prefix: new HarmonyMethod(typeof(ExtrasClientVersion), "ProbePrefix"));
			}
			if (reply != null)
			{
				harmony.Patch(reply, prefix: new HarmonyMethod(typeof(ExtrasClientVersion), "ReplyPrefix"));
			}
			if (version != null)
			{
				harmony.Patch(version, postfix: new HarmonyMethod(typeof(ExtrasClientVersion), "VersionPostfix"));
			}
		}
		catch
		{
		}
	}

	private static bool OfficialEnabled()
	{
		try
		{
			Type type = AccessTools.TypeByName("Amethyst.AmethystConfig");
			FieldInfo field = type?.GetField("ModClientDetection", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			object value = field?.GetValue(null);
			if (value == null)
			{
				return false;
			}
			PropertyInfo property = value.GetType().GetProperty("Value");
			return property != null && (bool)property.GetValue(value);
		}
		catch
		{
			return false;
		}
	}

	private static bool ProbePrefix()
	{
		Refresh();
		if (!OfficialEnabled())
		{
			return true;
		}
		try
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			AmongUsClient client = AmongUsClient.Instance;
			if (local == null || client == null)
			{
				return false;
			}
			MessageWriter writer = client.StartRpcImmediately(local.MyPhysics.NetId, 50, SendOption.Reliable);
			Write(writer, "P", local);
			client.FinishRpcImmediately(writer);
		}
		catch
		{
		}
		return false;
	}

	private static bool ReplyPrefix(PlayerControl target)
	{
		Refresh();
		if (!OfficialEnabled())
		{
			return true;
		}
		try
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			AmongUsClient client = AmongUsClient.Instance;
			if (local == null || client == null || target == null)
			{
				return false;
			}
			MessageWriter writer = client.StartRpcImmediately(local.MyPhysics.NetId, 50, SendOption.Reliable, target.OwnerId);
			Write(writer, "R", local);
			client.FinishRpcImmediately(writer);
		}
		catch
		{
		}
		return false;
	}

	private static void Write(MessageWriter writer, string kind, PlayerControl local)
	{
		writer.Write("AMETHYST_MOD_CLIENT_V1");
		writer.Write(kind);
		writer.Write(local.PlayerId);
		writer.Write(_version);
		try
		{
			if (_writeModList == null)
			{
				Type type = AccessTools.TypeByName("Amethyst.Api.AmethystApiProtocol");
				_writeModList = type?.GetMethod("WriteModList", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (_writeModList != null)
			{
				_writeModList.Invoke(null, new object[] { writer });
				return;
			}
		}
		catch
		{
		}
		try
		{
			writer.WritePacked(0);
		}
		catch
		{
		}
	}

	private static void VersionPostfix(byte id, ref string __result)
	{
		Refresh();
		try
		{
			PlayerControl local = PlayerControl.LocalPlayer;
			if (local != null && local.PlayerId == id)
			{
				__result = _version;
			}
		}
		catch
		{
		}
	}
}
