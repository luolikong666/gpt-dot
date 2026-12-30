using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

internal sealed partial class Scene
{
	// Effects follow the rendered finger contacts, with or without a visible character.
	// For rhythm-only taps the position is the hand's simulated target.
	private struct Contact
	{
		internal Point Center;
		internal double At;
		internal int Order;
	}

	private readonly List<Contact> contacts = new List<Contact>(8);

	private void RememberContact(int target, double at)
	{
		if (contacts.Count == 8) contacts.RemoveAt(0);
		contacts.Add(new Contact { Center = KeyCenter(target), At = at, Order = showKeys ? colorIndex : arcadePace.Combo % 6 });
	}

	// A single colour cycle drives the lenses, key lighting and popups. The finite
	// palette also keeps the brush and pen caches bounded during long sessions.
	private double ArcadePhase => (Time - arcadePace.Start) * (lowMotion ? 0.095 : 0.34);

	private double ArcadeMix => ArcadeActive ? Ramp(Time - arcadePace.Start, 0, 0.13) * Ramp(arcadePace.Until - Time, 0, ExitFade) : 0;

	private bool GoldColours => GoldMix >= 0.5;

	private static class Arcade
	{
		private const int Steps = 96;
		private static readonly string[] Palette = new string[Steps];
		private static readonly Brush[] Bands = new Brush[Steps];
		private static readonly string[] GoldPalette = new string[Steps];
		private static readonly Brush[] GoldBands = new Brush[Steps];

		static Arcade()
		{
			MakePalette(Palette, Bands, "52BCFF", "526FFF", "A287FF", "FF8CE4", "FF4FA2", "FF3B68", "FF8FC2", "AD9EFF");
			MakePalette(GoldPalette, GoldBands, "FFB733", "FFDD61", "FFFFDC", "FFEB8E", "FFCA47", "FF9F19", "FFCC52", "FFF4AC");
		}

		private static void MakePalette(string[] palette, Brush[] bands, params string[] stops)
		{
			Color[] hues = Array.ConvertAll(stops, ColorOf);
			for (int i = 0; i < Steps; i++)
			{
				double p = (double)i * hues.Length / Steps;
				int n = (int)p;
				Color a = hues[n], b = hues[(n + 1) % hues.Length];
				double f = p - n;
				byte Mix(byte u, byte v) => (byte)Math.Round(u + (v - u) * f);
				palette[i] = string.Format("{0:X2}{1:X2}{2:X2}", Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
				double x = i / (double)Steps;
				var band = new LinearGradientBrush
				{
					StartPoint = new Point(x, 0), EndPoint = new Point(x + 1, 0.22),
					SpreadMethod = GradientSpreadMethod.Repeat
				};
				for (int j = 0; j <= hues.Length; j++)
					band.GradientStops.Add(new GradientStop(hues[j % hues.Length], j / (double)hues.Length));
				band.Freeze();
				bands[i] = band;
			}
		}

		private static int Index(double phase) => (int)((phase - Math.Floor(phase)) * Steps) % Steps;
		internal static string Tint(double phase, bool golden = false) => (golden ? GoldPalette : Palette)[Index(phase)];
		internal static Brush Band(double phase, bool golden = false) => (golden ? GoldBands : Bands)[Index(phase)];

		internal static Brush Mask(DrawingGroup art, Rect bounds)
		{
			var mask = new DrawingBrush(art)
			{
				ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds, Stretch = System.Windows.Media.Stretch.Fill
			};
			mask.Freeze();
			return mask;
		}
	}

	// The powered keyboard shares the active typing session. It has no separate input or timer.
	private static class ChargedKeys
	{
		internal static readonly DrawingGroup Board = Art(d => PaintBoard(d, false));
		internal static readonly DrawingGroup GoldBoard = Art(d => PaintBoard(d, true));
		internal static readonly Geometry Border = Path("M -18,-28 H 18 V -23 H 24 V -17 H 28 V 15 H 24 V 21 H 18 V 26 H -18 V 21 H -24 V 15 H -28 V -17 H -24 V -23 H -18 Z");
		internal static readonly Geometry Heart = BuildPixels("011011011111111111111011111000111000001000", 7, 1, 1);
		internal static readonly DrawingGroup[] Ripples = MakeRipples(false);
		internal static readonly DrawingGroup[] GoldRipples = MakeRipples(true);
		internal static readonly Brush PinkGlow = Glow("F9FF50B6", "00FE43CD");
		internal static readonly Brush BlueGlow = Glow("DD477CFF", "005360FF");
		internal static readonly Brush Core = Glow("FCFFE2FE", "00FF8FD3");
		internal static readonly Geometry Clip = new RectangleGeometry(deck, 11, 11);
		internal static readonly Rect Bounds = new Rect(-16, -18, 312, 184);
		internal static readonly Brush LightMask = Arcade.Mask(Art(PaintLights), Bounds);
		internal static readonly Geometry PixelStar = Path("M -1,-5 H 1 V -2 H 2 V -1 H 5 V 1 H 2 V 2 H 1 V 5 H -1 V 2 H -2 V 1 H -5 V -1 H -2 V -2 H -1 Z");

		static ChargedKeys()
		{
			Clip.Freeze();
		}

		private static Brush Glow(string center, string outside)
		{
			var brush = new RadialGradientBrush(ColorOf(center), ColorOf(outside));
			brush.Freeze();
			return brush;
		}

		private static DrawingGroup[] MakeRipples(bool golden)
		{
			var result = new DrawingGroup[4];
			for (int ring = 0; ring < result.Length; ring++)
			{
				result[ring] = Art(d =>
				{
					for (int x = -ring; x <= ring; x++)
					for (int y = -ring; y <= ring; y++)
					{
						if (Math.Max(Math.Abs(x), Math.Abs(y)) != ring) continue;
						string fill = golden ? "E8FFB817" : x < 0 ? "BAFF4C90" : (x > 0 ? "BD6898FF" : "E7FF99EF");
						string edge = golden ? "FFFCC3" : x < 0 ? "FFDEFA" : "D2F0FF";
						Box(d, x * 19 - 8, y * 19 - 8, 16, 16, 0, fill, edge, 2.4);
						if ((x + y) % 2 == 0)
							Box(d, x * 19 - 6, y * 19 - 6, 12, 5, 0, golden ? "DFFFFADB" : "8BFFF4FF");
					}
				});
			}
			return result;
		}

		private static void PaintBoard(DrawingContext d, bool golden)
		{
			Box(d, -7, 1, 292, 153, 15, golden ? "FFF493/DB911D/9C5325" : "985DB0/564479/39294E", golden ? "733D20" : "171329", 3.5);
			Box(d, -8, -9, 292, 147, 14, golden ? "FFCC4E/B96013" : "6A548C/432C68", golden ? "DB9237" : "483653", 3.2);
			Box(d, -4, -5, 284, 138, 11, golden ? "603519" : "261C48", golden ? "975320" : "36254B", 2);
			Shape(d, "M 14,145 H 259", null, golden ? "78401C" : "351D57", 6);
		}

		// Use the existing key positions as a mask. One moving gradient can then
		// light the whole keyboard without rebuilding the key outlines every frame.
		private static void PaintLights(DrawingContext d)
		{
			Box(d, -11, -9, 300, 167, 18, null, "58FFFFFF", 8);
			Box(d, -8, -9, 292, 147, 14, null, "FFFFFF", 4.2);
			foreach (KeyCap cap in keyboard.Values)
			{
				double w = cap.Width - 1.85, h = cap.Height - 3.6;
				At(d, cap.Center.X, cap.Center.Y);
				bool special = cap.Code == 32 || cap.Code == 13 || cap.Code == 27 || cap.Code == 8;
				Box(d, -w * 0.5, -h * 0.5, w, h, 1, special ? "99FFFFFF" : "52FFFFFF", "EEFFFFFF", 1.45);
				At(d, 0, -0.9, 180);
				if (cap.Code == 32)
					Box(d, -20, -1.4, 40, 2.8, 1.4, "FFFFFF");
				else
					d.DrawGeometry(Brushes.White, null, cap.Mark);
				d.Pop();
				d.Pop();
			}
			Shape(d, "M 15,145 H 86 M 97,145 H 179 M 190,145 H 258", null, "FFFFFF", 4.5);
		}
	}

	private void DrawChargedBoard(DrawingContext d)
	{
		double age = Time - arcadePace.Start;
		double opacity = ArcadeMix;
		if (opacity < 1) d.PushOpacity(opacity);
		d.PushTransform(new MatrixTransform(keyboardMatrix));
		double mix = GoldMix;
		bool golden = GoldColours;
		if (mix < 1) DrawBoardLayer(d, false);
		if (mix > 0)
		{
			d.PushOpacity(mix);
			DrawBoardLayer(d, true);
			d.Pop();
		}
		if (!lowMotion)
		{
			// A thin wave runs across the key faces and the matching front light strip.
			double x = (age * 345) % 400 - 56;
			d.PushClip(ChargedKeys.Clip);
			At(d, x, 0);
			for (int row = 0; row < 6; row++)
			{
				Box(d, row * 9 - 42, row * 24 - 6, 42, 24, 0, golden ? "4DFEB720" : "30FF80E4");
				Box(d, row * 9, row * 24 - 6, 12, 24, 0, golden ? "96FFFBC7" : "55F9DBFF");
			}
			d.Pop();
			DrawGridWaves(d);
			d.Pop();
			double pos = 14 + Clamp((x + 10) / 317) * 212;
			Box(d, pos, 141.5, 33, 7, 3, golden ? "FFDD51" : "FFB0E9");
			Box(d, pos + 12, 143.5, 20, 3, 1.5, golden ? "FFFFDB" : "F9F7FF");
		}
		d.Pop();
		if (opacity < 1) d.Pop();
	}

	private void DrawBoardLayer(DrawingContext d, bool golden)
	{
		if (golden)
			d.DrawEllipse(GoldenLight.Amber, null, new Point(138, 76), 204, 123);
		d.DrawDrawing(golden ? ChargedKeys.GoldBoard : ChargedKeys.Board);
		d.PushOpacityMask(ChargedKeys.LightMask);
		d.DrawRectangle(Arcade.Band(ArcadePhase, golden), null, ChargedKeys.Bounds);
		d.Pop();
	}

	private void DrawGridWaves(DrawingContext d)
	{
		// The squares lie in the keyboard plane. Each outer ring lights up one beat later.
		int shown = 0;
		for (int i = contacts.Count - 1; i >= 0 && shown < 3; i--)
		{
			Contact contact = contacts[i];
			double age = Time - contact.At;
			if (contact.At < arcadePace.Start || age < 0 || age >= 0.38) continue;
			Point hit = contact.Center;
			At(d, hit.X, hit.Y);
			for (int ring = 0; ring < ChargedKeys.Ripples.Length; ring++)
			{
				double t = age - ring * 0.041;
				if (t < 0 || t >= 0.255) continue;
				d.PushOpacity((1 - Ramp(t, 0.048, 0.255)) * (1 - ring * 0.06) / (shown * 0.55 + 1));
				d.DrawDrawing(GoldColours ? ChargedKeys.GoldRipples[ring] : ChargedKeys.Ripples[ring]);
				d.Pop();
			}
			d.Pop();
			shown++;
		}
	}

	private void DrawImpacts(DrawingContext d)
	{
		// Only the short vertical burst crosses the fingers. Each fragment follows
		// its own arc, with a fixed pattern per landing so it never flickers.
		bool golden = GoldColours;
		int shown = 0;
		for (int i = contacts.Count - 1; i >= 0 && shown < 3; i--)
		{
			Contact contact = contacts[i];
			double age = Time - contact.At;
			if (contact.At < arcadePace.Start || age < 0 || age >= 0.34) continue;
			double t = age / 0.34;
			Point hit = keyboardMatrix.Transform(contact.Center);
			At(d, hit.X, hit.Y);
			d.PushOpacity((1 - Ramp(t, 0.3, 1)) / (1 + shown * 0.45));
			shown++;
			double force = 1 - Ramp(t, 0.1, 0.72);
			if (force > 0)
			{
				d.PushOpacity(force);
				d.DrawEllipse(golden ? GoldenLight.Amber : ChargedKeys.PinkGlow, null, new Point(-15, -3), 65, 30);
				d.DrawEllipse(golden ? GoldenLight.Amber : ChargedKeys.BlueGlow, null, new Point(18, 1), 61, 27);
				d.DrawEllipse(golden ? GoldenLight.Flash : ChargedKeys.Core, null, new Point(0, -6), 34, 40);
				// Short stair-step rays break apart from the white core.
				double size = 0.7 + 0.5 * Wave(t, 0.72);
				d.PushTransform(new ScaleTransform(size, size));
				Shape(d, "M -8,-4 H -21 V -10 H -27 V -16 H -34 V -24 H -26 V -18 H -18 V -12 H -8 Z",
					golden ? "FFB323/FFF9BF" : "FF459C/FFE3FA");
				Shape(d, "M 6,-1 H 19 V -5 H 27 V -11 H 37 V -17 H 45 V -10 H 36 V -4 H 27 V 2 H 6 Z",
					golden ? "FFCE40/FFFFE5" : "5996FF/FFEDFF");
				Shape(d, "M -6,-5 V -19 H -2 V -31 H 5 V -20 H 10 V -5 Z", golden ? "FFD655/FFFDDA" : "FF84EC/FFEEFF");
				Stamp(d, ChargedKeys.PixelStar, B(golden ? "FFFBBA" : "FFE5FF"), 0, -4, 3.5);
				Box(d, -10, -11, 20, 14, 0, golden ? "FFFFF5" : "FFF9FF");
				Box(d, -5, 3, 10, 4, 0, golden ? "FFF0A0" : "FFD6F6");
				d.Pop();
				d.Pop();
			}
			for (int j = 0; j < 7; j++)
			{
				double side = j % 2 == 0 ? -1 : 1;
				int lane = (j * 5 + contact.Order) % 7;
				double x = side * (9 + (35 + 6 * lane) * t);
				double y = -3 - (79 + 19 * ((j + contact.Order % 3) % 4)) * t + 86 * t * t;
				string tint = golden ? (side < 0 ? "FFB319" : "FFE980") : (side < 0 ? "FF437F" : "4A92FF");
				if (j == 5 && contact.Order % 2 == 0)
				{
					Stamp(d, ChargedKeys.Heart, B(golden ? "B75A05" : "63316D"), x, y, 2.7);
					Stamp(d, ChargedKeys.Heart, B(golden ? "FFFFA9/FFAA08" : "FF7FCD/FB315D"), x, y, 2.1);
				}
				else if (j == 0 || j == 3)
				{
					double scale = 1.6 - 0.75 * t;
					Stamp(d, ChargedKeys.PixelStar, B(tint), x, y, scale * 1.4);
					Stamp(d, ChargedKeys.PixelStar, B(golden ? "FFFEED" : "FFF6FF"), x, y, scale * 0.8);
				}
				else
				{
					double size = (j % 3 + 1) * 2.7;
					Box(d, x, y, size, size, 0, tint);
					Box(d, x + 1.7, y - 1.7, size * 0.78, size * 0.78, 0, golden ? "FFF1C0" : (j % 2 == 0 ? "FFADDE" : "C5EBFF"));
				}
			}
			d.Pop();
			d.Pop();
		}
	}

	private void DrawChargedPop(DrawingContext d, Pop pop, double age, bool reduced)
	{
		bool golden = GoldColours;
		string neon = Arcade.Tint(pop.Hue - ArcadePhase, golden);
		double kick = reduced ? 0 : Wave(age, 0.32);
		d.PushTransform(new ScaleTransform(pop.Width / 57, 1));
		Geometry tile = ChargedKeys.Border;
		// Offset blue and red silhouettes form the two-tone stepped rim.
		At(d, 0, 4);
		d.DrawGeometry(B(golden ? "AC5B16" : "4B3568"), Ink(golden ? "61381B" : "462753", 8), tile);
		d.Pop();
		At(d, -3, 0);
		d.DrawGeometry(B(golden ? "FFB514" : "FF426F"), null, tile);
		d.Pop();
		At(d, 3, 0);
		d.DrawGeometry(B(golden ? "FFF5A6" : "477BFF"), null, tile);
		d.Pop();
		At(d, 0, -3);
		d.DrawGeometry(B(neon), null, tile);
		d.PushTransform(new ScaleTransform(0.89, 0.88));
		d.DrawGeometry(B(golden ? "B06111/71360C/492607" : "64448D/382958/27224E"), null, tile);
		d.Pop();
		d.Pop();
		Box(d, -17, -28, 24, 2.7, 0, golden ? "FFFFFFD9" : "FFFFEEFE");
		Box(d, -13, 23, 9, 3, 0, golden ? "FFDA3D" : "FFACD6");
		Box(d, 2, 23, 9, 3, 0, golden ? "FFF5B4" : "AEDCFF");
		d.Pop();

		At(d, -1.7, -2);
		d.DrawGeometry(B(golden ? "FF8F15" : "F64590"), null, pop.ArcadeGlyph);
		d.Pop();
		At(d, 1.8, -3);
		d.DrawGeometry(B(golden ? "FFBF19" : "5689FF"), null, pop.ArcadeGlyph);
		d.Pop();
		At(d, 0, -4.7);
		d.DrawGeometry(B(golden ? "FFFFFA/FFFAC2/FFDF64" : "FFFFFF/FFF7FF/FFCEF5"), null, pop.ArcadeGlyph);
		d.Pop();
		if (kick > 0)
		{
			double x = pop.Width * 0.5 - 1, y = -24 - 8 * kick;
			Stamp(d, ChargedKeys.Heart, B(golden ? "B4610B" : "602972"), x, y, 3.8 * kick);
			Stamp(d, ChargedKeys.Heart, B(golden ? "FFFFBE/FFAE0A" : "FF82C5/FF295D"), x, y, 3 * kick);
			Box(d, x - 6 * kick, y - 4.5 * kick, 4 * kick, 3.4 * kick, 0, "FFF8FC");
		}
	}

	// Five-row pixel letters keep the small counter readable without installing a font.
	private static class ComboArt
	{
		internal static readonly Geometry Label = Pixels("111100100100111", "111101101101111",
			"1000111011101011000110001", "110101110101110", "111101101101111");
		internal static readonly Geometry Cross = Pixels("000101010101000");
		internal static readonly Geometry[] Digits = {
			Pixels("111101101101111"), Pixels("010110010010111"), Pixels("111001111100111"),
			Pixels("111001111001111"), Pixels("101101111001001"), Pixels("111100111001111"),
			Pixels("111100111101111"), Pixels("111001010010010"), Pixels("111101111101111"),
			Pixels("111101111001111")
		};

		private static Geometry Pixels(params string[] letters)
		{
			var group = new GeometryGroup();
			int left = 0;
			foreach (string letter in letters)
			{
				int width = letter.Length / 5;
				for (int i = 0; i < letter.Length; i++)
					if (letter[i] == '1')
						group.Children.Add(new RectangleGeometry(new Rect(left + i % width, i / width, 1, 1)));
				left += width + 1;
			}
			group.Freeze();
			return group;
		}
	}

	private void DrawCombo(DrawingContext d)
	{
		bool golden = GoldColours;
		double pulse = lowMotion ? 0 : Wave(Time - arcadePace.Last, 0.19);
		double fade = ArcadeMix;
		if (fade < 1) d.PushOpacity(fade);
		Box(d, 8, 6, 161, 36, 6, golden ? "814212/502606" : "302053/3B2D63", golden ? "C27518" : "643878", 3.5);
		Box(d, 9, 7, 159, 34, 5, null, Arcade.Tint(-ArcadePhase, golden), 2.2);
		At(d, 16, 13);
		d.PushTransform(new ScaleTransform(arcadePace.Combo < 100 ? 4.1 : 3.8, 4.4));
		d.DrawGeometry(Arcade.Band(ArcadePhase, golden), null, ComboArt.Label);
		At(d, 22.8, 0);
		d.DrawGeometry(B(golden ? "FFFAC4" : "FFBEE5"), null, ComboArt.Cross);
		d.Pop();
		d.Pop();
		d.Pop();
		double pitch = arcadePace.Combo < 100 ? 4.4 : 3.5;
		At(d, 160, 13 - pulse);
		d.PushTransform(new ScaleTransform(pitch, 4.4 + pulse * 0.4));
		int value = arcadePace.Combo;
		for (int i = 0; i < (arcadePace.Combo < 100 ? 2 : 3); i++)
		{
			At(d, -3 - i * 4, 0);
			d.DrawGeometry(Brushes.White, null, ComboArt.Digits[value % 10]);
			d.Pop();
			value /= 10;
		}
		d.Pop();
		d.Pop();
		if (fade < 1) d.Pop();
	}

	// The headphones and the cloud share the sprite's rotation, hover scale and click centre.
	private static class CloudGear
	{
		internal static readonly DrawingGroup Headset = Art(PaintHeadset);
		internal static readonly Brush Silhouette = MakeMask();

		private static Brush MakeMask()
		{
			var mask = new ImageBrush(cloud) { Stretch = System.Windows.Media.Stretch.Fill };
			mask.Freeze();
			return mask;
		}

		private static void PaintHeadset(DrawingContext d)
		{
			// Stepped band, with a red light on the left and a blue light on the right.
			Shape(d, "M -54,0 V -26 H -48 V -37 H -39 V -46 H -30 V -52 H -18 V -58 H 18 V -52 H 30 " +
				"V -46 H 39 V -37 H 48 V -26 H 54 V 0 H 40 V -22 H 34 V -30 H 26 V -37 H 15 V -42 " +
				"H -15 V -37 H -26 V -30 H -34 V -22 H -40 V 0 Z", "382458");
			const string band = "M -50,-6 V -25 H -44 V -35 H -36 V -42 H -27 V -49 H -15 V -54 H 0 V -46 " +
				"H -16 V -41 H -28 V -34 H -37 V -26 H -44 V -6 Z";
			Shape(d, band, "FF7798/EE3266");
			d.PushTransform(new ScaleTransform(-1, 1));
			Shape(d, band, "BC98FF/4689FF");
			d.Pop();
			Box(d, -13, -54, 26, 8, 0, "FF70BC");
			Box(d, -11, -53, 15, 3, 0, "FFF1FB");
			for (int side = -1; side <= 1; side += 2)
			{
				bool left = side < 0;
				d.PushTransform(new ScaleTransform(side, 1));
				Shape(d, "M 36,-18 H 43 V -23 H 56 V -18 H 62 V -11 H 66 V 11 H 61 V 18 H 55 V 22 H 42 " +
					"V 18 H 36 V 13 H 33 V -12 H 36 Z", "352052");
				Box(d, 37, -12, 5, 25, 0, "8972C2/564799");
				Shape(d, "M 42,-15 H 47 V -19 H 53 V -15 H 58 V -9 H 62 V 10 H 57 V 15 H 52 V 18 H 46 V 14 H 42 Z",
					left ? "FFB6C8/FF3667/BE266A" : "B5F6FF/4E8AFF/7735C5");
				Box(d, 47, -13, 8, 4, 0, "FFF0F9");
				Box(d, 47, -4, 12, 11, 0, left ? "AF205F" : "47389A");
				Box(d, 50, -5, 5, 13, 0, "FFFCFF");
				Box(d, 47, -1, 11, 5, 0, "FFFCFF");
				d.Pop();
			}
			Box(d, -29, 8, 10, 4, 0, "B5FF7498");
			Box(d, 20, 8, 10, 4, 0, "B5FF7498");
		}
	}

	// At high typing rates several impulses can overlap. Taking the strongest keeps
	// the motion bounded and avoids restarting a jump on each new stroke.
	private double CloudBeat()
	{
		if (!ArcadeActive || lowMotion) return 0;
		double beat = 0;
		foreach (Contact contact in contacts)
			if (contact.At >= arcadePace.Start)
				beat = Math.Max(beat, Wave(Time - contact.At, 0.235));
		return beat * ArcadeMix;
	}

	private void CloudAura(DrawingContext d, double radius)
	{
		bool golden = GoldColours;
		double beat = CloudBeat();
		d.PushOpacity(ArcadeMix * (0.46 + 0.23 * beat));
		d.DrawEllipse(golden ? GoldenLight.Amber : ChargedKeys.PinkGlow, null, new Point(-19, -1), radius * 1.4, radius * 1.2);
		d.DrawEllipse(golden ? GoldenLight.Amber : ChargedKeys.BlueGlow, null, new Point(21, -4), radius * 1.4, radius * 1.2);
		for (int side = -1; side <= 1; side += 2)
		{
			d.PushOpacityMask(CloudGear.Silhouette);
			d.DrawRectangle(B(golden ? "FFE064" : side < 0 ? "FF3977" : "417EFF"), null,
				new Rect(-radius + side * (4 + 5 * beat), -radius * 0.93 + 2, 2 * radius, 1.86 * radius));
			d.Pop();
		}
		d.Pop();
	}

	private void CloudHeadphones(DrawingContext d, double radius)
	{
		double beat = CloudBeat();
		double fit = radius / 55;
		d.PushOpacity(ArcadeMix);
		At(d, 3, -1 - (lowMotion ? 0 : 13 * (1 - ArcadeMix)), -11);
		d.PushTransform(new ScaleTransform(fit, fit));
		d.DrawDrawing(CloudGear.Headset);
		// Keep the original cloud eyes visible between the ear pads.
		if (Time - bounce >= 1.1)
		{
			Shape(d, "M -6,8 H 6 V 14 H 3 V 17 H -3 V 14 H -6 Z", "543362");
			Box(d, -3, 12, 6, 4, 0, "FFA5CB");
		}
		if (beat > 0.05)
		{
			d.PushOpacity(beat);
			Stamp(d, ChargedKeys.PixelStar, Brushes.White, -56, -11, 1.9);
			Stamp(d, ChargedKeys.PixelStar, Brushes.White, 55, -12, 1.9);
			d.Pop();
		}
		d.Pop();
		d.Pop();
		d.Pop();
	}

	private void CloudPixels(DrawingContext d, Point point)
	{
		bool golden = GoldColours;
		double beat = CloudBeat();
		d.PushOpacity(ArcadeMix);
		At(d, point.X, point.Y);
		if (!lowMotion)
		{
			for (int i = 0; i < 8; i++)
			{
				double t = ((Time - arcadePace.Start) * 1.8 + i / 8.0) % 1;
				double side = i % 2 == 0 ? 1 : -1;
				double x = side * (34 + (i % 3) * 8 + 31 * t);
				double y = 10 + 44 * t + 8 * Math.Sin(t * Math.PI) - 4 * (i % 3);
				double size = (i % 3 == 0 ? 9 : 6) * (1 - 0.55 * t);
				d.PushOpacity(Wave(t, 1));
				Box(d, x, y, size, size, 0, golden ? (side < 0 ? "FFBC1D" : "FFF197") : (side < 0 ? "FF599D" : "628CFF"));
				d.Pop();
			}
		}
		Stamp(d, ChargedKeys.PixelStar, B(golden ? "FFBA25" : "FF5394"), -68, -19, 1.65 + 0.8 * beat);
		Stamp(d, ChargedKeys.PixelStar, B(golden ? "FFE161" : "72BEFF"), 60, -44, 2.0 + beat);
		Stamp(d, ChargedKeys.PixelStar, Brushes.White, 60, -44, 0.9 + 0.5 * beat);
		d.Pop();
		d.Pop();
	}
}
