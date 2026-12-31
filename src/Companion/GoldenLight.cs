using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class Scene
{
	// Build the bright area from the original eye openings. The lashes and fringe
	// stay intact. The same 12 lid layers used by the normal face hide the light.
	private static class GoldenLight
	{
		internal static readonly Brush[] Openings = { Opening(0), Opening(1) };
		internal static readonly Brush[] Cores = { Core(0.70, 0.55), Core(0.43, 0.64) };
		internal static readonly Point[] CloudCentres = { new Point(-14.5, -2.2), new Point(11.5, -10.5) };
		internal static readonly Brush CloudCore = Radial("FFFFFFFE", "FFFFFFFB", "FFFFFEF9", "FFFFFDF6", "FCFFFCEF", "00FFFBE6");
		internal static readonly Brush Halo = Radial("FFFFFDF6", "F4FFFDF3", "C4FFFAE5", "84FFF2D3", "47FFE6B3", "14FFE6B3", "00FFE6B3");
		internal static readonly Brush Bloom = Radial("FFFFFCF5", "F9FFFDF7", "C2FFFDF4", "52FFFBE6", "00FFFBE6");
		internal static readonly Brush Beam = Radial("FFFFFEFA", "DAFFFDF6", "8CFFF9E9", "34FFF7DC", "00FFF3BA");
		internal static readonly Brush Amber = Radial("FFFFF3C1", "E9FFDA4F", "86FF9B1D", "00FF7100");
		internal static readonly Brush Flash = Radial("FFFFFFFF", "FCFFFED5", "7CFFED8E", "00FFBD18");

		private static Brush Radial(params string[] colors)
		{
			var gradient = new RadialGradientBrush();
			for (int i = 0; i < colors.Length; i++)
				gradient.GradientStops.Add(new GradientStop(ColorOf(colors[i]), (double)i / (colors.Length - 1)));
			gradient.Freeze();
			return gradient;
		}

		private static Brush Core(double x, double y)
		{
			var gradient = new RadialGradientBrush { Center = new Point(x, y),
				GradientOrigin = new Point(x, y), RadiusX = 0.34, RadiusY = 0.36 };
			gradient.GradientStops.Add(new GradientStop(ColorOf("FFFFFF"), 0));
			gradient.GradientStops.Add(new GradientStop(ColorOf("FFFFF4"), 0.56));
			gradient.GradientStops.Add(new GradientStop(ColorOf("FFF9E9"), 0.83));
			gradient.GradientStops.Add(new GradientStop(ColorOf("FFE5A6"), 1));
			gradient.Freeze();
			return gradient;
		}

		private static Brush Opening(int side)
		{
			BitmapSource back = FaceArt.Gaze[side, 0], front = FaceArt.Gaze[side, 2];
			int stride = back.PixelWidth * 4;
			var pixels = new byte[stride * back.PixelHeight];
			var cover = new byte[pixels.Length];
			back.CopyPixels(pixels, stride, 0);
			front.CopyPixels(cover, stride, 0);
			for (int i = 0; i < pixels.Length; i += 4)
			{
				byte alpha = (byte)((pixels[i + 3] * (255 - cover[i + 3]) + 127) / 255);
				pixels[i] = pixels[i + 1] = pixels[i + 2] = pixels[i + 3] = alpha;
			}
			var mask = BitmapSource.Create(back.PixelWidth, back.PixelHeight, 96, 96,
				PixelFormats.Pbgra32, null, pixels, stride);
			mask.Freeze();
			var brush = new ImageBrush(mask) { Stretch = System.Windows.Media.Stretch.Fill };
			brush.Freeze();
			return brush;
		}
	}

	private double GoldPulse => lowMotion ? 0 : 0.54 * Wave(Time - goldPace.Start, 0.48)
		+ 0.3 * Wave(Time - arcadePace.Last, 0.19) + 0.16 * (1 + Math.Sin(Time * 5.2)) * 0.5;

	private void EyeLight(DrawingContext d, int side)
	{
		d.PushOpacity(GoldOpacity);
		d.PushOpacityMask(GoldenLight.Openings[side]);
		d.DrawRectangle(GoldenLight.Cores[side], null, FaceArt.Bounds[side].Bounds);
		d.Pop();
		d.Pop();
	}

	private void EyeHalo(DrawingContext d, int side, int level, double dx, double dy)
	{
		double open = 1.0 - level / (double)FaceArt.Steps;
		double x = (side == 0 ? 710 : 820) + 0.25 * dx;
		double y = (side == 0 ? 290 : 260) + 0.25 * dy + 8 * (1 - open);
		At(d, x, y, -15.5);
		d.PushOpacity(GoldOpacity * Ease(open));
		d.PushTransform(new ScaleTransform(1, 0.42 + 0.58 * open));
		DrawRadiance(d, side == 0 ? 0.95 : 1.05, side == 0 ? -1 : 1);
		d.Pop();
		d.Pop();
		d.Pop();
	}

	// Two concentric falloffs soften the aperture boundary and light the lashes.
	// Send the long end of each ray outward, never across the bridge of the nose.
	private void DrawRadiance(DrawingContext d, double scale, int direction)
	{
		double power = scale * (1 + 0.16 * GoldPulse);
		d.PushTransform(new ScaleTransform(direction * power, power));
		d.DrawEllipse(GoldenLight.Halo, null, new Point(2, 1), 78, 69);
		Ray(d, 2, 68, 6.7, 0.88);
		Ray(d, -21, 55, 5.3, 0.71);
		Ray(d, 28, 47, 5.2, 0.60);
		Ray(d, -52, 38, 4.3, 0.49);
		d.DrawEllipse(GoldenLight.Bloom, null, new Point(0, 2), 42, 36);
		d.Pop();
	}

	private static void Ray(DrawingContext d, double angle, double reach, double thickness, double opacity)
	{
		At(d, 0, 0, angle);
		d.PushOpacity(opacity);
		d.DrawEllipse(GoldenLight.Beam, null, new Point(reach * 0.53, 0), reach, thickness);
		d.Pop();
		d.Pop();
	}

	private void CloudEyes(DrawingContext d, double radius)
	{
		double fit = radius / 55;
		d.PushTransform(new ScaleTransform(fit, fit));
		d.PushOpacity(GoldOpacity);
		// The cloud's eyes are close together. Lay down both halos before the cores
		// so the amber edge of one halo cannot dim the other eye.
		foreach (Point eye in GoldenLight.CloudCentres)
		{
			At(d, eye.X, eye.Y, -17);
			DrawRadiance(d, 0.44, eye.X < 0 ? -1 : 1);
			d.Pop();
		}
		foreach (Point eye in GoldenLight.CloudCentres)
		{
			At(d, eye.X, eye.Y, -17);
			d.DrawEllipse(GoldenLight.CloudCore, null, new Point(), 11.8, 15.3);
			d.Pop();
		}
		d.Pop();
		d.Pop();
	}
}
