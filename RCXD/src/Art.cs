using UnityEngine;

namespace Rcxd
{
	/// <summary>
	/// Every picture the mod uses, drawn pixel by pixel here so the mod ships no image files. Point filtered, like the game's own art.
	/// </summary>
	internal static class Art
	{
		// Palette: a possessed toy. Blood red body, black trim, glowing eyes.
		public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
		public static readonly Color32 Black = new Color32(18, 14, 16, 255);
		public static readonly Color32 Dark = new Color32(46, 38, 42, 255);
		public static readonly Color32 Grey = new Color32(96, 92, 96, 255);
		public static readonly Color32 Light = new Color32(170, 166, 170, 255);
		public static readonly Color32 Red = new Color32(150, 18, 24, 255);
		public static readonly Color32 RedDark = new Color32(92, 8, 14, 255);
		public static readonly Color32 RedLight = new Color32(212, 52, 44, 255);
		public static readonly Color32 Eye = new Color32(255, 214, 64, 255);
		public static readonly Color32 Wood = new Color32(70, 42, 30, 255);
		public static readonly Color32 WoodDark = new Color32(44, 26, 20, 255);
		public static readonly Color32 Glass = new Color32(170, 210, 230, 70);
		public static readonly Color32 GlassShine = new Color32(235, 248, 255, 130);
		public static readonly Color32 Frame = new Color32(30, 28, 30, 255);

		private sealed class Canvas
		{
			public readonly int W, H;
			private readonly Color32[] px;

			public Canvas(int w, int h)
			{
				W = w;
				H = h;
				px = new Color32[w * h];
			}

			public void Set(int x, int y, Color32 c)
			{
				if (x >= 0 && y >= 0 && x < W && y < H)
				{
					px[y * W + x] = c;
				}
			}

			public void Rect(int x0, int y0, int x1, int y1, Color32 c)
			{
				for (int y = y0; y <= y1; y++)
				{
					for (int x = x0; x <= x1; x++)
					{
						Set(x, y, c);
					}
				}
			}

			public void Disc(float cx, float cy, float r, Color32 c)
			{
				for (int y = 0; y < H; y++)
				{
					for (int x = 0; x < W; x++)
					{
						float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
						if (dx * dx + dy * dy <= r * r)
						{
							Set(x, y, c);
						}
					}
				}
			}

			public void Line(float x0, float y0, float x1, float y1, float width, Color32 c)
			{
				Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1);
				for (int y = 0; y < H; y++)
				{
					for (int x = 0; x < W; x++)
					{
						Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
						Vector2 ab = b - a;
						float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
						if ((a + ab * t - p).magnitude <= width * 0.5f)
						{
							Set(x, y, c);
						}
					}
				}
			}

			public Texture2D Texture(string name)
			{
				var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
				{
					name = name,
					filterMode = FilterMode.Point,
					wrapMode = TextureWrapMode.Clamp,
					hideFlags = HideFlags.HideAndDontSave
				};
				tex.SetPixels32(px);
				tex.Apply(false, false);
				return tex;
			}
		}

		/// <summary>A sprite of the canvas, <paramref name="widthUnits"/> wide in its parent's units, with the pivot where given (0..1).</summary>
		private static Sprite Make(Canvas c, string name, float widthUnits, Vector2 pivot)
		{
			Texture2D tex = c.Texture(name);
			Sprite sprite = Sprite.Create(tex, new Rect(0, 0, c.W, c.H), pivot, c.W / Mathf.Max(0.01f, widthUnits), 0, SpriteMeshType.FullRect);
			sprite.name = name;
			sprite.hideFlags = HideFlags.HideAndDontSave;
			return sprite;
		}

		// The RC car seen side on: the shape on the card, in the box and in your hand.
		private static void DrawCar(Canvas c, int ox, int oy, int s)
		{
			// s = pixel scale. The car is 24 x 13 at s = 1.
			void R(int x0, int y0, int x1, int y1, Color32 col) => c.Rect(ox + x0 * s, oy + y0 * s, ox + (x1 + 1) * s - 1, oy + (y1 + 1) * s - 1, col);
			// Body
			R(1, 4, 22, 7, Red);
			R(1, 7, 22, 7, RedLight);
			R(1, 4, 22, 4, RedDark);
			R(0, 5, 0, 6, RedDark);
			R(23, 5, 23, 6, RedDark);
			// Cabin
			R(6, 8, 15, 10, Red);
			R(7, 9, 9, 10, Dark);
			R(11, 9, 14, 10, Dark);
			R(6, 10, 15, 10, RedLight);
			// Horns on the roof
			R(7, 11, 7, 12, Light);
			R(14, 11, 14, 12, Light);
			R(6, 12, 6, 12, Light);
			R(15, 12, 15, 12, Light);
			// Antenna
			R(3, 8, 3, 12, Grey);
			R(3, 12, 3, 12, RedLight);
			// Glowing eye at the front
			R(21, 5, 22, 6, Eye);
			// Wheels
			c.Disc(ox + 5.5f * s, oy + 3f * s, 2.6f * s, Black);
			c.Disc(ox + 18.5f * s, oy + 3f * s, 2.6f * s, Black);
			c.Disc(ox + 5.5f * s, oy + 3f * s, 1f * s, Grey);
			c.Disc(ox + 18.5f * s, oy + 3f * s, 1f * s, Grey);
		}

		/// <summary>The shop card picture: the size, density and pivot of the Magnet's, so the card lays out the same.</summary>
		public static Sprite CardIcon(Sprite like)
		{
			int w = like != null ? Mathf.RoundToInt(like.rect.width) : 48;
			int h = like != null ? Mathf.RoundToInt(like.rect.height) : 32;
			var c = new Canvas(w, h);
			int s = Mathf.Max(1, Mathf.Min((w - 2) / 24, (h - 2) / 13));
			DrawCar(c, (w - 24 * s) / 2, (h - 13 * s) / 2, s);
			Texture2D tex = c.Texture("rcxd_icon");
			float ppu = like != null ? like.pixelsPerUnit : 100f;
			Vector2 pivot = like != null ? new Vector2(like.pivot.x / like.rect.width, like.pivot.y / like.rect.height) : new Vector2(0.5f, 0.5f);
			Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect);
			sprite.name = "rcxd_icon";
			sprite.hideFlags = HideFlags.HideAndDontSave;
			return sprite;
		}

		/// <summary>The toy in the cockpit, <paramref name="width"/> units long, pivot at its centre.</summary>
		public static Sprite Toy(float width)
		{
			var c = new Canvas(24, 13);
			DrawCar(c, 0, 0, 1);
			return Make(c, "rcxd_toy", width, new Vector2(0.5f, 0.5f));
		}

		/// <summary>The crate the toy rides in: dark wood, red warning marks. Pivot at the bottom middle.</summary>
		public static Sprite Box(float width)
		{
			var c = new Canvas(32, 20);
			c.Rect(0, 0, 31, 13, WoodDark);
			c.Rect(1, 1, 30, 12, Wood);
			for (int x = 4; x < 31; x += 9)
			{
				c.Rect(x, 1, x, 12, WoodDark);
			}
			// Lid flaps folded open behind
			c.Rect(0, 14, 3, 19, WoodDark);
			c.Rect(28, 14, 31, 19, WoodDark);
			// A red seal in the middle of the front: a circle with a cross through it
			c.Disc(16, 6.5f, 4.5f, RedDark);
			c.Disc(16, 6.5f, 3.3f, Wood);
			c.Line(12.5f, 3f, 19.5f, 10f, 1.2f, RedDark);
			c.Line(12.5f, 10f, 19.5f, 3f, 1.2f, RedDark);
			return Make(c, "rcxd_box", width, new Vector2(0.5f, 0f));
		}

		/// <summary>A window crank seen face on: a round boss, an arm and a knob. Pivot at the boss, so it turns about it.</summary>
		public static Sprite Crank(float diameter)
		{
			var c = new Canvas(32, 32);
			c.Line(16, 16, 27, 25, 4f, Grey);
			c.Line(16, 16, 27, 25, 2f, Light);
			c.Disc(16, 16, 6f, Frame);
			c.Disc(16, 16, 4.5f, Grey);
			c.Disc(16, 16, 1.5f, Frame);
			c.Disc(27, 25, 4f, Black);
			c.Disc(26.4f, 25.6f, 2f, RedDark);
			return Make(c, "rcxd_crank", diameter, new Vector2(0.5f, 0.5f));
		}

		/// <summary>The glass of a side window, stretched to fit. Pivot at the bottom, so it shrinks downwards as it winds down.</summary>
		public static Sprite GlassPane()
		{
			var c = new Canvas(8, 32);
			c.Rect(0, 0, 7, 31, Glass);
			// Two diagonal glints
			for (int y = 0; y < 32; y++)
			{
				c.Set((y / 4) % 8, y, GlassShine);
				c.Set((y / 4 + 3) % 8, y, (y % 3 == 0) ? GlassShine : Glass);
			}
			return Make(c, "rcxd_glass", 1f, new Vector2(0.5f, 0f));
		}

		/// <summary>The jagged teeth of glass left in the frame after it is shot out. Pivot at the bottom.</summary>
		public static Sprite Shards()
		{
			var c = new Canvas(8, 32);
			int[] teeth = { 6, 3, 9, 4, 11, 2, 7, 5 };
			for (int x = 0; x < 8; x++)
			{
				c.Rect(x, 0, x, teeth[x], Glass);
				c.Set(x, teeth[x], GlassShine);
			}
			// A few cracks in what's left
			c.Set(2, 2, GlassShine);
			c.Set(5, 1, GlassShine);
			return Make(c, "rcxd_shards", 1f, new Vector2(0.5f, 0f));
		}

		private static Sprite white;

		/// <summary>A 1x1 white sprite, one unit across, centred: stretched and tinted for window frames.</summary>
		public static Sprite White()
		{
			if (white == null)
			{
				var c = new Canvas(4, 4);
				c.Rect(0, 0, 3, 3, new Color32(255, 255, 255, 255));
				white = Make(c, "rcxd_white", 1f, new Vector2(0.5f, 0.5f));
			}
			return white;
		}

		private static Texture2D softDisc;

		/// <summary>A soft round blob for explosion and smoke particles.</summary>
		public static Texture2D SoftDisc()
		{
			if (softDisc == null)
			{
				const int n = 32;
				var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "rcxd_puff", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
				var px = new Color32[n * n];
				for (int y = 0; y < n; y++)
				{
					for (int x = 0; x < n; x++)
					{
						float r = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
						byte a = (byte)(255 * Mathf.Clamp01(Mathf.Pow(1f - r, 1.5f) * 1.3f));
						px[y * n + x] = new Color32(255, 255, 255, a);
					}
				}
				tex.SetPixels32(px);
				tex.Apply(false, false);
				softDisc = tex;
			}
			return softDisc;
		}
	}
}
