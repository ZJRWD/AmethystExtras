using System;
using UnityEngine;
using AmethystExtras.Patches;
using BepInEx.Configuration;

namespace AmethystExtras;

internal static class ExtrasUi
{
	internal static bool Open;

	internal static bool AmethystOpened;

	private static ConfigEntry<float> _cfgX;

	private static ConfigEntry<float> _cfgY;
	private static float _openAx;
	private static float _openAv;
	private static bool _wasOpen;

	private static Rect _win = new Rect(330f, 6f, 560f, 750f);

	private static float _playerScroll;
	private static string _identityText = string.Empty;
	private static bool _identityFocus;

	private static float _btnX = 18f;

	private static float _btnY = 18f;

	private static bool _btnDown;

	private static bool _btnDrag;

	private static Vector2 _btnGrab;

	private static Vector2 _btnDownPos;

	private static bool _winDown;

	private static Vector2 _winGrab;

	private static GUIStyle _title;

	private static GUIStyle _section;

	private static GUIStyle _label;

	private static GUIStyle _small;

	private static GUIStyle _row;
	private static int _lastInputFrame = -1;

	internal static void Init(ConfigEntry<float> x, ConfigEntry<float> y)
	{
		_cfgX = x;
		_cfgY = y;
		if (_cfgX != null) _btnX = Mathf.Clamp(_cfgX.Value, 2f, Mathf.Max(2f, (float)Screen.width - 142f));
		if (_cfgY != null) _btnY = Mathf.Clamp(_cfgY.Value, 2f, Mathf.Max(2f, (float)Screen.height - 46f));
	}

	internal static void OpenPanel()
	{
		Open = true;
		_openAx = 0f;
		_openAv = 0f;
	}

	internal static void UpdateAnimation()
	{
		float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
		if (dt <= 0f) return;
		int steps = ((dt > 0.02f) ? 3 : 1);
		float h = dt / (float)steps;
		for (int i = 0; i < steps; i++)
		{
			_openAv += (260f * (1f - _openAx) - 17.5f * _openAv) * h;
			_openAx += _openAv * h;
		}
		if (_openAx > 1f) { _openAx = 1f; _openAv = 0f; }
	}

	private static float SmoothSat(float x)
	{
		x = Mathf.Clamp01(x);
		return x * x * (3f - 2f * x);
	}

	private static Color A(Color c, float a)
	{
		return new Color(c.r, c.g, c.b, a);
	}

	private static Rect ButtonRect()
	{
		return new Rect(_btnX, _btnY, 140f, 44f);
	}

	private static Rect WindowRect()
	{
		return _win;
	}

	private static void EnsureStyles()
	{
		if (_title == null)
		{
			AmethystPalette p = AmethystStyle.Current;
			_title = new GUIStyle(GUI.skin.label);
			_title.alignment = TextAnchor.MiddleLeft;
			_title.fontStyle = FontStyle.Bold;
			_title.fontSize = 22;
			_title.normal.textColor = p.Text;
			_section = new GUIStyle(GUI.skin.label);
			_section.fontStyle = FontStyle.Bold;
			_section.fontSize = 16;
			_section.normal.textColor = p.Text;
			_label = new GUIStyle(GUI.skin.label);
			_label.fontSize = 15;
			_label.normal.textColor = p.Text;
			_small = new GUIStyle(GUI.skin.label);
			_small.alignment = TextAnchor.MiddleCenter;
			_small.fontStyle = FontStyle.Bold;
			_small.fontSize = 15;
			_row = new GUIStyle(GUI.skin.label);
			_row.alignment = TextAnchor.MiddleLeft;
			_row.fontSize = 15;
			_row.wordWrap = false;
			_row.clipping = TextClipping.Clip;
			_row.normal.textColor = p.Text;
		}
	}

	internal static void UpdateButton()
	{
		try
		{
			EnsureStyles();
			UpdateAnimation();
			if (Open && Input.GetKeyDown(KeyCode.Escape))
			{
				Open = false;
			}
			if (Open || AmethystOpened)
			{
				_btnDown = false;
				_btnDrag = false;
				return;
			}
			Vector2 mouse = Input.mousePosition;
			Vector2 gui = new Vector2(mouse.x, (float)Screen.height - mouse.y);
			Rect r = ButtonRect();
			if (Input.GetMouseButtonDown(0) && r.Contains(gui))
			{
				_btnDown = true;
				_btnDrag = false;
				_btnGrab = gui - new Vector2(r.x, r.y);
				_btnDownPos = gui;
			}
			if (!_btnDown)
			{
				return;
			}
			if (Input.GetMouseButton(0))
			{
				if (!_btnDrag && (gui - _btnDownPos).sqrMagnitude > 64f)
				{
					_btnDrag = true;
				}
				if (_btnDrag)
				{
					_btnX = Mathf.Clamp(gui.x - _btnGrab.x, 2f, (float)Screen.width - 142f);
					_btnY = Mathf.Clamp(gui.y - _btnGrab.y, 2f, (float)Screen.height - 46f);
				}
			}
			else if (Input.GetMouseButtonUp(0))
			{
				if (!_btnDrag && r.Contains(gui))
				{
					if (Open) { Open = false; } else { OpenPanel(); }
				}
				_btnDown = false;
				_btnDrag = false;
				if (_cfgX != null) _cfgX.Value = _btnX;
				if (_cfgY != null) _cfgY.Value = _btnY;
			}
			else
			{
				_btnDown = false;
				_btnDrag = false;
			}
		}
		catch
		{
		}
	}

	internal static void Draw()
	{
		try
		{
			EnsureStyles();
			int depth = GUI.depth;
			GUI.depth = -10;
			DrawButton();
			if (Open)
			{
				DrawWindow();
			}
			GUI.depth = depth;
		}
		catch
		{
			GUI.depth = 0;
		}
	}

	private static void DrawButton()
	{
		if (Open || AmethystOpened)
		{
			return;
		}
		if (Event.current == null || Event.current.type != EventType.Repaint)
		{
			return;
		}
		AmethystPalette p = AmethystStyle.Current;
		Rect r = ButtonRect();
		bool hover = r.Contains(Event.current.mousePosition);
		AmethystStyle.Halo(new Rect(r.x - 3f, r.y + 4f, r.width + 6f, r.height + 8f), A(Color.black, 0.55f), 4, 10);
		Color fill = hover ? new Color(0.1f, 0.105f, 0.12f, 0.97f) : new Color(0.045f, 0.047f, 0.057f, 0.96f);
		AmethystStyle.FillRounded(r, fill, 4);
		AmethystStyle.Fill(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 1f), A(Color.white, 0.1f));
		AmethystStyle.Fill(new Rect(r.x + 1f, r.yMax - 2f, r.width - 2f, 1f), A(Color.black, 0.35f));
		GUI.color = A(Color.black, 0.55f);
		GUI.Label(new Rect(r.x, r.y + 1f, r.width, r.height), "扩展", _small);
		GUI.color = Color.white;
		GUI.Label(r, "扩展", _small);
	}

	private static void DrawWindow()
	{
		AmethystPalette p = AmethystStyle.Current;
		float openAlpha = Mathf.Clamp01(_openAx);
		Color oldGui = GUI.color;
		AmethystStyle.Fill(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), new Color(0.02f, 0.02f, 0.022f, 0.34f * openAlpha));
		GUI.color = new Color(1f, 1f, 1f, SmoothSat(_openAx * 1.35f));
		Rect win = WindowRect();
		Rect header = new Rect(win.x, win.y, win.width - 44f, 44f);
		Event e = Event.current;
		if (e != null)
		{
			if (e.type == EventType.MouseDown && e.button == 0 && header.Contains(e.mousePosition))
			{
				_winDown = true;
				_winGrab = e.mousePosition - new Vector2(win.x, win.y);
				e.Use();
			}
			else if (e.type == EventType.MouseDrag && _winDown)
			{
				_win.x = Mathf.Clamp(e.mousePosition.x - _winGrab.x, 0f, (float)Screen.width - _win.width);
				_win.y = Mathf.Clamp(e.mousePosition.y - _winGrab.y, 0f, (float)Screen.height - _win.height);
				e.Use();
			}
			else if (e.type == EventType.MouseUp)
			{
				_winDown = false;
			}
		}
		AmethystStyle.FillRounded(new Rect(win.x, win.y, win.width, win.height), A(Color.white, 0.07f), 14);
		AmethystStyle.FillRounded(new Rect(win.x + 1f, win.y + 1f, win.width - 2f, win.height - 2f), new Color(p.Window.r, p.Window.g, p.Window.b, 0.94f), 13);
		AmethystStyle.Fill(new Rect(win.x + 14f, win.y + 1f, win.width - 28f, 1f), A(Color.white, 0.05f));
		_title.normal.textColor = p.Text;
		GUI.Label(new Rect(win.x + 22f, win.y + 8f, win.width - 100f, 30f), "Amethyst 扩展", _title);
		if (SmallButton(new Rect(win.x + win.width - 38f, win.y + 10f, 26f, 26f), "×", A(p.Accent, 0.9f)))
		{
			Open = false;
		}
		float contentX = win.x + 16f;
		float contentW = win.width - 32f;
		DrawEmergency(new Rect(contentX, win.y + 58f, contentW, 132f));
		DrawPlayers(new Rect(contentX, win.y + 198f, contentW, 172f));
		DrawGuard(new Rect(contentX, win.y + 378f, contentW, 270f));
		DrawIdentity(new Rect(contentX, win.y + 656f, contentW, 86f));
		GUI.color = oldGui;
	}

	private static void DrawEmergency(Rect card)
	{
		DrawCard(card, "应急操作");
		float x = card.x + 12f;
		float y = card.y + 42f;
		float w = card.width - 24f;
		float bw = (w - 10f) / 2f;
		AmethystPalette p = AmethystStyle.Current;
		if (SmallButton(new Rect(x, y, bw, 32f), "强制修复", p.Accent))
		{
			AmethystEmergency.RepairAll();
		}
		if (SmallButton(new Rect(x + bw + 10f, y, bw, 32f), "结束会议", p.Accent))
		{
			AmethystEmergency.CloseMeeting();
		}
		if (SmallButton(new Rect(x, y + 38f, bw, 32f), "远程开会", p.Accent))
		{
			AmethystEmergency.ForceMeeting();
		}
		if (SmallButton(new Rect(x + bw + 10f, y + 38f, bw, 32f), "强制结算", p.Accent))
		{
			AmethystEmergency.ForceCrewWin();
		}
	}

	private static void DrawPlayers(Rect card)
	{
		DrawCard(card, "玩家 / 踢出封禁");
		AmethystPalette p = AmethystStyle.Current;
		float x = card.x + 12f;
		float listY = card.y + 42f;
		float listW = card.width - 24f;
		float listH = 80f;
		Il2CppSystem.Collections.Generic.List<PlayerControl> all = PlayerControl.AllPlayerControls;
		int count = ((all != null) ? all.Count : 0);
		Rect view = new Rect(x, listY, listW, listH);
		float contentH = Mathf.Max(1f, (float)count * 28f);
		float maxScroll = Mathf.Max(0f, contentH - listH);
		if (Event.current != null && Event.current.type == EventType.ScrollWheel && view.Contains(Event.current.mousePosition))
		{
			_playerScroll = Mathf.Clamp(_playerScroll + Event.current.delta.y * 18f, 0f, maxScroll);
			Event.current.Use();
		}
		_playerScroll = Mathf.Clamp(_playerScroll, 0f, maxScroll);
		{
			GUI.BeginGroup(view);
			for (int i = 0; i < count; i++)
			{
				PlayerControl player = all[i];
				if (player == null || player.Data == null)
				{
					continue;
				}
				Rect row = new Rect(0f, (float)i * 28f - _playerScroll, listW - 10f, 26f);
				if (row.y + row.height < 0f || row.y > listH)
				{
					continue;
				}
				bool selected = (int)AmethystEmergency.Selected == (int)player.PlayerId;
				bool isLocal = player == PlayerControl.LocalPlayer;
				string name = player.Data.PlayerName;
				string color = string.Empty;
				try
				{
					int colorId = ((player.Data.DefaultOutfit != null) ? player.Data.DefaultOutfit.ColorId : (-1));
					if (colorId >= 0)
					{
						color = Palette.GetColorName(colorId);
					}
				}
				catch
				{
				}
				if (Event.current != null && Event.current.type == EventType.Repaint)
				{
					if (row.Contains(Event.current.mousePosition))
					{
						AmethystStyle.FillRounded(row, A(Color.white, 0.05f), 5);
					}
					if (selected)
					{
						AmethystStyle.FillRounded(row, A(p.Accent, 0.22f), 5);
					}
					_row.normal.textColor = (selected ? Color.white : p.Text);
					string clientTag = ExtrasClientInfo.Tag(player.PlayerId);
					GUI.Label(new Rect(row.x + 8f, row.y, row.width - 8f, row.height), name + "（" + color + "）" + (isLocal ? "（你）" : string.Empty) + (string.IsNullOrEmpty(clientTag) ? string.Empty : "  [" + clientTag + "]"), _row);
				}
				if (!isLocal && Clicked(row))
				{
					AmethystEmergency.Selected = player.PlayerId;
				}
			}
			GUI.EndGroup();
		}
		if (contentH > listH)
		{
			float trackH = listH - 4f;
			float thumbH = Mathf.Max(28f, trackH * (listH / contentH));
			float thumbY = listY + 2f + (trackH - thumbH) * (_playerScroll / maxScroll);
			AmethystStyle.FillRounded(new Rect(x + listW - 4f, listY + 2f, 3f, trackH), A(Color.white, 0.05f), 1);
			AmethystStyle.FillRounded(new Rect(x + listW - 4f, thumbY, 3f, thumbH), A(p.Accent, 0.55f), 1);
		}
		float by = card.y + card.height - 44f;
		float bw = (card.width - 24f - 10f) / 2f;
		if (SmallButton(new Rect(x, by, bw, 32f), "踢出选中", new Color(0.9f, 0.3f, 0.3f, 0.9f)))
		{
			AmethystEmergency.Kick(ban: false);
		}
		if (SmallButton(new Rect(x + bw + 10f, by, bw, 32f), "封禁选中", new Color(0.9f, 0.3f, 0.3f, 0.9f)))
		{
			AmethystEmergency.Kick(ban: true);
		}
	}

	private static void DrawGuard(Rect card)
	{
		DrawCard(card, "GuardPlus 检测");
		float x = card.x + 14f;
		float w = (card.width - 42f) * 0.5f;
		float y = card.y + 40f;
		float step = 30f;
		ToggleRow(new Rect(x, y, w, 28f), "总开关", AmethystConfig.GPEnabled);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "多破坏 / 同时破坏", AmethystConfig.GPCheckMultiSab);
		y += step;
		ToggleRow(new Rect(x, y, w, 28f), "超远击杀", AmethystConfig.GPCheckLongKill);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "严格关门规则（按地图）", AmethystConfig.GPCheckDoors);
		y += step;
		ToggleRow(new Rect(x, y, w, 28f), "击杀冷却绕过", AmethystConfig.GPCheckKillCd);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "远程修复", AmethystConfig.GPCheckRemoteRepair);
		y += step;
		ToggleRow(new Rect(x, y, w, 28f), "狼刀无效 / 目标存活", AmethystConfig.GPCheckUnkillable);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "反复假修复", AmethystConfig.GPCheckRepairStuck);
		y += step;
		ToggleRow(new Rect(x, y, w, 28f), "非内鬼击杀", AmethystConfig.GPCheckKillCrew);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "开局保护期破坏", AmethystConfig.GPCheckSabGrace);
		y += step;
		ToggleRow(new Rect(x, y, w, 28f), "非内鬼破坏", AmethystConfig.GPCheckSabCrew);
		ToggleRow(new Rect(x + w + 14f, y, w, 28f), "好友码异常", AmethystConfig.GPCheckFriend);
	}
	private static void DrawIdentity(Rect card)
	{
		DrawCard(card, "身份标识修改");
		AmethystPalette p = AmethystStyle.Current;
		if (!_identityFocus)
		{
			_identityText = ExtrasClientVersion.DisplayText;
			SetIme(false);
		}
		float rowY = card.y + 40f;
		AmethystStyle.StrokeRounded(new Rect(card.x, card.y, card.width, card.height), A(Color.white, 0.06f), 10, 1);
		_row.normal.textColor = p.Text;
		GUI.Label(new Rect(card.x + 14f, rowY, 42f, 28f), "Ame", _row);
		Rect field = new Rect(card.x + 58f, rowY, card.width - 58f - 70f - 56f, 28f);
		bool focusedNow = _identityFocus;
		AmethystStyle.FillRounded(field, focusedNow ? A(p.Window, 0.95f) : A(p.Button, 0.7f), 6);
		AmethystStyle.StrokeRounded(field, focusedNow ? A(p.Accent, 0.8f) : A(Color.white, 0.12f), 6, 1);
		string composition = _identityFocus ? (Input.compositionString ?? string.Empty) : string.Empty;
		string shown = _identityText + composition;
		if (_identityFocus && Time.unscaledTime % 1f < 0.5f)
		{
			shown += "|";
		}
		_row.normal.textColor = Color.white;
		if (!string.IsNullOrEmpty(shown))
		{
			GUI.Label(new Rect(field.x + 8f, field.y, field.width - 16f, field.height), shown, _row);
		}
		else if (!_identityFocus)
		{
			_row.normal.textColor = A(p.Text, 0.45f);
			GUI.Label(new Rect(field.x + 8f, field.y, field.width - 16f, field.height), "输入任意文本", _row);
			_row.normal.textColor = p.Text;
		}
		if (SmallButton(new Rect(field.xMax + 6f, rowY, 46f, 28f), "粘贴", p.Accent))
		{
			PasteIdentity();
		}
		GUI.Label(new Rect(field.xMax + 58f, rowY, 46f, 28f), "用户", _row);
		if (Event.current != null)
		{
			if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
			{
				if (field.Contains(Event.current.mousePosition))
				{
					_identityFocus = true;
					SetIme(true);
					Event.current.Use();
				}
				else if (_identityFocus)
				{
					_identityFocus = false;
					SetIme(false);
				}
			}
			if (_identityFocus && Event.current.type == EventType.KeyDown)
			{
				KeyCode key = Event.current.keyCode;
				if (Event.current.control && key == KeyCode.V)
				{
					PasteIdentity();
					Event.current.Use();
				}
				else if (key == KeyCode.Backspace || key == KeyCode.Delete)
				{
					if (_identityText.Length > 0)
					{
						_identityText = _identityText.Substring(0, _identityText.Length - 1);
						ExtrasClientVersion.SetCustom(_identityText);
					}
					Event.current.Use();
				}
				else if (key == KeyCode.Return || key == KeyCode.Escape)
				{
					_identityFocus = false;
					SetIme(false);
					Event.current.Use();
				}
			}
		}
		if (_identityFocus && string.IsNullOrEmpty(composition) && Time.frameCount != _lastInputFrame)
		{
			_lastInputFrame = Time.frameCount;
			string typed = Input.inputString ?? string.Empty;
			bool changed = false;
			for (int i = 0; i < typed.Length; i++)
			{
				char c = typed[i];
				if (c == '\b' || c == '\u007f' || char.IsControl(c))
				{
					continue;
				}
				if (_identityText.Length < 24)
				{
					_identityText += c;
					changed = true;
				}
			}
			if (changed)
			{
				ExtrasClientVersion.SetCustom(_identityText);
			}
		}
	}

	private static void SetIme(bool on)
	{
		try
		{
			Input.imeCompositionMode = on ? IMECompositionMode.On : IMECompositionMode.Auto;
		}
		catch
		{
		}
	}

	private static void PasteIdentity()
	{
		try
		{
			string text = GUIUtility.systemCopyBuffer ?? string.Empty;
			text = text.Replace("\r", string.Empty).Replace("\n", string.Empty).Replace("<", string.Empty).Replace(">", string.Empty);
			if (text.Length > 24)
			{
				text = text.Substring(0, 24);
			}
			_identityText = text;
			ExtrasClientVersion.SetCustom(_identityText);
		}
		catch
		{
		}
	}
	private static void DrawCard(Rect card, string title)
	{
		AmethystPalette p = AmethystStyle.Current;
		AmethystStyle.FillRounded(card, A(p.Panel, 0.55f), 10);
		AmethystStyle.StrokeRounded(card, A(Color.white, 0.06f), 10, 1);
		_section.normal.textColor = p.Text;
		GUI.Label(new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 26f), title, _section);
	}

	private static bool Clicked(Rect r)
	{
		Event e = Event.current;
		if (e == null || !r.Contains(e.mousePosition))
		{
			return false;
		}
		if (e.type == EventType.MouseDown && e.button == 0)
		{
			e.Use();
			return false;
		}
		if (e.type == EventType.MouseUp && e.button == 0)
		{
			e.Use();
			return true;
		}
		return false;
	}

	private static bool SmallButton(Rect r, string label, Color col)
	{
		AmethystPalette p = AmethystStyle.Current;
		bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
		if (Event.current != null && Event.current.type == EventType.Repaint)
		{
			AmethystStyle.FillRounded(r, hover ? A(col, 0.4f) : A(col, 0.2f), 7);
			AmethystStyle.Fill(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 1f), A(Color.white, 0.14f));
			_small.normal.textColor = Color.Lerp(col, Color.white, 0.55f);
			GUI.Label(r, label, _small);
		}
		return Clicked(r);
	}

	private static void ToggleRow(Rect r, string label, Cfg<bool> entry)
	{
		AmethystPalette p = AmethystStyle.Current;
		if (Event.current != null && Event.current.type == EventType.Repaint)
		{
			_row.normal.textColor = p.Text;
			GUI.Label(new Rect(r.x + 2f, r.y, r.width - 58f, r.height), label, _row);
			Rect track = new Rect(r.xMax - 48f, r.y + 3f, 46f, 22f);
			bool on = entry.Value;
			AmethystStyle.FillRounded(track, on ? A(p.Accent, 0.8f) : A(p.Button, 0.9f), 11);
			float knobX = on ? (track.xMax - 22f) : (track.x + 2f);
			AmethystStyle.FillRounded(new Rect(knobX, track.y + 2f, 18f, 18f), Color.white, 9);
		}
		if (Clicked(r))
		{
			entry.Value = !entry.Value;
		}
	}
}
