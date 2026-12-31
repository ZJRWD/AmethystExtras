using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Hazel;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using UnityEngine;

namespace AmethystExtras.Patches;

internal static class AmethystGuardPlus
{
	private sealed class Track
	{
		public Vector2 Pos;

		public float At;

		public int Strikes;

		public float LastStrike;

		public float Outside;

		public bool WasVent;

		public int Samples;

	}

	private sealed class KillMemo
	{
		public float At;

		public bool Blocked;

		public byte Target;
	}

	private sealed class PendingKill
	{
		public PlayerControl Actor;

		public PlayerControl Target;

		public float At;
	}

	private static readonly Dictionary<byte, Track> Tracks = new Dictionary<byte, Track>();

	private static readonly Dictionary<byte, float> LastMoveReport = new Dictionary<byte, float>();

	private static readonly Dictionary<byte, KillMemo> KillMemos = new Dictionary<byte, KillMemo>();

	private static readonly List<PendingKill> Pendings = new List<PendingKill>();

	private static readonly HashSet<string> Unkillable = new HashSet<string>();

	private static readonly HashSet<string> Flagged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, List<float>> RepairEvents = new Dictionary<string, List<float>>();

	private static readonly Regex FcRx = new Regex("^[^#\\s]{1,64}#[0-9]{4}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Vector2[] None = new Vector2[0];

	private static readonly Vector2[] ElecSkeld = new Vector2[1] { new Vector2(-10.05f, -10.24f) };

	private static readonly Vector2[] ElecMira = new Vector2[1] { new Vector2(14.74f, 21.08f) };

	private static readonly Vector2[] ElecPolus = new Vector2[1] { new Vector2(9.6f, -11.44f) };

	private static readonly Vector2[] ElecAirship = new Vector2[3]
	{
		new Vector2(-12.82f, -11.27f),
		new Vector2(30.66f, 2.08f),
		new Vector2(13.97f, 6.35f)
	};

	private static readonly Vector2[] O2Skeld = new Vector2[2]
	{
		new Vector2(6.52f, -6.61f),
		new Vector2(6.81f, -3.07f)
	};

	private static readonly Vector2[] O2Mira = new Vector2[2]
	{
		new Vector2(17.57f, 24.22f),
		new Vector2(4.03f, -0.63f)
	};

	private static readonly Vector2[] ReactorSkeld = new Vector2[2]
	{
		new Vector2(-21.28f, -1.69f),
		new Vector2(-21.28f, -8.62f)
	};

	private static readonly Vector2[] ReactorMira = new Vector2[2]
	{
		new Vector2(4.67f, 14.47f),
		new Vector2(0.24f, 14.49f)
	};

	private static readonly Vector2[] ReactorPolus = new Vector2[2]
	{
		new Vector2(24.4f, -3.05f),
		new Vector2(4.43f, -3.91f)
	};

	private static readonly Vector2[] ReactorAirship = new Vector2[2]
	{
		new Vector2(3.89f, 9.76f),
		new Vector2(11.49f, 6.35f)
	};

	private static readonly Vector2[] ReactorFungle = new Vector2[2]
	{
		new Vector2(20.95f, -6.01f),
		new Vector2(23.98f, -7.67f)
	};

	private static readonly Vector2[] CommsSkeld = new Vector2[1] { new Vector2(4.27f, -16.39f) };

	private static readonly Vector2[] CommsMira = new Vector2[4]
	{
		new Vector2(15.11f, 5.17f),
		new Vector2(13.79f, 18.9f),
		new Vector2(13.68f, 19.97f),
		new Vector2(14.46f, 19.24f)
	};

	private static readonly Vector2[] CommsPolus = new Vector2[1] { new Vector2(13.86f, -15.3f) };

	private static readonly Vector2[] CommsAirship = new Vector2[1] { new Vector2(-13.98f, 2.17f) };

	private static readonly Vector2[] CommsFungle = new Vector2[2]
	{
		new Vector2(24.57f, 13.76f),
		new Vector2(8.25f, 0.43f)
	};

	private static float _roundStart = -999f;

	private static float _nextFriendScan;

	private static float _nextTick;

	private static MeetingHud _meeting;

	private static float _meetingAt;

	private static float _meetingGraceUntil;

	private static bool _meetingWarned;

	private static float _meetingZeroSince = -1f;

	private static float _voteZeroSince = -1f;

	private static float _voteRescueAt = -1f;

	private static byte _meetingInitiatorId = byte.MaxValue;

	internal static bool IsHost
	{
		get
		{
			try
			{
				return AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
			}
			catch
			{
				return false;
			}
		}
	}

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

	internal static bool Enabled
	{
		get
		{
			try
			{
				return AmethystConfig.GPEnabled != null && AmethystConfig.GPEnabled.Value;
			}
			catch
			{
				return false;
			}
		}
	}

	internal static void Reset()
	{
		_roundStart = Time.realtimeSinceStartup;
		Tracks.Clear();
		LastMoveReport.Clear();
		KillMemos.Clear();
		Pendings.Clear();
		Unkillable.Clear();
		RepairEvents.Clear();
		_meeting = null;
		_meetingAt = 0f;
		_meetingWarned = false;
	}

	internal static void Tick()
	{
		if (!Enabled)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < _nextTick)
		{
			return;
		}
		_nextTick = realtimeSinceStartup + 0.2f;

		try
		{
			MeetingHud instance = MeetingHud.Instance;
			if (instance != _meeting)
			{
				_meeting = instance;
				_meetingAt = realtimeSinceStartup;
				_meetingWarned = false;
				_meetingZeroSince = -1f;
				_voteZeroSince = -1f;
				_voteRescueAt = -1f;
			}
			if (instance != null && (AmethystConfig.GPMeetingStuck == null || AmethystConfig.GPMeetingStuck.Value))
			{
				bool flag = instance.state == MeetingHud.MeetingStates.Discussion || instance.state == MeetingHud.MeetingStates.NotVoted || instance.state == MeetingHud.MeetingStates.Voted;
				if (!_meetingWarned && flag && instance.discussionTimer <= 0.05f)
				{
					if (_meetingZeroSince < 0f)
					{
						_meetingZeroSince = realtimeSinceStartup;
					}
					else if (realtimeSinceStartup - _meetingZeroSince > 2.5f)
					{
						_meetingWarned = true;
						PlayerControl playerControl = FindPlayer(_meetingInitiatorId);
						if (playerControl != null)
						{
							Notify("GP_MeetingStuck", AmethystNotifyKind.Warning, null, PName(playerControl));
						}
						else
						{
							Notify("GP_MeetingStuckUnknown", AmethystNotifyKind.Warning, null);
						}
					}
				}
				else
				{
					_meetingZeroSince = -1f;
				}
				bool votingPhase = instance.state == MeetingHud.MeetingStates.NotVoted || instance.state == MeetingHud.MeetingStates.Voted;
				if (votingPhase)
				{
					bool noVotes = false;
					try
					{
						noVotes = instance.GetVotesRemaining() <= 0;
					}
					catch
					{
					}
					if (noVotes)
					{
						if (_voteZeroSince < 0f)
						{
							_voteZeroSince = realtimeSinceStartup;
						}
						else if (realtimeSinceStartup - _voteZeroSince > 2.5f && realtimeSinceStartup - _voteRescueAt > 5f)
						{
							_voteRescueAt = realtimeSinceStartup;
							if (IsHost)
							{
								try
								{
									instance.CheckForEndVoting();
								}
								catch
								{
								}
							}
						}
					}
					else
					{
						_voteZeroSince = -1f;
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			MovementTick();
		}
		catch
		{
		}
		try
		{
			FriendTick();
		}
		catch
		{
		}
		try
		{
			KillTick();
		}
		catch
		{
		}
	}

	private static void MovementTick()
	{
		// Disabled: player-position/sync noise causes too many false positives.
		if (true)
		{
			return;
		}
		if (AmethystConfig.GPCheckMovement == null || !AmethystConfig.GPCheckMovement.Value)
		{
			return;
		}
		if (MeetingHud.Instance != null)
		{
			_meetingGraceUntil = Time.realtimeSinceStartup + 3f;
			return;
		}
		if (Local == null)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		bool flagLobby = ShipStatus.Instance == null && LobbyBehaviour.Instance != null;
		if (!flagLobby && ShipStatus.Instance == null)
		{
			return;
		}
		if (realtimeSinceStartup < _meetingGraceUntil)
		{
			return;
		}
		if (!flagLobby && realtimeSinceStartup - _roundStart < 8f)
		{
			return;
		}
		float num = 8f;
		try
		{
			num = AmethystConfig.GPMovementLimit.Value;
		}
		catch
		{
		}
		int num2 = 0;
		try
		{
			num2 = ((Net != null) ? Net.Ping : 0);
		}
		catch
		{
		}
		float num3 = Mathf.Max(5f, num) + Mathf.Min(3f, (float)num2 / 1000f * 3f);
		int num4 = 0;
		try
		{
			num4 = GameOptionsManager.Instance.currentNormalGameOptions.MapId;
		}
		catch
		{
		}
		Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
		for (int i = 0; i < allPlayerControls.Count; i++)
		{
			PlayerControl playerControl = allPlayerControls[i];
			try
			{
				if (playerControl == null || playerControl == Local || playerControl.Data == null || playerControl.Data.IsDead)
				{
					continue;
				}
				if (playerControl.inVent || playerControl.onLadder || playerControl.inMovingPlat)
				{
					if (Tracks.TryGetValue(playerControl.PlayerId, out var value))
					{
						value.WasVent = true;
					}
					continue;
				}
				Vector2 truePosition = playerControl.GetTruePosition();
				if (!Tracks.TryGetValue(playerControl.PlayerId, out var value2))
				{
					Tracks[playerControl.PlayerId] = new Track
					{
						Pos = truePosition,
						At = realtimeSinceStartup,
						Samples = 1
					};
					continue;
				}
				float num5 = realtimeSinceStartup - value2.At;
				if (num5 <= 0.02f || num5 > 0.8f)
				{
					value2.Pos = truePosition;
					value2.At = realtimeSinceStartup;
					value2.WasVent = playerControl.inVent;
					value2.Samples = 1;
					continue;
				}
				value2.Samples++;
				float num6 = Vector2.Distance(truePosition, value2.Pos);
				bool flag = value2.WasVent || playerControl.inVent;
				value2.WasVent = playerControl.inVent;
				if (!flagLobby && !flag && num6 > num3 && value2.Samples >= 4)
				{
					value2.Strikes++;
					value2.LastStrike = realtimeSinceStartup;
					if (num6 > num3 * 2.1f || value2.Strikes >= 2)
					{
						MoveReport(playerControl, false);
						value2.Strikes = 0;
					}
				}
				else if (realtimeSinceStartup - value2.LastStrike > 1.2f)
				{
					value2.Strikes = 0;
				}
				if (true)
				{
					bool flag2 = OutOfBounds(truePosition, flagLobby) || InsideWall(truePosition);
					if (flag2 && !flag)
					{
						value2.Outside += num5;
						if (value2.Outside > 1.8f)
						{
							MoveReport(playerControl, true);
							value2.Outside = 0f;
						}
					}
					else
					{
						value2.Outside = 0f;
					}
				}
				value2.Pos = truePosition;
				value2.At = realtimeSinceStartup;
			}
			catch
			{
			}
		}
	}

	private static void MoveReport(PlayerControl p, bool outOfRoom)
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (LastMoveReport.TryGetValue(p.PlayerId, out var value) && realtimeSinceStartup - value < 6f)
		{
			return;
		}
		LastMoveReport[p.PlayerId] = realtimeSinceStartup;
		Notify(outOfRoom ? "GP_OutOfRoom" : "GP_Move", AmethystNotifyKind.Warning, null, PName(p));
	}

	private static bool InsideWall(Vector2 pos)
	{
		try
		{
			Il2CppReferenceArray<Collider2D> il2CppReferenceArray = new Il2CppReferenceArray<Collider2D>(24);
			int num = Physics2D.OverlapPointNonAlloc(pos, il2CppReferenceArray, -1);
			for (int i = 0; i < num; i++)
			{
				Collider2D collider2D = il2CppReferenceArray[i];
				if (collider2D == null || collider2D.isTrigger)
				{
					continue;
				}
				if (collider2D.GetComponentInParent<PlayerControl>() != null)
				{
					continue;
				}
				if (collider2D.GetComponentInParent<PlainShipRoom>() != null)
				{
					continue;
				}
				if (collider2D.GetComponentInParent<Vent>() != null)
				{
					continue;
				}
				if (collider2D.GetComponentInParent<SomeKindaDoor>() != null)
				{
					continue;
				}
				return true;
			}
		}
		catch
		{
		}
		return false;
	}
	private static bool OutOfBounds(Vector2 pos, bool lobby)
	{
		try
		{
			bool hasRoom = false;
			float minX = 0f;
			float minY = 0f;
			float maxX = 0f;
			float maxY = 0f;
			if (lobby)
			{
				LobbyBehaviour lobbyBehaviour = LobbyBehaviour.Instance;
				if (lobbyBehaviour == null || lobbyBehaviour.AllRooms == null || lobbyBehaviour.AllRooms.Length == 0)
				{
					return false;
				}
				for (int i = 0; i < lobbyBehaviour.AllRooms.Length; i++)
				{
					SkeldShipRoom skeldShipRoom = lobbyBehaviour.AllRooms[i];
					if (skeldShipRoom != null && skeldShipRoom.roomArea != null)
					{
						Bounds bounds = skeldShipRoom.roomArea.bounds;
						if (!hasRoom)
						{
							minX = bounds.min.x;
							minY = bounds.min.y;
							maxX = bounds.max.x;
							maxY = bounds.max.y;
							hasRoom = true;
						}
						else
						{
							minX = Mathf.Min(minX, bounds.min.x);
							minY = Mathf.Min(minY, bounds.min.y);
							maxX = Mathf.Max(maxX, bounds.max.x);
							maxY = Mathf.Max(maxY, bounds.max.y);
						}
					}
				}
			}
			else
			{
				ShipStatus shipStatus = ShipStatus.Instance;
				if (shipStatus == null || shipStatus.AllRooms == null || shipStatus.AllRooms.Length == 0)
				{
					return false;
				}
				for (int j = 0; j < shipStatus.AllRooms.Length; j++)
				{
					PlainShipRoom plainShipRoom = shipStatus.AllRooms[j];
					if (plainShipRoom != null && plainShipRoom.roomArea != null)
					{
						Bounds bounds2 = plainShipRoom.roomArea.bounds;
						if (!hasRoom)
						{
							minX = bounds2.min.x;
							minY = bounds2.min.y;
							maxX = bounds2.max.x;
							maxY = bounds2.max.y;
							hasRoom = true;
						}
						else
						{
							minX = Mathf.Min(minX, bounds2.min.x);
							minY = Mathf.Min(minY, bounds2.min.y);
							maxX = Mathf.Max(maxX, bounds2.max.x);
							maxY = Mathf.Max(maxY, bounds2.max.y);
						}
					}
				}
			}
			if (!hasRoom || maxX <= minX || maxY <= minY)
			{
				return false;
			}
			float margin = 4f;
			return pos.x < minX - margin || pos.x > maxX + margin || pos.y < minY - margin || pos.y > maxY + margin;
		}
		catch
		{
			return false;
		}
	}

	internal static void OnMurder(PlayerControl actor, PlayerControl target, MurderResultFlags flags)
	{
		if (!Enabled || actor == null || target == null)
		{
			return;
		}
		if (AmethystConfig.GPCheckKill == null || !AmethystConfig.GPCheckKill.Value)
		{
			return;
		}
		if (actor.Data == null || target.Data == null)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup - _roundStart < 1f)
		{
			return;
		}
		bool flag = (flags & MurderResultFlags.Succeeded) != 0;
		bool flag2 = (flags & MurderResultFlags.FailedProtected) != 0 || SafeProtected(target);
		string text = SafeName(actor);
		bool flag3 = false;
		try
		{
			flag3 = actor.Data.Role != null && actor.Data.Role.TeamType == RoleTeamTypes.Impostor;
		}
		catch
		{
		}
		if (actor != Local && AmethystConfig.GPCheckKillCrew.Value && !flag3 && flag)
		{
			Notify("Notify_KillByCrewmate", AmethystNotifyKind.Danger, actor, PName(actor));
		}
		if (actor != Local && flag && AmethystConfig.GPCheckLongKill != null && AmethystConfig.GPCheckLongKill.Value)
		{
			float num = Vector2.Distance(actor.GetTruePosition(), target.GetTruePosition());
			int num2 = 2;
			try
			{
				num2 = GameOptionsManager.Instance.currentNormalGameOptions.KillDistance;
			}
			catch
			{
			}
			if (num2 < 0 || num2 > 2)
			{
				num2 = 2;
			}
			int num3 = 0;
			try
			{
				num3 = ((Net != null) ? Net.Ping : 0);
			}
			catch
			{
			}
			float num4 = 1.2f;
			try
			{
				num4 = AmethystConfig.GPKillDistanceExtra.Value;
			}
			catch
			{
			}
			float num5 = new float[3] { 1f, 1.8f, 2.5f }[num2] + num4 + Mathf.Min(1.4f, (float)num3 / 1000f * 3.5f);
			if (num > num5 + 1f)
			{
				Notify("GP_LongKill", AmethystNotifyKind.Warning, null, PName(actor), PName(target));
			}
		}
		if (actor != Local && AmethystConfig.GPCheckKillCd != null && AmethystConfig.GPCheckKillCd.Value)
		{
			float num6 = 25f;
			try
			{
				num6 = GameOptionsManager.Instance.currentNormalGameOptions.KillCooldown;
			}
			catch
			{
			}
			if (KillMemos.TryGetValue(actor.PlayerId, out var value))
			{
				float num7 = (value.Blocked ? (num6 * 0.5f) : num6);
				float num8 = realtimeSinceStartup - value.At;
				if (num8 > 0.2f && num8 < num7 * 0.55f && value.Target != target.PlayerId)
				{
					Notify("GP_KillCooldown", AmethystNotifyKind.Warning, actor, PName(actor));
				}
			}
			KillMemos[actor.PlayerId] = new KillMemo
			{
				At = realtimeSinceStartup,
				Blocked = flag2,
				Target = target.PlayerId
			};
		}
		if (AmethystConfig.GPCheckUnkillable != null && AmethystConfig.GPCheckUnkillable.Value && flag && !flag2)
		{
			Pendings.Add(new PendingKill
			{
				Actor = actor,
				Target = target,
				At = realtimeSinceStartup + 1.1f
			});
		}
	}

	private static void KillTick()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		for (int num = Pendings.Count - 1; num >= 0; num--)
		{
			PendingKill pendingKill = Pendings[num];
			if (!(realtimeSinceStartup < pendingKill.At))
			{
				Pendings.RemoveAt(num);
				try
				{
					if (!(pendingKill.Target == null) && !(pendingKill.Actor == null) && pendingKill.Target.Data != null && !pendingKill.Target.Data.IsDead && !SafeProtected(pendingKill.Target) && MeetingHud.Instance == null && Unkillable.Add(pendingKill.Actor.PlayerId + ">" + pendingKill.Target.PlayerId))
					{
						Notify("GP_Unkillable", AmethystNotifyKind.Danger, null, PName(pendingKill.Target), PName(pendingKill.Actor));
					}
				}
				catch
				{
				}
			}
		}
	}

	private static void FriendTick()
	{
		if (AmethystConfig.GPCheckFriend == null || !AmethystConfig.GPCheckFriend.Value)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < _nextFriendScan)
		{
			return;
		}
		_nextFriendScan = realtimeSinceStartup + 0.2f;
		InnerNetClient net = Net;
		if (net == null || net.allClients == null)
		{
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			for (int i = 0; i < net.allClients.Count; i++)
			{
				ClientData clientData = net.allClients[i];
				if (clientData == null)
				{
					continue;
				}
				string text = (clientData.FriendCode ?? "").Trim();
				string text2 = text.Split('#')[0].Trim().ToLowerInvariant();
				string text3 = string.IsNullOrEmpty(clientData.PlayerName) ? ("client " + clientData.Id) : clientData.PlayerName;
				if (clientData.Id != net.ClientId)
				{
					if (!string.IsNullOrEmpty(text2) && dictionary.ContainsKey(text2) && AmethystConfig.GPCheckFriendDuplicate.Value)
					{
						FriendFlag(clientData, false, "GP_FriendDuplicate", PName(clientData), text3);
					}
					else if (!string.IsNullOrEmpty(text2))
					{
						dictionary[text2] = text3;
					}
					if (string.IsNullOrEmpty(text) && AmethystConfig.GPCheckFriendEmpty.Value)
					{
						FriendFlag(clientData, false, "GP_FriendEmpty", PName(clientData));
					}
					else if (!FcRx.IsMatch(text) && AmethystConfig.GPCheckFriendFormat.Value)
					{
						FriendFlag(clientData, false, "Notify_InvalidFC", PName(clientData));
					}
				}
			}
		}
		catch
		{
		}
	}

	private static void FriendFlag(ClientData c, bool ban, string key, params object[] args)
	{
		string text = c.Id + "|" + key;
		if (!Flagged.Add(text))
		{
			return;
		}
		Notify(key, AmethystNotifyKind.Warning, null, args);
		// Friend-code findings are warnings only; never auto kick/ban.
	}

	internal static bool OnShipRpc(ShipStatus ship, byte callId, MessageReader reader)
	{
		if (!Enabled || reader == null || ship == null || callId != 35)
		{
			return true;
		}
		bool flag = AmethystConfig.GPCheckSabotage != null && AmethystConfig.GPCheckSabotage.Value;
		bool flag2 = AmethystConfig.GPCheckRepair != null && AmethystConfig.GPCheckRepair.Value;
		if (!flag && !flag2)
		{
			return true;
		}
		int position = reader.Position;
		try
		{
			if (reader.BytesRemaining < 3)
			{
				return true;
			}
			int num = reader.ReadByte();
			PlayerControl actor = null;
			try
			{
				actor = MessageExtensions.ReadNetObject<PlayerControl>(reader);
			}
			catch
			{
			}
			if (actor == null || actor == Local)
			{
				return true;
			}
			if (reader.BytesRemaining < 1)
			{
				return true;
			}
			int num2 = reader.ReadByte();
			if (flag && IsStart(num, num2) && CheckStart(ship, actor, num))
			{
				return false;
			}
			if (flag2 && IsRepair(num, num2) && CheckRepair(ship, actor, num))
			{
				return false;
			}
		}
		catch
		{
		}
		finally
		{
			try
			{
				reader.Position = position;
			}
			catch
			{
			}
		}
		return true;
	}

	private static bool CheckStart(ShipStatus ship, PlayerControl actor, int sys)
	{
		string text = SafeName(actor);
		float now = Time.realtimeSinceStartup;
		bool isImpostor = false;
		try
		{
			isImpostor = actor.Data != null && actor.Data.Role != null && actor.Data.Role.TeamType == RoleTeamTypes.Impostor;
		}
		catch { }
		int mapId = 0;
		try { mapId = GameOptionsManager.Instance.currentNormalGameOptions.MapId; } catch { }
		bool flagged = false;
		bool isDoor = sys == 16;
		bool major = IsMajor(sys);
		bool critical = IsCritical(sys);
		if (!isImpostor && AmethystConfig.GPCheckSabCrew != null && AmethystConfig.GPCheckSabCrew.Value)
		{
			Notify("Notify_SabotageByCrew", AmethystNotifyKind.Danger, actor, PName(actor));
			flagged = true;
		}
		if (AmethystConfig.GPCheckSabGrace != null && AmethystConfig.GPCheckSabGrace.Value)
		{
			float grace = 10f;
			try { grace = AmethystConfig.GPSabotageGrace.Value; } catch { }
			bool polusDoor = isDoor && mapId == 2;
			if (!polusDoor && now - _roundStart < grace)
			{
				Notify("GP_SabGrace", AmethystNotifyKind.Warning, null, PName(actor), SysName(sys));
				flagged = true;
			}
		}
		bool anyMajor = AnyMajorActive(ship);
		bool anyCritical = AnyCriticalActive(ship);
		if (AmethystConfig.GPCheckMultiSab != null && AmethystConfig.GPCheckMultiSab.Value && major && anyMajor)
		{
			Notify("Notify_MultiSabotage", AmethystNotifyKind.Danger, actor, PName(actor));
			flagged = true;
		}
		if (AmethystConfig.GPCheckDoors != null && AmethystConfig.GPCheckDoors.Value)
		{
			if (isDoor && mapId != 2 && anyCritical)
			{
				// Skeld/Dleks, Airship and Fungle forbid closing doors during a critical sabotage.
				// Mira has no doors; Polus allows doors at any time.
				Notify("GP_DoorsDuringSab", AmethystNotifyKind.Danger, actor, PName(actor));
				flagged = true;
			}
			else if (critical && (mapId == 0 || mapId == 3) && AnyDoorActive(ship))
			{
				// Skeld/Dleks: closed doors block starting a critical sabotage.
				Notify("Notify_MultiSabotage", AmethystNotifyKind.Danger, actor, PName(actor));
				flagged = true;
			}
		}
		return flagged && IsHost && (AmethystConfig.GPBlockSabotage == null || AmethystConfig.GPBlockSabotage.Value);
	}
	private static bool CheckRepair(ShipStatus ship, PlayerControl actor, int sys)
	{
		int mapId = 0;
		try { mapId = GameOptionsManager.Instance.currentNormalGameOptions.MapId; } catch { }
		float near = 0f;
		bool nearConsole = NearConsole(mapId, sys, actor.GetTruePosition(), out near);
		float limit = 8f;
		try { limit = AmethystConfig.GPRepairDistance.Value; } catch { }
		int ping = 0;
		try { if (Net != null) ping = Net.Ping; } catch { }
		limit += Mathf.Min(3f, Mathf.Max(0, ping) / 1000f * 4f);
		if (!nearConsole && near > limit && AmethystConfig.GPCheckRemoteRepair != null && AmethystConfig.GPCheckRemoteRepair.Value)
		{
			Notify("GP_RemoteRepair", AmethystNotifyKind.Warning, actor, PName(actor), SysName(sys));
			if (IsHost && AmethystConfig.GPBlockRepair != null && AmethystConfig.GPBlockRepair.Value)
			{
				return true;
			}
		}
		if (AmethystConfig.GPCheckRepairStuck == null || !AmethystConfig.GPCheckRepairStuck.Value || !IsSystemActive(ship, sys))
		{
			return false;
		}
		string key = actor.PlayerId + "|" + sys;
		if (!RepairEvents.TryGetValue(key, out var events))
		{
			events = new List<float>();
			RepairEvents[key] = events;
		}
		float now = Time.realtimeSinceStartup;
		float window = (sys == 7) ? 5f : 10f;
		int threshold = (sys == 7) ? 8 : 4;
		events.RemoveAll(delegate(float x) { return now - x > window; });
		events.Add(now);
		if (events.Count >= threshold)
		{
			Notify("GP_RepairStuck", AmethystNotifyKind.Warning, null, PName(actor), SysName(sys));
			events.Clear();
		}
		return false;
	}

	private static bool IsSystemActive(ShipStatus ship, int sys)
	{
		try
		{
			if (ship == null || ship.Systems == null) return false;
			ISystemType raw;
			if (!ship.Systems.TryGetValue((SystemTypes)sys, out raw) || raw == null) return false;
			switch (sys)
			{
				case 7: { var s = ((Il2CppObjectBase)raw).TryCast<SwitchSystem>(); return s != null && s.IsActive; }
				case 3:
				case 21: { var s = ((Il2CppObjectBase)raw).TryCast<ReactorSystemType>(); return s != null && s.IsActive; }
				case 8: { var s = ((Il2CppObjectBase)raw).TryCast<LifeSuppSystemType>(); return s != null && s.IsActive; }
				case 14:
				{
					var hq = ((Il2CppObjectBase)raw).TryCast<HqHudSystemType>();
					if (hq != null && hq.IsActive) return true;
					var ho = ((Il2CppObjectBase)raw).TryCast<HudOverrideSystemType>();
					return ho != null && ho.IsActive;
				}
				case 57: { var s = ((Il2CppObjectBase)raw).TryCast<MushroomMixupSabotageSystem>(); return s != null && s.IsActive; }
			}
		}
		catch { }
		return false;
	}
	private static bool IsStart(int sys, int amount)
	{
		if (sys == 16)
		{
			// Doors use bit 0x40 for "close doors", low bits select the room.
			return (amount & 0x40) != 0;
		}
		if (sys != 3 && sys != 7 && sys != 8 && sys != 14 && sys != 17 && sys != 21 && sys != 57)
		{
			return false;
		}
		if (sys == 17)
		{
			return true;
		}
		if (sys == 57)
		{
			return amount == 1;
		}
		if (amount < 0)
		{
			return false;
		}
		return (amount & 0x80) != 0;
	}

	private static bool IsRepair(int sys, int amount)
	{
		if (sys == 3 || sys == 8 || sys == 14 || sys == 21 || sys == 58 || sys == 57)
		{
			if (sys == 57)
			{
				return amount != 1;
			}
			return amount == 16 || amount == 17;
		}
		if (sys == 7)
		{
			return amount >= 0 && amount <= 4;
		}
		return false;
	}

	private static bool IsMajor(int sys)
	{
		return sys == 3 || sys == 7 || sys == 8 || sys == 14 || sys == 21 || sys == 57;
	}

	private static bool IsCritical(int sys)
	{
		return sys == 3 || sys == 8 || sys == 21;
	}

	private static bool AnyCriticalActive(ShipStatus ship)
	{
		try
		{
			if (ship == null || ship.Systems == null) return false;
			ISystemType raw;
			foreach (SystemTypes t in new[] { (SystemTypes)3, (SystemTypes)8, (SystemTypes)21 })
			{
				if (!ship.Systems.TryGetValue(t, out raw) || raw == null) continue;
				var reactor = ((Il2CppObjectBase)raw).TryCast<ReactorSystemType>();
				if (reactor != null && reactor.IsActive) return true;
				var life = ((Il2CppObjectBase)raw).TryCast<LifeSuppSystemType>();
				if (life != null && life.IsActive) return true;
			}
		}
		catch { }
		return false;
	}

	private static bool AnyMajorActive(ShipStatus ship)
	{
		try
		{
			if (ship == null || ship.Systems == null)
			{
				return false;
			}
			if (ship.Systems.TryGetValue(SystemTypes.Electrical, out var value) && value != null)
			{
				SwitchSystem switchSystem = ((Il2CppObjectBase)value).TryCast<SwitchSystem>();
				if (switchSystem != null && switchSystem.IsActive)
				{
					return true;
				}
			}
			if (ship.Systems.TryGetValue(SystemTypes.Reactor, out value) && value != null)
			{
				ReactorSystemType reactorSystemType = ((Il2CppObjectBase)value).TryCast<ReactorSystemType>();
				if (reactorSystemType != null && reactorSystemType.IsActive)
				{
					return true;
				}
			}
			if (ship.Systems.TryGetValue(SystemTypes.Laboratory, out value) && value != null)
			{
				ReactorSystemType reactorSystemType2 = ((Il2CppObjectBase)value).TryCast<ReactorSystemType>();
				if (reactorSystemType2 != null && reactorSystemType2.IsActive)
				{
					return true;
				}
			}
			if (ship.Systems.TryGetValue(SystemTypes.LifeSupp, out value) && value != null)
			{
				LifeSuppSystemType lifeSuppSystemType = ((Il2CppObjectBase)value).TryCast<LifeSuppSystemType>();
				if (lifeSuppSystemType != null && lifeSuppSystemType.IsActive)
				{
					return true;
				}
			}
			if (ship.Systems.TryGetValue(SystemTypes.Comms, out value) && value != null)
			{
				HudOverrideSystemType hudOverrideSystemType = ((Il2CppObjectBase)value).TryCast<HudOverrideSystemType>();
				if (hudOverrideSystemType != null && hudOverrideSystemType.IsActive)
				{
					return true;
				}
				HqHudSystemType hqHudSystemType = ((Il2CppObjectBase)value).TryCast<HqHudSystemType>();
				if (hqHudSystemType != null && hqHudSystemType.IsActive)
				{
					return true;
				}
			}
			if (ship.Systems.TryGetValue(SystemTypes.MushroomMixupSabotage, out value) && value != null)
			{
				MushroomMixupSabotageSystem mushroomMixupSabotageSystem = ((Il2CppObjectBase)value).TryCast<MushroomMixupSabotageSystem>();
				if (mushroomMixupSabotageSystem != null && mushroomMixupSabotageSystem.IsActive)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool AnyDoorActive(ShipStatus ship)
	{
		try
		{
			if (ship == null || ship.Systems == null) return false;
			ISystemType raw;
			if (!ship.Systems.TryGetValue(SystemTypes.Doors, out raw) || raw == null) return false;
			var doors = ((Il2CppObjectBase)raw).TryCast<DoorsSystemType>();
			return doors != null && doors.IsActive;
		}
		catch { return false; }
	}

	private static Vector2[] Panels(int map, int sys)
	{
		SystemTypes systemTypes = (SystemTypes)(byte)sys;
		int num = ((map == 3) ? 0 : map);
		if (systemTypes == SystemTypes.Reactor || systemTypes == SystemTypes.Laboratory || systemTypes == SystemTypes.HeliSabotage)
		{
			return num switch
			{
				0 => ReactorSkeld, 
				1 => ReactorMira, 
				2 => ReactorPolus, 
				4 => ReactorAirship, 
				5 => ReactorFungle, 
				_ => None, 
			};
		}
		if (systemTypes == SystemTypes.Electrical)
		{
			return num switch
			{
				0 => ElecSkeld, 
				1 => ElecMira, 
				2 => ElecPolus, 
				4 => ElecAirship, 
				_ => None, 
			};
		}
		if (systemTypes == SystemTypes.LifeSupp)
		{
			return num switch
			{
				0 => O2Skeld, 
				1 => O2Mira, 
				_ => None, 
			};
		}
		if (systemTypes == SystemTypes.Comms)
		{
			return num switch
			{
				0 => CommsSkeld, 
				1 => CommsMira, 
				2 => CommsPolus, 
				4 => CommsAirship, 
				5 => CommsFungle, 
				_ => None, 
			};
		}
		return None;
	}

	private static bool NearConsole(int map, int sys, Vector2 pos, out float nearest)
	{
		nearest = float.MaxValue;
		Vector2[] array = Panels(map, sys);
		if (array == null || array.Length == 0)
		{
			return true;
		}
		for (int i = 0; i < array.Length; i++)
		{
			float num = Vector2.Distance(pos, array[i]);
			if (num < nearest)
			{
				nearest = num;
			}
		}
		return nearest <= 5.5f;
	}

	private static bool SafeProtected(PlayerControl p)
	{
		try
		{
			return p.protectedByGuardianThisRound;
		}
		catch
		{
			return false;
		}
	}

	internal static string SafeName(PlayerControl p)
	{
		try
		{
			return (p != null && p.Data != null) ? p.Data.PlayerName : "?";
		}
		catch
		{
		}
		try
		{
			return (p != null && p.Data != null) ? p.Data.PlayerName : "?";
		}
		catch
		{
			return "?";
		}
	}

	internal static void Notify(string key, AmethystNotifyKind kind, PlayerControl punishTarget, params object[] args)
	{
		try
		{
			string text = AmethystText.T(key, args);
			if (string.IsNullOrEmpty(text) || text == key)
			{
				return;
			}
			try
			{
				AmethystEventCat cat = AmethystEventCat.Other;
				if (key.StartsWith("Notify_Kill") || key.StartsWith("GP_Kill") || key == "GP_Unkillable")
				{
					cat = AmethystEventCat.Kill;
				}
				else if (key.StartsWith("Notify_Sab") || key.StartsWith("Notify_Multi") || key.StartsWith("Notify_Rapid") || key.StartsWith("GP_Re") || key.StartsWith("GP_Sab"))
				{
					cat = AmethystEventCat.Sabotage;
				}
				AmethystEventLog.Add(text, kind, cat);
			}
			catch
			{
			}
			try
			{
				AmethystToast.PushForce(AmethystText.T("Guard"), text, 5f, kind);
			}
			catch
			{
			}
		}
		catch
		{
		}
	}

	internal static string PName(PlayerControl p)
	{
		try
		{
			if (p == null)
			{
				return AmethystText.T("Unknown");
			}
			string text = SafeName(p);
			try
			{
				int colorId = ((p.Data != null && p.Data.DefaultOutfit != null) ? p.Data.DefaultOutfit.ColorId : (-1));
				if (colorId >= 0)
				{
					string text2 = Palette.GetColorName(colorId);
					if (!string.IsNullOrEmpty(text2))
					{
						text = text + "（" + text2 + "）";
					}
				}
			}
			catch
			{
			}
			return text;
		}
		catch
		{
			return "?";
		}
	}

	internal static string PName(ClientData c)
	{
		try
		{
			if (c == null)
			{
				return AmethystText.T("Unknown");
			}
			if (c.Character != null)
			{
				return PName(c.Character);
			}
			string text = (string.IsNullOrEmpty(c.PlayerName) ? ("#" + c.Id) : c.PlayerName.Trim());
			return text + " [" + c.Id + "]";
		}
		catch
		{
			return "?";
		}
	}

	private static PlayerControl FindPlayer(byte id)
	{
		try
		{
			Il2CppSystem.Collections.Generic.List<PlayerControl> allPlayerControls = PlayerControl.AllPlayerControls;
			for (int i = 0; i < allPlayerControls.Count; i++)
			{
				PlayerControl playerControl = allPlayerControls[i];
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
	private static string SysName(int sys)
	{
		try
		{
			return ((SystemTypes)sys).ToString();
		}
		catch
		{
			return "#" + sys;
		}
	}

	private static void TryPunish(PlayerControl actor)
	{
		try
		{
			if (actor == null || !IsHost || AmethystConfig.GPAutoPunish == null || !AmethystConfig.GPAutoPunish.Value || Net == null)
			{
				return;
			}
			string text = ((AmethystConfig.GPPunishAction != null) ? AmethystConfig.GPPunishAction.Value : "Kick");
			if (!string.IsNullOrEmpty(text) && !string.Equals(text, "Null", StringComparison.OrdinalIgnoreCase) && !string.Equals(text, "Warn", StringComparison.OrdinalIgnoreCase) && !string.Equals(text, "None", StringComparison.OrdinalIgnoreCase))
			{
				Net.KickPlayer(actor.OwnerId, string.Equals(text, "Ban", StringComparison.OrdinalIgnoreCase));
			}
		}
		catch
		{
		}
	}

	internal static void NoteMeetingInitiator(PlayerControl p)
	{
		try
		{
			if (p != null)
			{
				_meetingInitiatorId = p.PlayerId;
			}
		}
		catch
		{
		}
	}
}

public sealed class AmethystGuardPlusTick : MonoBehaviour
{
	public void Update()
	{
		try
		{
			AmethystGuardPlus.Tick();
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(PlayerControl), "MurderPlayer")]
internal static class AmethystGuardPlusKillPatch
{
	[HarmonyPostfix]
	private static void Postfix(PlayerControl __instance, PlayerControl target, MurderResultFlags resultFlags)
	{
		try
		{
			AmethystGuardPlus.OnMurder(__instance, target, resultFlags);
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(ShipStatus), "HandleRpc")]
internal static class AmethystGuardPlusShipRpcPatch
{
	[HarmonyPrefix]
	private static bool Prefix(ShipStatus __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
	{
		try
		{
			return AmethystGuardPlus.OnShipRpc(__instance, callId, reader);
		}
		catch
		{
			return true;
		}
	}
}

[HarmonyPatch(typeof(ShipStatus), "Begin")]
internal static class AmethystGuardPlusRoundPatch
{
	[HarmonyPostfix]
	private static void Postfix()
	{
		try
		{
			AmethystGuardPlus.Reset();
		}
		catch
		{
		}
	}
}
[HarmonyPatch(typeof(PlayerControl), "StartMeeting")]
internal static class AmethystGuardPlusMeetingStartPatch
{
	[HarmonyPostfix]
	private static void Postfix(PlayerControl __instance)
	{
		try
		{
			AmethystGuardPlus.NoteMeetingInitiator(__instance);
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(PlayerControl), "RpcStartMeeting")]
internal static class AmethystGuardPlusMeetingRpcPatch
{
	[HarmonyPrefix]
	private static void Prefix(PlayerControl __instance)
	{
		try
		{
			AmethystGuardPlus.NoteMeetingInitiator(__instance);
		}
		catch
		{
		}
	}
}