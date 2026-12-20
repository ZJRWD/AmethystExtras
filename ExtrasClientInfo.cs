using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AmethystExtras;

internal static class ExtrasClientInfo
{
	private static readonly Dictionary<byte, string> Tags = new Dictionary<byte, string>();

	private static float _next;

	private static MethodInfo _getRemote;

	internal static void Tick()
	{
		float now = Time.unscaledTime;
		if (now < _next)
		{
			return;
		}
		_next = now + 2f;
		try
		{
			if (_getRemote == null)
			{
				Type type = AccessTools.TypeByName("Amethyst.Api.ModList");
				_getRemote = type?.GetMethod("GetRemote", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(byte) }, null);
			}
			if (_getRemote == null)
			{
				return;
			}
			Tags.Clear();
			Il2CppSystem.Collections.Generic.List<PlayerControl> all = PlayerControl.AllPlayerControls;
			for (int i = 0; i < all.Count; i++)
			{
				PlayerControl player = all[i];
				if (player != null)
				{
					string tag = BuildTag(_getRemote.Invoke(null, new object[] { player.PlayerId }));
					if (!string.IsNullOrEmpty(tag))
					{
						Tags[player.PlayerId] = tag;
					}
				}
			}
		}
		catch
		{
		}
	}

	private static string BuildTag(object list)
	{
		try
		{
			if (!(list is IEnumerable enumerable))
			{
				return string.Empty;
			}
			List<string> parts = new List<string>();
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				Type type = item.GetType();
				string id = type.GetProperty("Id")?.GetValue(item) as string;
				string name = type.GetProperty("Name")?.GetValue(item) as string;
				string version = type.GetProperty("Version")?.GetValue(item) as string;
				if (string.Equals(id, "amethyst.mod", StringComparison.Ordinal))
				{
					parts.Add("Amethyst " + version);
				}
				else if (string.Equals(id, "amethyst.extras", StringComparison.Ordinal))
				{
					parts.Add("Extras " + version);
				}
				else if (!string.IsNullOrEmpty(name))
				{
					parts.Add(name);
				}
				if (parts.Count >= 3)
				{
					break;
				}
			}
			return string.Join(" / ", parts);
		}
		catch
		{
			return string.Empty;
		}
	}

	internal static string Tag(byte playerId)
	{
		if (Tags.TryGetValue(playerId, out string tag))
		{
			return tag;
		}
		return string.Empty;
	}
}
