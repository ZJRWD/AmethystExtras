using System;
using Hazel;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AmethystExtras.Patches;

internal static class AmethystEmergency
{
	private static PassiveButton _skip;

	private static GameStartManager _skipOwner;

	private static bool _autoSkipped;

	internal static byte Selected = byte.MaxValue;

	internal static float ForceMeetingBypassUntil;

	internal static PlayerControl Local
	{
		get
		{
			try
			{
				return PlayerControl.LocalPlayer;
			}
			catch
			{
				return null;
			}
		}
	}

	internal static InnerNetClient Net
	{
		get
		{
			try
			{
				return AmongUsClient.Instance;
			}
			catch
			{
				return null;
			}
		}
	}

	internal static bool IsHost
	{
		get
		{
			try
			{
				return Net != null && Net.AmHost;
			}
			catch
			{
				return false;
			}
		}
	}

	internal static byte SelectedId
	{
		get
		{
			if (Selected == byte.MaxValue)
			{
				PlayerControl local = Local;
				if (local != null)
				{
					Selected = local.PlayerId;
				}
			}
			return Selected;
		}
	}

	internal static PlayerControl Find(byte id)
	{
		try
		{
			Il2CppSystem.Collections.Generic.List<PlayerControl> all = PlayerControl.AllPlayerControls;
			for (int i = 0; i < all.Count; i++)
			{
				PlayerControl playerControl = all[i];
				if (playerControl != null && playerControl.PlayerId == id)
				{
					return playerControl;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	internal static string Name(PlayerControl p)
	{
		try
		{
			if (p != null && p.Data != null)
			{
				return p.Data.PlayerName;
			}
		}
		catch
		{
		}
		return "?";
	}

	private static void Toast(string body, AmethystNotifyKind kind)
	{
		try
		{
			AmethystToast.Push("应急", body, 3.6f, kind);
		}
		catch
		{
		}
	}

	internal static void Kick(bool ban)
	{
		try
		{
			PlayerControl local = Local;
			if (Selected == byte.MaxValue)
			{
				Toast("请先在列表中选择要踢出/封禁的玩家", AmethystNotifyKind.Warning);
				return;
			}
			PlayerControl playerControl = Find(Selected);
			if (playerControl == null)
			{
				Toast("所选玩家已离开", AmethystNotifyKind.Warning);
				return;
			}
			if (playerControl == local)
			{
				Toast("不能踢出/封禁自己，请选择其他玩家", AmethystNotifyKind.Warning);
				return;
			}
			if (Net == null)
			{
				Toast("未连接服务器", AmethystNotifyKind.Warning);
				return;
			}
			if (playerControl.OwnerId == Net.HostId)
			{
				Toast("不能踢出房主", AmethystNotifyKind.Warning);
				return;
			}
			if (IsHost)
			{
				Net.KickPlayer(playerControl.OwnerId, ban);
				Toast((ban ? "已封禁 " : "已踢出 ") + Name(playerControl), AmethystNotifyKind.Success);
			}
			else
			{
				SendNonHostKick(playerControl, ban);
			}
		}
		catch (Exception ex)
		{
			Toast("操作失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	private static void SendNonHostKick(PlayerControl target, bool ban)
	{
		if (ShipStatus.Instance == null)
		{
			Toast("需要进入对局后才能使用非房主踢人", AmethystNotifyKind.Warning);
			return;
		}
		int ownerId = target.OwnerId;
		MessageWriter outer = MessageWriter.Get(SendOption.Reliable);
		outer.StartMessage(Tags.GameDataTo);
		outer.Write(Net.GameId);
		outer.WritePacked(ownerId);
		MessageWriter a = MessageWriter.Get(SendOption.None);
		a.Write((ushort)0);
		a.Write((byte)2);
		a.Write((byte)0);
		MessageWriter b = MessageWriter.Get(SendOption.None);
		b.Write((ushort)1);
		b.Write((byte)5);
		b.Write((byte)0);
		QueueInner(outer, a);
		QueueInner(outer, b);
		outer.EndMessage();
		Net.SendOrDisconnect(outer);
		a.Recycle();
		b.Recycle();
		outer.Recycle();
		Toast((ban ? "已发送封禁请求: " : "已发送踢出请求: ") + Name(target), AmethystNotifyKind.Warning);
	}
	private static void QueueInner(MessageWriter outer, MessageWriter inner)
	{
		outer.StartMessage((byte)2);
		outer.WritePacked(ShipStatus.Instance.NetId);
		outer.Write((byte)35);
		outer.Write((byte)37);
		MessageExtensions.WriteNetObject(outer, Local);
		outer.Write(inner, false);
		outer.EndMessage();
	}

	internal static void ForceMeeting()
	{
		if (!IsHost)
		{
			Toast("远程开会仅房主可用", AmethystNotifyKind.Warning);
			return;
		}
		PlayerControl local = Local;
		InnerNetClient net = Net;
		if (local == null || net == null || ShipStatus.Instance == null || !net.IsGameStarted)
		{
			Toast("需要进入对局后使用", AmethystNotifyKind.Warning);
			return;
		}
		try
		{
			if (MeetingHud.Instance != null || ExileController.Instance != null)
			{
				Toast("当前已经在会议中", AmethystNotifyKind.Warning);
				return;
			}
			if (local.Data != null && local.Data.IsDead)
			{
				Toast("死亡状态无法发起会议", AmethystNotifyKind.Warning);
				return;
			}
			int num = 0;
			try
			{
				num = ((net.allClients != null) ? net.allClients.Count : 0);
			}
			catch
			{
			}
			if (num <= 1)
			{
				Toast("当前没有其他玩家，远程开会不可用（至少需要 2 名玩家）", AmethystNotifyKind.Warning);
				return;
			}
			PlayerControl playerControl = Find(SelectedId);
			NetworkedPlayerInfo info = ((playerControl != null && playerControl != local) ? playerControl.Data : null);
			ForceMeetingBypassUntil = Time.realtimeSinceStartup + 3f;
			MeetingRoomManager.Instance.AssignSelf(local, info);
			local.RpcStartMeeting(info);
			HudManager.Instance.OpenMeetingRoom(local);
			Toast("已发起会议", AmethystNotifyKind.Success);
		}
		catch (Exception ex)
		{
			Toast("开会失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	internal static void ForceCrewWin()
	{
		try
		{
			if (!IsHost)
			{
				Toast("强制结算仅房主可用", AmethystNotifyKind.Warning);
				return;
			}
			if (ShipStatus.Instance == null && MeetingHud.Instance == null)
			{
				Toast("当前不在对局中", AmethystNotifyKind.Warning);
				return;
			}
			GameManager gameManager = GameManager.Instance;
			if (gameManager == null)
			{
				Toast("当前不在对局中", AmethystNotifyKind.Warning);
				return;
			}
			gameManager.RpcEndGame(GameOverReason.CrewmatesByTask, false);
			Toast("已强制结算：船员胜利", AmethystNotifyKind.Success);
		}
		catch (Exception ex)
		{
			Toast("强制结算失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	internal static void CloseMeeting()
	{
		try
		{
			if (!IsHost)
			{
				Toast("强制结束会议仅房主可用", AmethystNotifyKind.Warning);
				return;
			}
			if (MeetingHud.Instance != null)
			{
				MeetingHud.Instance.Close();
				Toast("已请求结束会议", AmethystNotifyKind.Success);
			}
			else
			{
				Toast("当前没有会议", AmethystNotifyKind.Warning);
			}
		}
		catch (Exception ex)
		{
			Toast("结束会议失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	internal static void RepairAll()
	{
		try
		{
			if (!IsHost)
			{
				Toast("强制修复仅房主可用", AmethystNotifyKind.Warning);
				return;
			}
			if (ShipStatus.Instance == null)
			{
				Toast("需要进入对局后使用", AmethystNotifyKind.Warning);
				return;
			}
			ShipStatus.Instance.RepairCriticalSabotages();
			Toast("已修复所有破坏", AmethystNotifyKind.Success);
		}
		catch (Exception ex)
		{
			Toast("修复失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	internal static void SkipCountdown()
	{
		try
		{
			if (!IsHost)
			{
				Toast("跳过倒计时仅房主可用", AmethystNotifyKind.Warning);
				return;
			}
			GameStartManager instance = DestroyableSingleton<GameStartManager>.Instance;
			if (instance == null || instance.startState != GameStartManager.StartingStates.Countdown)
			{
				Toast("当前没有倒计时", AmethystNotifyKind.Warning);
				return;
			}
			instance.countDownTimer = 0f;
			try
			{
				if (SoundManager.Instance != null && instance.gameStartSound != null)
				{
					SoundManager.Instance.StopSound(instance.gameStartSound);
				}
			}
			catch
			{
			}
			if (_skip != null)
			{
				_skip.gameObject.SetActive(value: false);
			}
			Toast("已跳过倒计时", AmethystNotifyKind.Success);
		}
		catch (Exception ex)
		{
			Toast("跳过失败: " + ex.Message, AmethystNotifyKind.Danger);
		}
	}

	internal static void Tick(GameStartManager gs)
	{
		if (gs == null)
		{
			return;
		}
		try
		{
			EnsureSkipButton(gs);
		}
		catch
		{
		}
		bool flag = gs.startState == GameStartManager.StartingStates.Countdown;
		if (!flag)
		{
			_autoSkipped = false;
		}
		bool flag2 = AmethystConfig.EmergencySkipButton == null || AmethystConfig.EmergencySkipButton.Value;
		bool flag3 = IsHost && flag && flag2;
		if (_skip != null)
		{
			try
			{
				if (_skip.gameObject.activeSelf != flag3)
				{
					_skip.gameObject.SetActive(flag3);
				}
			}
			catch
			{
			}
		}
		if (IsHost && flag && !_autoSkipped && AmethystConfig.EmergencyAutoSkip != null && AmethystConfig.EmergencyAutoSkip.Value)
		{
			_autoSkipped = true;
			SkipCountdown();
		}
	}

	private static void EnsureSkipButton(GameStartManager gs)
	{
		if (gs == null || gs.StartButton == null || (_skip != null && _skipOwner == gs))
		{
			return;
		}
		_skip = UnityEngine.Object.Instantiate(gs.StartButton, gs.transform);
		_skip.name = "AmethystEmergencySkip";
		_skip.gameObject.SetActive(value: false);
		_skip.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
		_skip.transform.localPosition = new Vector3(2f, 0.13f, 0f);
		TextMeshPro componentInChildren = _skip.GetComponentInChildren<TextMeshPro>();
		if (componentInChildren != null)
		{
			StripTranslators(componentInChildren.gameObject);
			componentInChildren.text = "跳过";
		}
		try
		{
			SpriteRenderer component = _skip.inactiveSprites.GetComponent<SpriteRenderer>();
			SpriteRenderer component2 = _skip.activeSprites.GetComponent<SpriteRenderer>();
			Color color = new Color(0f, 0.6f, 0.6f, 1f);
			if (component != null)
			{
				component.color = color;
			}
			if (component2 != null)
			{
				component2.color = color;
			}
			Transform transform = _skip.inactiveSprites.transform.Find("Shine");
			if (transform != null)
			{
				transform.gameObject.SetActive(value: false);
			}
		}
		catch
		{
		}
		try
		{
			_skip.inactiveTextColor = Color.white;
			_skip.activeTextColor = Color.white;
		}
		catch
		{
		}
		_skip.OnClick = new Button.ButtonClickedEvent();
		_skip.OnClick.AddListener((Action)delegate
		{
			try
			{
				GameStartManager instance = DestroyableSingleton<GameStartManager>.Instance;
				if (instance != null)
				{
					instance.countDownTimer = 0f;
					if (SoundManager.Instance != null && instance.gameStartSound != null)
					{
						SoundManager.Instance.StopSound(instance.gameStartSound);
					}
				}
				if (_skip != null)
				{
					_skip.gameObject.SetActive(value: false);
				}
			}
			catch
			{
			}
		});
		_skipOwner = gs;
	}

	private static void StripTranslators(GameObject go)
	{
		if (go == null)
		{
			return;
		}
		try
		{
			MonoBehaviour[] components = go.GetComponents<MonoBehaviour>();
			for (int i = 0; i < components.Length; i++)
			{
				MonoBehaviour monoBehaviour = components[i];
				if (monoBehaviour != null && monoBehaviour.GetType().Name.Contains("Translator"))
				{
					UnityEngine.Object.Destroy(monoBehaviour);
				}
			}
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(GameStartManager), "Update")]
internal static class AmethystEmergencyLobbyPatch
{
	[HarmonyPostfix]
	private static void Postfix(GameStartManager __instance)
	{
		try
		{
			AmethystEmergency.Tick(__instance);
		}
		catch
		{
		}
	}
}
