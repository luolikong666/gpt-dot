using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class Scene
{
	// Same schedule and shuffled deck as before. Avoid repeating the previous
	// gesture at a shuffle boundary or directly after a manual performance.
	private Gesture NextIdle()
	{
		// Keep a full shuffle even when its first item matches the last one.
		// Hiding the cloud only removes its two gestures from automatic playback.
		for (int attempts = 0; attempts <= idleSet.Length; attempts++)
		{
			if (idleIndex == idleSet.Length)
			{
				ShuffleIdles();
				idleIndex = 0;
			}
			if (!CanPlayIdle(idleSet[idleIndex]))
			{
				idleIndex++;
				continue;
			}
			if (idleSet[idleIndex] == gesture)
			{
				int other = idleIndex + 1;
				while (other < idleSet.Length && !CanPlayIdle(idleSet[other]))
					other++;
				if (other == idleSet.Length)
				{
					idleIndex = other;
					continue;
				}
				(idleSet[idleIndex], idleSet[other]) = (idleSet[other], idleSet[idleIndex]);
			}
			return idleSet[idleIndex++];
		}
		return Gesture.Nod;
	}

	private bool CanPlayIdle(Gesture kind)
	{
		return showCloud || (kind != Gesture.Look && kind != Gesture.ChaseCloud);
	}

	private static bool RaisesHands(Gesture kind)
	{
		return kind == Gesture.Listen || kind == Gesture.RubEye || kind == Gesture.Chuckle
			|| kind == Gesture.ChaseCloud || kind == Gesture.HandHeart;
	}

	private struct IdleMotion
	{
		internal double Tilt, Vertical, Lean, Wing, GazeX, GazeY, Squint;
		internal double LeftLift, RightLift, LeftAngle, RightAngle, Heart, Accent;
		internal Point LeftHand, RightHand;
	}

	private static Vector CloudFlight(double phase)
	{
		// Keep the cloud clear of the monitor and the message in the top left.
		double arc = phase * Math.PI * 2;
		return new Vector(44 * Math.Sin(arc - 0.5), -7 - 17 * Math.Sin(arc * 2 - 0.8));
	}

	private IdleMotion Motion()
	{
		IdleMotion m = default;
		double pose = Pose(gesture);
		if (pose <= 0)
			return m;
		double t = Clamp((Time - start) / duration);
		double swing = lowMotion ? 0 : pose;
		double phase = lowMotion ? 0.48 : t;
		double beat = Math.Sin(phase * Math.PI * 6);
		switch (gesture)
		{
		case Gesture.Listen:
			// Pause briefly with the near hand cupped by the ear.
			m.Tilt = (8 - 2 * Ramp(t, 0.42, 0.56)) * swing;
			m.Lean = 5 * swing;
			m.GazeX = 4.6 * pose;
			m.GazeY = -1.8 * pose;
			m.RightLift = pose;
			m.RightHand = new Point(911, 274 + 2 * beat);
			m.RightAngle = -161 + 4 * beat;
			m.Accent = pose;
			break;
		case Gesture.Glance:
			// Eyes lead the head, with a little blink between the two looks.
			double eyes = 2 * Ramp(t, 0.39, 0.50) - 1;
			double turn = 2 * Ramp(t, 0.43, 0.58) - 1;
			m.GazeX = 6.3 * eyes * pose;
			m.GazeY = (eyes - 0.8) * pose;
			m.Tilt = 4.3 * turn * swing;
			m.Lean = 14 * turn * swing;
			m.Vertical = -3 * swing;
			m.Squint = 0.82 * Wave(t - 0.394, 0.088) * swing;
			break;
		case Gesture.RubEye:
			double rub = Math.Sin(phase * Math.PI * 9);
			m.Tilt = (4.2 + 1.3 * rub) * swing;
			m.Vertical = 6 * swing;
			m.RightLift = pose;
			m.RightHand = new Point(812 + 6 * rub, 254 + 3 * Math.Cos(phase * Math.PI * 9));
			m.RightAngle = 139 + 8 * rub;
			m.Squint = (0.59 + 0.41 * Wave(phase - 0.27, 0.41)) * pose;
			break;
		case Gesture.Chuckle:
			double laugh = Math.Sin(phase * Math.PI * 12);
			m.Tilt = (3 + 1.5 * laugh) * swing;
			m.Vertical = (-3 + 3.5 * laugh) * swing;
			m.Wing = 4 * swing * laugh;
			m.RightLift = pose;
			m.RightHand = new Point(767, 311 + 2 * laugh);
			m.RightAngle = 122 + 4 * laugh;
			m.Accent = pose;
			break;
		case Gesture.ChaseCloud:
			Vector flight = lowMotion ? new Vector() : CloudFlight(t);
			m.Tilt = (-2 + 0.034 * flight.X) * swing;
			m.Lean = -4 * swing;
			m.GazeX = (-6.4 + 0.02 * flight.X) * pose;
			m.GazeY = (-2.3 + 0.055 * flight.Y) * pose;
			m.Wing = 6 * beat * swing;
			m.LeftLift = pose * (0.99 + 0.01 * beat);
			m.LeftHand = new Point(588 + 0.35 * flight.X, 188 + 0.38 * flight.Y);
			m.LeftAngle = 137 + 0.12 * flight.X;
			break;
		case Gesture.HandHeart:
			double join = Ramp(t, 0.23, 0.39) * (1 - Ramp(t, 0.65, 0.8));
			double gap = 20 * (1 - join);
			m.Tilt = -4.5 * swing;
			m.Vertical = -3 * swing;
			m.Squint = Ramp(t, 0.36, 0.45) * (1 - Ramp(t, 0.60, 0.69)) * pose;
			m.LeftHand = new Point(781 - gap, 370);
			m.RightHand = new Point(781 + gap, 370);
			m.LeftAngle = -126;
			m.RightAngle = 126;
			m.LeftLift = m.RightLift = pose;
			m.Heart = Ramp(pose, 0.74, 0.993);
			m.Accent = m.Heart * join;
			break;
		}
		// Let an incoming keystroke reach the keyboard on its original schedule.
		if (cancel >= start && Typing)
		{
			double returning = 1 - Ramp(Time - cancel, 0, lowMotion ? 0.054 : 0.068);
			m.LeftLift *= returning;
			m.RightLift *= returning;
			m.Heart *= returning;
			m.Accent *= returning;
		}
		return m;
	}

	private void DrawHand(DrawingContext d, Point tip, double angle, int side, int bend,
		double lift, double tilt, double heartPose)
	{
		bool point = side == 0 && gesture == Gesture.ChaseCloud;
		bool listen = side == 1 && gesture == Gesture.Listen;
		double special = (point || listen) ? Ramp(lift, 0.58, 0.9) : heartPose;
		if (special < 1)
		{
			// Do not change the ordinary typing hand or its timing.
			At(d, tip.X, tip.Y, angle);
			if (special > 0) d.PushOpacity(1 - special);
			d.DrawDrawing(hands[side, bend]);
			if (special > 0) d.Pop();
			d.Pop();
		}
		if (special <= 0)
			return;
		d.PushOpacity(special);
		if (heartPose > 0)
		{
			HeartHand(d, tip, tilt, side);
		}
		else
		{
			At(d, tip.X, tip.Y, angle);
			if (point)
			{
				// The index finger extends past the monitor towards the cloud.
				Shape(d, "M -21,-36 Q -31,-30 -29,-18 Q -35,-8 -26,-7 Q -23,-1 -16,-4 "
					+ "Q -13,1 -7,-1 L 5,20 C 10,29 20,24 16,15 L 7,-8 C 20,0 25,-7 17,-16 "
					+ "L 4,-35 Z", "F7C5BF/FFE8D8/FFF1DE/FFD6C3", "714452", 1.7);
				Shape(d, "M -26,-7 Q -27,-12 -22,-16 M -16,-4 Q -17,-9 -13,-13 "
					+ "M -7,-1 L -9,-9 M 7,-8 L 4,-13", null, "A86D73", 1.4);
				Shape(d, "M 8,18 L 4,9", null, "C0FFFBF2", 2.2);
			}
			else
			{
				Shape(d, "M -6,-34 L -14,-20 Q -31,-12 -26,-5 Q -23,-1 -13,-5 "
					+ "L -12,12 C -12,22 -3,22 -2,15 C -2,26 9,26 9,17 "
					+ "C 11,25 20,22 20,13 Q 26,17 28,10 Q 32,-15 20,-35 Z",
					"F9C7BE/FFE9DA/FFEDDA/FFC9B8", "784655", 1.7);
				Shape(d, "M -2,15 Q -2,8 -1,2 M 9,17 L 9,3 M 20,13 L 20,2 M -13,-5 Q -7,-7 -6,-15",
					null, "B37475", 1.35);
				Shape(d, "M 3,16 L 3,10 M 14,15 L 14,9", null, "BDFFFAF1", 2.5);
			}
			d.Pop();
		}
		d.Pop();
	}

	private static void HeartHand(DrawingContext d, Point tip, double tilt, int side)
	{
		At(d, tip.X, tip.Y, tilt);
		if (side == 0)
			d.PushTransform(new ScaleTransform(-1, 1));
		// Each index finger and thumb frame half of the little heart.
		Shape(d, "M 0,0 C 4,-13 19,-18 30,-11 Q 38,-7 39,4 Q 44,8 41,16 Q 42,23 34,26 "
			+ "Q 31,34 23,34 L 13,33 Q 8,32 1,26 Q -2,23 2,20 C 14,15 26,6 21,0 "
			+ "Q 16,-6 8,3 Q 1,9 0,0 Z", "FFF1DE/FFE7D6/FFC7B9", "774553", 1.72);
		Shape(d, "M 29,2 Q 38,-1 39,5 M 31,11 Q 41,10 41,16 M 24,19 Q 31,19 34,26",
			null, "A66970", 1.6);
		Shape(d, "M 6,-4 Q 16,-13 23,-9", null, "B5FFFCED", 2.35);
		Shape(d, "M 1,23 Q 9,25 17,19 Q 13,28 7,28 Z", "66F59194");
		if (side == 0)
			d.Pop();
		d.Pop();
	}

	private void IdleDetails(DrawingContext d, IdleMotion motion, Matrix bodyPose)
	{
		if (motion.Accent <= 0.005)
			return;
		double pulse = lowMotion ? 0 : Math.Sin((Time - start) * 8);
		d.PushTransform(new MatrixTransform(bodyPose));
		d.PushOpacity(motion.Accent);
		if (gesture == Gesture.Listen)
		{
			At(d, 958 + 3 * pulse, 245, -14);
			Shape(d, "M -4,-9 Q 4,0 -4,9 M 4,-16 Q 18,0 4,16", null, "FFFCFF", 6);
			Shape(d, "M -4,-9 Q 4,0 -4,9 M 4,-16 Q 18,0 4,16", null, "A682C9", 2.7);
			d.Pop();
		}
		else if (gesture == Gesture.Chuckle)
		{
			At(d, 944, 269 + 3 * pulse, -9);
			Shape(d, "M 0,-6 L 7,-15 M 6,0 L 18,-4 M 6,8 L 16,11", null, "FFF5ED", 6);
			Shape(d, "M 0,-6 L 7,-15 M 6,0 L 18,-4 M 6,8 L 16,11", null, "E78EAD", 3);
			d.Pop();
		}
		else if (gesture == Gesture.HandHeart)
		{
			double size = motion.Accent * (14 + 1.6 * pulse);
			Stamp(d, heart, Brushes.White, 781, 378, size + 2);
			Stamp(d, heart, B("FF9FB6/EF5380"), 781, 378, size);
			Stamp(d, star, Brushes.White, 775, 372, 3.6);
			Stamp(d, star, gold, 729, 367 + 3 * pulse, 8.5, 15);
			Stamp(d, star, rose, 833, 373 - 3 * pulse, 7.5, -15);
		}
		d.Pop();
		d.Pop();
	}
}
