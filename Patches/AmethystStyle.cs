using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace AmethystExtras.Patches;

internal static class AmethystStyle
{
	private static readonly AmethystPalette Forced = Theme("Amethyst", Rgb(160, 110, byte.MaxValue));

	private static Texture2D _white;

	private static GUIStyle _fill;

	private static GUIStyle _texStyle;

	private static readonly Dictionary<int, Texture2D> RoundedTex = new Dictionary<int, Texture2D>();

	private static readonly Dictionary<int, GUIStyle> RoundedStyles = new Dictionary<int, GUIStyle>();

	private static readonly Dictionary<int, GUIStyle> StrokeStyles = new Dictionary<int, GUIStyle>();

	private static readonly Dictionary<int, GUIStyle> HaloStyles = new Dictionary<int, GUIStyle>();

	[HideFromIl2Cpp]
	internal static AmethystPalette Current => Forced;

	internal static Texture2D White
	{
		get
		{
			if (_white == null)
			{
				_white = Solid(Color.white);
			}
			return _white;
		}
	}

	private static Color Soft(Color a)
	{
		return new Color(a.r * 0.34f, a.g * 0.34f, a.b * 0.34f, 1f);
	}

	private static AmethystPalette Theme(string name, Color accent)
	{
		return new AmethystPalette(name.ToLowerInvariant(), name, Rgb(18, 21, 27), Rgb(26, 30, 38), accent, Soft(accent), Rgb(38, 43, 53), Rgb(52, 58, 71), Rgb(228, 231, 237), Rgb(150, 157, 172));
	}

	internal static Texture2D Solid(Color c)
	{
		Texture2D texture2D = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixel(0, 0, c);
		texture2D.Apply();
		return texture2D;
	}

	internal static void ClampWindow(ref Rect win, float sw, float sh, float minW, float minH)
	{
		win.width = Mathf.Clamp(win.width, minW, sw);
		win.height = Mathf.Clamp(win.height, minH, sh);
		win.x = Mathf.Clamp(win.x, 0f, sw - win.width);
		win.y = Mathf.Clamp(win.y, 0f, sh - win.height);
	}

	internal static void Fill(Rect r, Color c)
	{
		if (_fill == null)
		{
			_fill = new GUIStyle();
			_fill.normal.background = White;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, _fill);
		GUI.color = color;
	}

	internal static void FillRaw(Rect r)
	{
		if (_fill == null)
		{
			_fill = new GUIStyle();
			_fill.normal.background = White;
		}
		GUI.Box(r, GUIContent.none, _fill);
	}

	internal static void FillRounded(Rect r, Color c, int radius)
	{
		GUIStyle style = RoundedStyle(radius);
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, style);
		GUI.color = color;
	}

	internal static GUIStyle RoundedStyle(int radius)
	{
		radius = Mathf.Clamp(radius, 2, 40);
		if (RoundedStyles.TryGetValue(radius, out var value) && value != null)
		{
			return value;
		}
		value = new GUIStyle();
		value.normal.background = RoundedTexture(radius);
		value.border = Offset(radius, radius, radius, radius);
		RoundedStyles[radius] = value;
		return value;
	}

	private static Texture2D RoundedTexture(int radius)
	{
		if (RoundedTex.TryGetValue(radius, out var value) && value != null)
		{
			return value;
		}
		int num = radius * 2 + 2;
		value = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num2 = (float)j + 0.5f;
				float num3 = (float)i + 0.5f;
				float num4 = ((num2 < (float)radius) ? ((float)radius - num2) : ((num2 > (float)(num - radius)) ? (num2 - (float)(num - radius)) : 0f));
				float num5 = ((num3 < (float)radius) ? ((float)radius - num3) : ((num3 > (float)(num - radius)) ? (num3 - (float)(num - radius)) : 0f));
				float num6 = Mathf.Sqrt(num4 * num4 + num5 * num5);
				float num7 = Mathf.Clamp01((float)radius - num6 + 0.5f);
				array[i * num + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num7 * 255f));
			}
		}
		value.SetPixels32(array);
		value.Apply();
		RoundedTex[radius] = value;
		return value;
	}

	internal static void StrokeRounded(Rect r, Color c, int radius, int thickness)
	{
		radius = Mathf.Clamp(radius, 3, 40);
		thickness = Mathf.Clamp(thickness, 1, 6);
		int key = radius * 16 + thickness;
		if (!StrokeStyles.TryGetValue(key, out var value) || value == null)
		{
			value = new GUIStyle();
			value.normal.background = BuildStroke(radius, thickness);
			value.border = Offset(radius, radius, radius, radius);
			StrokeStyles[key] = value;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, value);
		GUI.color = color;
	}

	private static Texture2D BuildStroke(int radius, int thickness)
	{
		int num = radius * 2 + 2;
		Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		float num2 = (float)num / 2f;
		float num3 = (float)num / 2f - (float)radius;
		float num4 = (float)thickness * 0.5f;
		Color32[] array = new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float a = Mathf.Abs((float)j + 0.5f - num2) - num3;
				float num5 = Mathf.Abs((float)i + 0.5f - num2) - num3;
				float num6 = Mathf.Sqrt(Mathf.Max(a, 0f) * Mathf.Max(a, 0f) + Mathf.Max(num5, 0f) * Mathf.Max(num5, 0f));
				float num7 = Mathf.Min(Mathf.Max(a, num5), 0f);
				float f = num6 + num7 - (float)radius;
				float a2 = Mathf.Clamp01(num4 - Mathf.Abs(f) + 0.5f);
				array[i * num + j] = new Color(1f, 1f, 1f, a2);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	internal static void Halo(Rect r, Color c, int radius, int reach)
	{
		radius = Mathf.Clamp(radius, 4, 40);
		reach = Mathf.Clamp(reach, 8, 80);
		int key = radius * 128 + reach;
		if (!HaloStyles.TryGetValue(key, out var value) || value == null)
		{
			value = BuildHalo(radius, reach);
			HaloStyles[key] = value;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, value);
		GUI.color = color;
	}

	private static GUIStyle BuildHalo(int radius, int reach)
	{
		int num = (reach + radius) * 2 + 2;
		int num2 = num - reach * 2;
		Color32[] array = new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num3 = RoundRectSd((float)j + 0.5f - (float)reach, (float)i + 0.5f - (float)reach, num2, num2, radius);
				float num4 = Mathf.Clamp01(1f - num3 / (float)reach);
				num4 = num4 * num4 * (3f - 2f * num4);
				float value = num4 * Mathf.Sqrt(num4);
				array[i * num + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f));
			}
		}
		Texture2D texture2D = new Texture2D(num, num, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return new GUIStyle
		{
			normal = 
			{
				background = texture2D
			},
			border = Offset(reach + radius, reach + radius, reach + radius, reach + radius)
		};
	}

	private static float RoundRectSd(float x, float y, float w, float h, float rad)
	{
		float a = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - rad);
		float num = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - rad);
		float num2 = Mathf.Max(a, 0f);
		float num3 = Mathf.Max(num, 0f);
		return Mathf.Sqrt(num2 * num2 + num3 * num3) + Mathf.Min(Mathf.Max(a, num), 0f) - rad;
	}

	internal static void DrawTex(Rect r, Texture2D tex)
	{
		if (!(tex == null))
		{
			if (_texStyle == null)
			{
				_texStyle = new GUIStyle();
			}
			_texStyle.normal.background = tex;
			Color color = GUI.color;
			GUI.color = new Color(1f, 1f, 1f, color.a);
			GUI.Box(r, GUIContent.none, _texStyle);
			GUI.color = color;
		}
	}

	internal static Texture2D BuildGradient(int w, int h, Color top, Color bottom, int radius)
	{
		Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[w * h];
		for (int i = 0; i < h; i++)
		{
			Color color = Color.Lerp(top, bottom, (float)i / (float)Mathf.Max(1, h - 1));
			for (int j = 0; j < w; j++)
			{
				float num = ((j < radius) ? ((float)(radius - j)) : ((j > w - radius) ? ((float)(j - (w - radius))) : 0f));
				float num2 = ((i < radius) ? ((float)(radius - i)) : ((i > h - radius) ? ((float)(i - (h - radius))) : 0f));
				float num3 = Mathf.Sqrt(num * num + num2 * num2);
				float a = Mathf.Clamp01((float)radius - num3 + 0.5f);
				array[i * w + j] = new Color(color.r, color.g, color.b, a);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	internal static Texture2D BuildVFade(int h, Color color, float topAlpha, float bottomAlpha)
	{
		Texture2D texture2D = new Texture2D(1, h, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[h];
		for (int i = 0; i < h; i++)
		{
			float a = Mathf.Lerp(topAlpha, bottomAlpha, (float)i / (float)Mathf.Max(1, h - 1));
			array[i] = new Color(color.r, color.g, color.b, a);
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	internal static Texture2D BuildDisc(int size)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = num - 0.5f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num3 = (float)j - num;
				float num4 = (float)i - num;
				float a = Mathf.Clamp01(num2 - Mathf.Sqrt(num3 * num3 + num4 * num4) + 0.75f);
				array[i * size + j] = new Color(1f, 1f, 1f, a);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	internal static Texture2D BuildGlow(int size)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] array = new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = num;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num3 = (float)j - num;
				float num4 = (float)i - num;
				float num5 = Mathf.Clamp01(1f - Mathf.Sqrt(num3 * num3 + num4 * num4) / num2);
				num5 = num5 * num5 * num5;
				array[i * size + j] = new Color(1f, 1f, 1f, num5);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	internal static void PrewarmTextures()
	{
		try
		{
			int[] array = new int[8] { 2, 7, 8, 11, 12, 14, 16, 22 };
			for (int i = 0; i < array.Length; i++)
			{
				RoundedStyle(array[i]);
			}
			array = new int[4] { 8, 11, 12, 16 };
			foreach (int num in array)
			{
				int key = num * 16 + 1;
				if (!StrokeStyles.TryGetValue(key, out var value) || value == null)
				{
					StrokeStyles[key] = BuildStrokeStyle(num, 1);
				}
			}
			if (!HaloStyles.TryGetValue(2344, out var value2) || value2 == null)
			{
				HaloStyles[2344] = BuildHalo(18, 40);
			}
		}
		catch
		{
		}
	}

	private static GUIStyle BuildStrokeStyle(int radius, int thickness)
	{
		return new GUIStyle
		{
			normal = 
			{
				background = BuildStroke(radius, thickness)
			},
			border = Offset(radius, radius, radius, radius)
		};
	}

	internal static RectOffset Offset(int l, int r, int t, int b)
	{
		return new RectOffset
		{
			left = l,
			right = r,
			top = t,
			bottom = b
		};
	}

	private static Color Rgb(byte r, byte g, byte b)
	{
		return new Color((float)(int)r / 255f, (float)(int)g / 255f, (float)(int)b / 255f, 1f);
	}
}
