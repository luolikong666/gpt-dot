using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class Scene
{
	private enum Mouth
	{
		Smile, Rest, Sleep, Sip, Yawn, Round, Pout, Chew, Smirk, Laugh
	}

	// Crop once in source pixels. The sprite origin is (564, -6), at half scale.
	// Keep all frame textures frozen and reuse them at every desktop zoom level.
	private static class FaceArt
	{
		internal const int Steps = 12;
		internal static readonly BitmapSource[,] Lids = new BitmapSource[4, Steps];
		internal static readonly BitmapSource[,] Gaze = new BitmapSource[2, 3];
		internal static readonly BitmapSource Skin;
		internal static readonly BitmapSource Lips;
		internal static readonly Brush Blush;
		internal static readonly Geometry[] Bounds = {
			new RectangleGeometry(new Rect(640, 242, 100, 88)),
			new RectangleGeometry(new Rect(778, 204, 100, 88))
		};

		static FaceArt()
		{
			var eyes = Read("eyes");
			for (int column = 0; column < 4; column++)
			{
				for (int row = 0; row < Steps; row++)
				{
					Lids[column, row] = Crop(eyes, column, row, 200, 176);
				}
			}
			var gaze = Read("gaze");
			for (int side = 0; side < 2; side++)
			{
				Bounds[side].Freeze();
				for (int layer = 0; layer < 3; layer++)
					Gaze[side, layer] = Crop(gaze, side, layer, 200, 176);
			}
			var mouth = Read("mouth");
			Skin = Crop(mouth, 0, 0, 136, 120);
			Lips = Crop(mouth, 1, 0, 136, 120);
			Blush = new RadialGradientBrush(ColorOf("61EA5975"), ColorOf("00EC7691"));
			Blush.Freeze();
		}

		private static BitmapSource Crop(BitmapSource image, int column, int row, int width, int height)
		{
			var crop = new CroppedBitmap(image, new Int32Rect(column * width, row * height, width, height));
			crop.Freeze();
			return crop;
		}
	}

	private int DrawEye(DrawingContext d, bool rightSide, double closure, bool smile,
		double dx, double dy, double gleam, double sparkle, double time)
	{
		int side = rightSide ? 1 : 0;
		double originX = rightSide ? 778 : 640;
		double originY = rightSide ? 204 : 242;
		dx = Limit(dx, 6.5);
		dy = Limit(dy, 4.5);
		int level = (int)Math.Round(Clamp(closure) * FaceArt.Steps);
		if (level < FaceArt.Steps && Math.Abs(dx) + Math.Abs(dy) > 0.2)
		{
			d.PushClip(FaceArt.Bounds[side]);
			d.PushOpacity(Ease((Math.Abs(dx) + Math.Abs(dy)) * 0.5));
			Picture(d, FaceArt.Gaze[side, 0], originX, originY);
			Picture(d, FaceArt.Gaze[side, 1], originX + dx, originY + dy);
			Picture(d, FaceArt.Gaze[side, 2], originX, originY);
			d.Pop();
			d.Pop();
		}
		// Highlights belong underneath the moving lids, including during a wink.
		if (level < FaceArt.Steps && (gleam > 0.2 || sparkle > 0.2))
		{
			double x = (rightSide ? 817 : 718) + dx;
			double y = (rightSide ? 256 : 287) + dy;
			if (gleam > 0.2)
			{
				Stamp(d, star, gold, x, y, (rightSide ? 11 : 10) * gleam, 12);
			}
			if (sparkle > 0.2)
			{
				double pulse = Math.Sin(time * 4.2);
				Stamp(d, star, rightSide ? ice : gold, x, y, (12 + 2.8 * pulse) * sparkle,
					(rightSide ? -14 : 12) + 22 * Math.Sin(time * 1.8));
			}
		}
		if (level < FaceArt.Steps && GoldMix > 0) EyeLight(d, side);
		if (level > 0)
		{
			int column = (smile ? 2 : 0) + side;
			Picture(d, FaceArt.Lids[column, level - 1], originX, originY);
		}
		return level;
	}

	private void Expression(DrawingContext d, double cuddle, double sip, double surprise,
		double stretch, double joy, IdleMotion motion)
	{
		double age = Time - blink;
		double blinkAmount = Ramp(age, 0, 0.063) * (1 - Ramp(age, 0.108, 0.21));
		double relaxed = Math.Max(Math.Max(asleepMix, sip), Math.Max(Pose(Gesture.Doze), Pose(Gesture.Yawn)));
		double happy = Math.Max(Math.Max(cuddle, stretch), Pose(Gesture.Purr));
		double wink = Math.Max(Pose(Gesture.Wink), Pose(Gesture.Wave));
		double both = Math.Max(relaxed, happy);
		double leftLid = Math.Max(both, wink);
		double rightLid = both;
		bool smiling = happy > relaxed;
		double smile = Math.Max(Math.Max(focus, both), Math.Max(wink, surprise));
		double blush = Math.Max(Math.Max(wink, joy), Math.Max(cuddle, Pose(Gesture.Purr)));
		double sparkle = Pose(Gesture.Sparkle);
		double dx = 3.7 * lookX - 5.1 * Math.Max(focus, Pose(Gesture.Look)) + motion.GazeX;
		double dy = 1.15 * lookY + 0.37 * focus + motion.GazeY;
		double amount = Pose(gesture);
		double time = lowMotion ? 0 : Time;
		Mouth mouth = Mouth.Smile;
		if (amount > 0)
		{
			if (gesture >= Gesture.Hum)
			{
				blush = Math.Max(blush, amount);
				if (gesture != Gesture.Sparkle && gesture != Gesture.Cheer)
					smile = Math.Max(smile, amount);
			}
			switch (gesture)
			{
			case Gesture.Yawn:
				mouth = Mouth.Yawn;
				break;
			case Gesture.Sip:
				mouth = Mouth.Sip;
				break;
			case Gesture.Doze:
				mouth = Mouth.Sleep;
				break;
			case Gesture.Cheer:
				leftLid = rightLid = amount;
				smiling = true;
				break;
			case Gesture.Hum:
			case Gesture.Snuggle:
			case Gesture.Giggle:
			case Gesture.Chuckle:
				leftLid = rightLid = amount;
				smiling = true;
				if (gesture == Gesture.Giggle || gesture == Gesture.Chuckle)
					mouth = Mouth.Laugh;
				break;
			case Gesture.Shy:
				dx -= 2.4 * amount;
				dy += 1.7 * amount;
				leftLid = rightLid = 0.18 * amount;
				break;
			case Gesture.Daydream:
				dx += 2.6 * amount;
				dy -= 3.4 * amount;
				mouth = Mouth.Rest;
				break;
			case Gesture.Munch:
				leftLid = rightLid = amount;
				smiling = true;
				mouth = Mouth.Chew;
				break;
			case Gesture.Pout:
				leftLid = rightLid = 0.52 * amount;
				mouth = Mouth.Pout;
				break;
			case Gesture.Smirk:
				leftLid = 0.57 * amount;
				rightLid = 0.36 * amount;
				mouth = Mouth.Smirk;
				break;
			case Gesture.Listen:
				leftLid = 0.14 * amount;
				rightLid = 0.08 * amount;
				mouth = Mouth.Round;
				break;
			case Gesture.Glance:
				leftLid = rightLid = motion.Squint;
				mouth = Mouth.Rest;
				break;
			case Gesture.RubEye:
				leftLid = motion.Squint;
				rightLid = Math.Min(1, amount * 1.35);
				mouth = Mouth.Sleep;
				break;
			case Gesture.ChaseCloud:
				mouth = Mouth.Round;
				break;
			case Gesture.HandHeart:
				rightLid = motion.Squint;
				smiling = true;
				break;
			}
		}
		if (surprise > 0)
			mouth = Mouth.Round;
		if (asleepMix > 0.02)
		{
			leftLid = Math.Max(leftLid, asleepMix);
			rightLid = Math.Max(rightLid, asleepMix);
			mouth = Mouth.Sleep;
			smiling = false;
		}

		// A scheduled blink must not close the other eye mid-wink or turn a
		// deliberately asymmetric look into a second, unplanned expression.
		if (wink > 0 || (amount > 0 && (gesture == Gesture.HandHeart || gesture == Gesture.RubEye
			|| gesture == Gesture.Glance)))
			blinkAmount = 0;

		int leftLevel = DrawEye(d, false, Math.Max(leftLid, blinkAmount), smiling || wink > 0, dx, dy, joy, sparkle, time);
		int rightLevel = DrawEye(d, true, Math.Max(rightLid, blinkAmount), smiling, dx, dy, joy, sparkle, time);
		if (sparkle > 0.01)
		{
			Stamp(d, star, rose, 866 + 3 * Math.Sin(time * 4), 222, 8 * sparkle, 20 * Math.Sin(time * 2.1));
			Stamp(d, star, gold, 665, 250 + 3 * Math.Sin(time * 2.7), 7 * sparkle, 18 * Math.Sin(time * 2.1));
		}
		DrawMouth(d, smile, mouth);
		if (blush > 0.03)
		{
			d.PushOpacity(blush);
			DrawCheek(d, 711, 322);
			DrawCheek(d, 834, 293);
			d.Pop();
		}
		// Diffuse light falls over the completed face, including the mouth patch.
		if (GoldMix > 0)
		{
			if (leftLevel < FaceArt.Steps) EyeHalo(d, 0, leftLevel, dx, dy);
			if (rightLevel < FaceArt.Steps) EyeHalo(d, 1, rightLevel, dx, dy);
		}
	}

	private static void DrawCheek(DrawingContext d, double x, double y)
	{
		At(d, x, y, -15);
		d.DrawEllipse(FaceArt.Blush, null, new Point(), 24, 11);
		Shape(d, "M -10,2 L -7,-2 M -2,3 L 1,-3 M 6,2 L 9,-2", null, "ADF17A89", 1.65);
		d.Pop();
	}

	private void DrawMouth(DrawingContext d, double amount, Mouth shape)
	{
		if (amount <= 0.015)
			return;

		Picture(d, FaceArt.Skin, 740, 292);
		At(d, 775, 320, -15);
		// Keep the original mouth artwork on the face axis while it closes.
		double closed = Ramp(amount, 0.015, 0.76);
		double line = Ramp(closed, 0.74, 0.96);
		if (line < 1)
		{
			d.PushOpacity(1 - line);
			d.PushTransform(new ScaleTransform(1 - 0.48 * closed, 1 - 0.93 * closed));
			d.PushTransform(new RotateTransform(15));
			Picture(d, FaceArt.Lips, -35, -28);
			d.Pop();
			d.Pop();
			d.Pop();
		}
		if (line > 0)
		{
			d.PushOpacity(line);
			double age = lowMotion ? 0 : Time - start;
			switch (shape)
			{
			case Mouth.Rest:
				Shape(d, "M -9,-1 Q 0,5 9,-1", null, "88445B", 2.35);
				break;
			case Mouth.Sleep:
				Shape(d, "M -7,0 Q -3,2 0,0 Q 4,2 7,0", null, "844558", 2.2);
				break;
			case Mouth.Sip:
				Shape(d, "M -5,-3 Q 5,-2 1,0 Q 5,3 -5,3", null, "904558", 2.4);
				break;
			case Mouth.Yawn:
				RoundMouth(d, 10, 6 + 11 * amount);
				break;
			case Mouth.Round:
				double size = gesture == Gesture.Listen ? 4.8 : gesture == Gesture.ChaseCloud ? 6.2 : 8;
				RoundMouth(d, size, 1.22 * size);
				break;
			case Mouth.Pout:
				Shape(d, "M -9,2 Q -5,-3 0,-1 Q 5,-3 9,2", null, "8B4656", 2.5);
				Shape(d, "M -3,4 Q 0,6 3,4", null, "D68D8D", 1.7);
				break;
			case Mouth.Chew:
				double chew = 0.5 + 0.5 * Math.Sin(age * 17);
				if (chew > 0.37)
					RoundMouth(d, 6.3, 1.8 + 5.2 * chew);
				else
					Shape(d, "M -8,0 Q -4,4 0,0 Q 4,4 8,0", null, "88465A", 2.5);
				break;
			case Mouth.Smirk:
				Shape(d, "M -11,0 C -6,4 -2,3 1,0 Q 8,5 13,-4", null, "87435B", 2.65);
				break;
			case Mouth.Laugh:
				d.PushTransform(new ScaleTransform(1, 0.88 + 0.12 * Math.Sin(age * 15)));
				Shape(d, "M -13,-5 Q 0,-1 13,-5 C 11,14 -11,14 -13,-5 Z",
					"924353/EB7E89/FFB4A8", "75374D", 1.85);
				Shape(d, "M -8,4 Q 1,0 8,4 Q 0,12 -8,4", "FFAFA7");
				d.Pop();
				break;
			default:
				Shape(d, "M -12,-2 C -9,4 -3,4 0,0 C 4,4 9,4 12,-2", null, "87435B", 2.65);
				break;
			}
			d.Pop();
		}
		d.Pop();
	}

	private static void RoundMouth(DrawingContext d, double width, double height)
	{
		Dot(d, 0, 0, width, height, "904959/EC818B/FFB3A9", "7B3D51", 1.7);
		Dot(d, 0, height * 0.47, width * 0.67, height * 0.31, "FFAFA7");
	}
}
