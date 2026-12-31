using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AmethystExtras.Patches;

internal sealed class Cfg<T>
{
	public T Value;

	public Cfg(T value)
	{
		Value = value;
	}
}

internal static class AmethystConfig
{
	public static readonly Cfg<bool> GPEnabled = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckKill = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckKillCd = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckLongKill = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckUnkillable = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckSabotage = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckMultiSab = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckRepair = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPCheckFriend = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckKillCrew = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckSabCrew = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckSabGrace = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckDoors = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckRemoteRepair = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckRepairStuck = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckFriendEmpty = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckFriendFormat = new Cfg<bool>(true);
	public static readonly Cfg<bool> GPCheckFriendDuplicate = new Cfg<bool>(true);

	public static readonly Cfg<bool> GPBlockSabotage = new Cfg<bool>(false);

	public static readonly Cfg<bool> GPBlockRepair = new Cfg<bool>(false);

	public static readonly Cfg<bool> GPMeetingStuck = new Cfg<bool>(false);

	public static readonly Cfg<bool> GPCheckMovement = new Cfg<bool>(false);

	public static readonly Cfg<bool> GPAutoPunish = new Cfg<bool>(false);

	public static readonly Cfg<string> GPPunishAction = new Cfg<string>("Kick");

	public static readonly Cfg<float> GPSabotageGrace = new Cfg<float>(10f);

	public static readonly Cfg<float> GPRepairDistance = new Cfg<float>(8.0f);

	public static readonly Cfg<float> GPKillDistanceExtra = new Cfg<float>(1.2f);

	public static readonly Cfg<float> GPMovementLimit = new Cfg<float>(8f);
	public static readonly Cfg<bool> EmergencyAutoSkip = new Cfg<bool>(false);
	public static readonly Cfg<bool> EmergencySkipButton = new Cfg<bool>(true);
}

internal enum AmethystNotifyKind
{
	Info,
	Success,
	Warning,
	Danger
}

internal enum AmethystEventCat
{
	Other,
	Kill,
	Meeting,
	Sabotage,
	Vent,
	Role,
	Report,
	Join
}

internal static class AmethystText
{
	private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
	{
		{ "Guard", "扩展防护" },
		{ "Unknown", "未知" },
		{ "Notify_KillByCrewmate", "船员击杀：{0}" },
		{ "GP_LongKill", "超远击杀：{0} → {1}" },
		{ "GP_KillCooldown", "击杀冷却异常：{0}" },
		{ "GP_Unkillable", "狼刀无效/目标仍存活：目标 {0}，攻击者 {1}" },
		{ "Notify_SabotageByCrew", "非内鬼破坏：{0}" },
		{ "GP_SabGrace", "开局保护期破坏：{0}（{1}）" },
		{ "Notify_MultiSabotage", "多破坏/同时破坏：{0}" },
		{ "GP_DoorsDuringSab", "严重破坏期间关门：{0}" },
		{ "Notify_RapidSabotage", "连续/快速破坏：{0}" },
		{ "GP_RemoteRepair", "远程修复：{0}（{1}）" },
		{ "GP_RepairStuck", "反复假修复：{0}（{1}）" },
		{ "GP_MeetingStuck", "会议卡房：{0}" },
		{ "GP_MeetingStuckUnknown", "会议卡房" },
		{ "GP_OutOfRoom", "异常越界：{0}" },
		{ "GP_FriendEmpty", "好友码为空：{0}" },
		{ "GP_FriendDuplicate", "好友码重复前缀：{0}（{1}）" },
		{ "Notify_InvalidFC", "好友码格式异常：{0}" },
		{ "GP_Move", "异常瞬移：{0}" }
	};

	internal static string T(string key, params object[] args)
	{
		if (!Map.TryGetValue(key ?? string.Empty, out string value))
		{
			value = key;
		}
		try
		{
			return (args != null && args.Length != 0) ? string.Format(value, args) : value;
		}
		catch
		{
			return value;
		}
	}
}

internal static class AmethystEventLog
{
	internal static void Add(string text, AmethystNotifyKind kind, AmethystEventCat cat = AmethystEventCat.Other)
	{
	}
}

internal static class AmethystToast
{
	internal static void Push(string title, string detail, float life, AmethystNotifyKind kind)
	{
		ExtrasToast.Push(title, detail, life, kind);
	}

	internal static void PushForce(string title, string detail, float life, AmethystNotifyKind kind)
	{
		ExtrasToast.Push(title, detail, life, kind);
	}
}

internal static class ExtrasToast
{
	internal static void Push(string title, string detail, float life, AmethystNotifyKind kind)
	{
		try
		{
			Type toastType = AccessTools.TypeByName("Amethyst.AmethystToast");
			if (toastType == null)
			{
				return;
			}
			MethodInfo method = toastType.GetMethod("Push", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(float) }, null);
			if (method == null)
			{
				return;
			}
			string text = string.IsNullOrEmpty(detail) ? title : (title + "：" + detail);
			method.Invoke(null, new object[] { text, life });
		}
		catch
		{
		}
	}
}