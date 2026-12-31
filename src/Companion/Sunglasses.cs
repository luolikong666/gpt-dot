using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

internal sealed partial class Scene
{
	private const int EntryRate = 158;
	private const int SustainRate = 75;
	private const int GoldEntryRate = 360;
	private const int GoldSustainRate = 150;
	private const double ExitFade = 0.18;
	private const double GoldFade = 0.4;
	private static readonly long HalfWindow = 2 * Stopwatch.Frequency;

	private readonly ArcadePace arcadePace = new ArcadePace();
	private readonly GoldPace goldPace = new GoldPace();

	private bool ArcadeActive => Time < arcadePace.Until;
	private bool GoldActive => ArcadeActive && Time < goldPace.Until;
	// Keep the colour mix separate from the final fade. A full stop should
	// fade directly to the original face without briefly revealing the glasses.
	private double GoldMix => GoldActive ? Ramp(Time - goldPace.Start, 0, GoldFade)
		* Ramp(goldPace.Until - Time, 0, GoldFade) : 0;
	private double GoldOpacity => GoldMix * ArcadeMix;

	private static bool CanEnter(Queue<long> samples, long ticks, int rate, int perHalf)
	{
		while (samples.Count > 0 && ticks - samples.Peek() >= 2 * HalfWindow)
			samples.Dequeue();
		int intervals = samples.Count - 1;
		if (intervals < 6 || samples.Count < 2 * perHalf) return false;
		long elapsed = ticks - samples.Peek();
		if (elapsed * rate > intervals * 60L * Stopwatch.Frequency) return false;
		int earlier = 0;
		foreach (long time in samples)
		{
			if (ticks - time < HalfWindow) break;
			earlier++;
		}
		return earlier >= perHalf && samples.Count - earlier >= perHalf;
	}

	private sealed class ArcadePace
	{
		private const int KeepCount = 3;
		private static readonly long KeepTicks = 60L * KeepCount * Stopwatch.Frequency / SustainRate;
		private readonly Queue<long> samples = new Queue<long>(24);
		private long previousTick, keepThrough;

		internal double Start { get; private set; }
		internal double Until { get; private set; }
		internal double Last { get; private set; }
		internal int Combo { get; private set; }

		internal void Clear()
		{
			samples.Clear();
			previousTick = keepThrough = 0;
			Combo = 0;
			Last = Start = Until = 0;
		}

		internal void Advance(double now)
		{
			if (Combo > 0 && now >= Until)
			{
				// Preserve any new sequence begun during the short visual fade.
				if (keepThrough != 0) Clear();
				else Combo = 0;
			}
			if (samples.Count > 0 && now - Last >= 4) Clear();
		}

		// Only strokes that actually count towards the current combo can earn gold.
		internal bool Record(long ticks, double now)
		{
			if (samples.Count > 0 && ticks <= previousTick) return false;
			if (keepThrough != 0 && ticks > keepThrough)
			{
				samples.Clear();
				keepThrough = 0;
			}
			previousTick = ticks;
			Last = now;
			samples.Enqueue(ticks);
			if (keepThrough == 0)
			{
				if (!CanEnter(samples, ticks, EntryRate, 3)) return false;
				Start = now;
				Combo = Math.Min(samples.Count, 999);
			}
			else Combo = Math.Min(Combo + 1, 999);

			while (samples.Count > KeepCount) samples.Dequeue();
			keepThrough = samples.Peek() + KeepTicks;
			Until = now + (keepThrough - ticks) / (double)Stopwatch.Frequency + ExitFade;
			return true;
		}
	}

	private sealed class GoldPace
	{
		private const int EntryPerHalf = GoldEntryRate * 2 / 60;
		private const int SustainIntervals = 5; // two seconds at 150/min
		private const int GraceIntervals = 3;   // one more second, rounded up
		private const int HistorySize = SustainIntervals + GraceIntervals;
		private static readonly long MinGlassesTicks = 3 * Stopwatch.Frequency;
		private static readonly long GraceTicks = Stopwatch.Frequency;
		private readonly Queue<long> samples = new Queue<long>(32);
		private long lastEntryTick, slowSince;

		internal double Start { get; private set; }
		internal double Until { get; private set; }

		internal void Clear()
		{
			samples.Clear();
			Start = Until = 0;
			lastEntryTick = slowSince = 0;
		}

		internal void Record(long ticks, double now)
		{
			if (double.IsPositiveInfinity(Until))
			{
				if (SlowedDown(ticks))
				{
					// Finish the demotion before building a fresh fast sequence.
					Until = now + GoldFade;
					samples.Clear();
					return;
				}
				samples.Dequeue();
				samples.Enqueue(ticks);
				return;
			}
			if (now < Until) return;
			// Two bursts separated by a long pause are not a sustained sprint.
			if (samples.Count > 0 && ticks - lastEntryTick > GraceTicks) samples.Clear();
			lastEntryTick = ticks;
			samples.Enqueue(ticks);
			if (!CanEnter(samples, ticks, GoldEntryRate, EntryPerHalf)
				|| ticks - samples.Peek() < MinGlassesTicks) return;
			Start = now;
			// A full stop is handled by the ordinary combo's clock. Only continued
			// slower typing should bring the glasses back.
			Until = double.PositiveInfinity;
			slowSince = 0;
			while (samples.Count > HistorySize) samples.Dequeue();
		}

		private bool SlowedDown(long ticks)
		{
			// A slow five-interval reading starts a grace period. Keep it only while
			// that stroke is in the recent history. Check overlapping spans so one
			// fast key in an alternating rhythm cannot reset the grace every time.
			if (slowSince < samples.Peek()) slowSince = 0;
			bool consistentlySlow = true;
			int intervals = samples.Count;
			foreach (long start in samples)
			{
				if (intervals < GraceIntervals) break;
				bool slow = (ticks - start) * GoldSustainRate > intervals * 60L * Stopwatch.Frequency;
				if (slow && intervals == SustainIntervals && slowSince == 0) slowSince = ticks;
				consistentlySlow &= slow;
				intervals--;
			}
			return consistentlySlow && slowSince != 0 && ticks - slowSince >= GraceTicks;
		}
	}

	private void ClearPace()
	{
		arcadePace.Clear();
		goldPace.Clear();
	}

	private void AdvancePace(double now)
	{
		if (arcadePace.Combo > 0 && now >= arcadePace.Until) goldPace.Clear();
		arcadePace.Advance(now);
	}

	internal void RecordStroke(long ticks, double now)
	{
		if (paused) return;
		if (arcadePace.Combo > 0 && now >= arcadePace.Until) goldPace.Clear();
		if (arcadePace.Record(ticks, now)) goldPace.Record(ticks, now);
	}

	// The two lens contours share a clip. Bake the fixed artwork and decorative glyphs
	// once on first use, so subsequent frames only move the reflections.
	private static class GlassArt
	{
		private const string Lenses =
			"M -99,-25 C -84,-31 -34,-31 -16,-25 Q -8,-23 -10,-13 " +
			"C -12,6 -17,23 -31,27 C -49,32 -76,31 -86,24 " +
			"C -96,17 -100,-4 -102,-18 Q -103,-23 -99,-25 Z " +
			"M 13,-25 C 32,-31 83,-32 101,-27 Q 107,-26 106,-19 " +
			"C 104,-2 100,17 91,24 C 81,32 51,33 32,28 " +
			"C 19,25 13,10 9,-12 Q 7,-22 13,-25 Z";
		internal static readonly Geometry Clip = Path(Lenses);
		internal static readonly DrawingGroup Frame = Art(PaintFrame);
		internal static readonly DrawingGroup Gloss = Art(PaintGloss);
		internal static readonly Rect StripBounds = new Rect(-7.5, -42, 15, Period + 126);
		internal static readonly Brush[] Strips = MakeStrips();
		internal static readonly int[] Speed = { 129, 99, 158, 118, 149, 90, 136, 112, 156, 94, 138, 103, 153, 121 };
		private const int Pitch = 13, Rows = 18;
		internal const int Period = Pitch * Rows;

		private static void PaintFrame(DrawingContext d)
		{
			At(d, 0, 4.2);
			d.DrawGeometry(B("433B162F"), Ink("453B162F", 9), Clip);
			d.Pop();
			// The arms taper into the hair. A curved bridge leaves the nose clear.
			Shape(d, "M -99,-28 L -121,-34 Q -125,-33 -121,-26 L -100,-11 " +
				"M 104,-29 L 125,-36 Q 129,-34 125,-28 L 103,-11", "25233D", "161426", 2.6);
			Shape(d, "M -18,-23 Q 0,-28 18,-23 L 15,-10 Q 0,-20 -15,-10 Z", "221F37", "100F20", 2.5);
			Shape(d, "M -11,-22 Q 0,-25 11,-22", null, "938CA9", 2.1);
			d.DrawGeometry(B("0D1020"), Ink("141022", 10), Clip);
			d.DrawGeometry(null, Ink("74559C/352852/664383", 6), Clip);
			d.DrawGeometry(B("342562/130F34/23173D/492A6B"), Ink("090A19", 2.7), Clip);
		}

		private static void PaintGloss(DrawingContext d)
		{
			d.PushClip(Clip);
			Shape(d, "M -108,-31 H 110 V -15 Q 58,5 8,-9 Q -54,9 -108,-11 Z",
				"3AD3DFFF/10FFB6EC");
			Shape(d, "M -82,-36 H -67 L -100,23 H -115 Z M -61,-36 H -56 L -89,23 H -94 Z " +
				"M 53,-36 H 68 L 33,31 H 18 Z M 74,-36 H 79 L 44,31 H 39 Z", "3FDBF4FF/0DF6BEFF");
			d.Pop();
			Shape(d, "M -97,-27 Q -80,-32 -50,-31 M 22,-29 Q 53,-34 94,-30",
				null, "E8FFCCF4", 1.7);
			Shape(d, "M -81,28 Q -69,33 -48,32 M 54,33 Q 79,34 88,29", null, "D3A3CFFF", 1.7);
			Shape(d, "M -106,-23 L -102,-22 M 106,-23 L 110,-24", null, "FFBEE2", 2.7);
		}

		private static Geometry PixelGlyph(string bits)
		{
			return BuildPixels(bits, 3, 2.35, 2.0);
		}

		private static Brush[] MakeStrips()
		{
			// Hand-drawn little symbols, unrelated to the user's keyboard or the active app.
			Geometry[] marks = {
				PixelGlyph("111101101101111"), PixelGlyph("010110010010111"),
				PixelGlyph("111001010010010"), PixelGlyph("111100110100111"),
				PixelGlyph("101101111001001"), PixelGlyph("111100110100100"),
				PixelGlyph("100010001010100"), PixelGlyph("001010100010001"),
				PixelGlyph("111001111100111"), PixelGlyph("001001010100100"),
				PixelGlyph("010101111101101"), PixelGlyph("000010111010000"),
				PixelGlyph("110100100100110"), PixelGlyph("111100111001111")
			};
			string[] colors = { "FFFFFF", "F9FFFFFF", "C8FFFFFF", "7BFFFFFF", "38FFFFFF" };
			var pattern = new Random(12030);
			var glow = new RadialGradientBrush(ColorOf("88FFFFFF"), ColorOf("00FFFFFF"));
			glow.Freeze();
			var result = new Brush[7];
			var symbols = new int[Rows];
			for (int i = 0; i < result.Length; i++)
			{
				for (int j = 0; j < Rows; j++) symbols[j] = pattern.Next(marks.Length);
				var strip = Art(d =>
				{
					// Repeat the first rows below the strip to keep the wrap seamless.
					for (int row = 0; row < Rows + 6; row++)
					{
						int n = row % Rows;
						int tail = 5 - n % 6;
						if (tail >= colors.Length) continue;
						At(d, 0, row * Pitch);
						if (tail == 0)
						{
							Box(d, -4.6, -43, 9.2, 47, 4, "00FFFFFF/38FFFFFF");
							d.DrawEllipse(glow, null, new Point(), 8, 10);
						}
						d.DrawGeometry(B(colors[tail]), null, marks[symbols[n]]);
						d.Pop();
					}
				});
				result[i] = Arcade.Mask(strip, StripBounds);
			}
			return result;
		}
	}

	private void DrawGlasses(DrawingContext d)
	{
		double age = Time - arcadePace.Start;
		double arrive = Ramp(age, 0, 0.16);
		double leave = Ramp(arcadePace.Until - Time, 0, ExitFade);
		double opacity = Math.Min(Ramp(age, 0, 0.10), leave) * (1 - GoldMix);
		if (opacity <= 0) return;
		double lift = lowMotion ? 0 : -36 * (1 - arrive) + 3 * Wave(age - 0.16, 0.11) - 14 * (1 - leave);
		At(d, 766, 274 + lift, -15.5);
		if (opacity < 1) d.PushOpacity(opacity);
		d.DrawDrawing(GlassArt.Frame);
		d.PushClip(GlassArt.Clip);
		d.PushOpacity(0.12);
		d.DrawGeometry(Arcade.Band(ArcadePhase), null, GlassArt.Clip);
		d.Pop();
		double flow = age * (lowMotion ? 0.55 : 1);
		for (int i = 0; i < GlassArt.Speed.Length; i++)
		{
			double x = (i < 7 ? -94 : 19) + (i % 7) * 12.8;
			double offset = (flow * GlassArt.Speed[i] + i * 109 + (i % 3) * 7) % GlassArt.Period;
			At(d, x, offset - GlassArt.Period - 36);
			d.PushOpacityMask(GlassArt.Strips[i % 7]);
			d.DrawRectangle(B(Arcade.Tint(i * 0.137 - ArcadePhase)), null, GlassArt.StripBounds);
			d.Pop();
			d.Pop();
		}
		if (!lowMotion && age > 0.17 && age < 0.64)
		{
			At(d, -144 + (age - 0.17) * 620, 0);
			Shape(d, "M 10,-35 H 32 L -5,35 H -27 Z M 39,-35 H 45 L 8,35 H 2 Z", "78C0ECFF/71FFBBF8/39FF6596");
			d.Pop();
		}
		d.Pop();
		d.DrawDrawing(GlassArt.Gloss);
		double sparkle = lowMotion ? 0 : Wave(age - 0.13, 0.55);
		if (sparkle > 0)
		{
			Stamp(d, ChargedKeys.PixelStar, B("FF5CBB"), 89, -30, 3.6 * sparkle);
			Stamp(d, ChargedKeys.PixelStar, Brushes.White, 89, -30, 2.3 * sparkle);
		}
		if (opacity < 1) d.Pop();
		d.Pop();
	}
}
