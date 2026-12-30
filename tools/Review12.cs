// Offline WPF review. Load the built application without starting its window or input sensor.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Review12
{
	private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
	private static Type sceneType, gestureType;
	private static string output;
	private static int count;
	private static bool legacy;

	private static object Get(FrameworkElement scene, string name)
	{
		object value = scene;
		foreach (string part in name.Split('.'))
		{
			Type type = value.GetType();
			FieldInfo field = type.GetField(part, Members);
			value = field != null ? field.GetValue(value) : type.GetProperty(part, Members).GetValue(value, null);
		}
		return value;
	}

	private static void Set(FrameworkElement scene, string name, object value)
	{
		sceneType.GetField(name, Members).SetValue(scene, value);
	}

	private static object Call(FrameworkElement scene, string name, params object[] args)
	{
		return sceneType.GetMethod(name, Members).Invoke(scene, args);
	}

	private static void Step(FrameworkElement scene, double now)
	{
		Call(scene, "Step", now);
	}

	private static FrameworkElement Create(int width, bool reduced = false)
	{
		var scene = (FrameworkElement)Activator.CreateInstance(sceneType, true);
		scene.Width = width;
		scene.Height = width * 0.9;
		scene.Measure(new Size(scene.Width, scene.Height));
		scene.Arrange(new Rect(0, 0, scene.Width, scene.Height));
		Set(scene, "lowMotion", reduced);
		Step(scene, 0);
		return scene;
	}

	private static double Start(FrameworkElement scene, string action)
	{
		if (action == "Blink")
		{
			Set(scene, "blink", 0.0);
			return 0.21;
		}
		if (action == "Sleep")
		{
			Call(scene, "Pause", true);
			return 2.0;
		}
		if (action == "Tap")
		{
			Call(scene, "Tap", 0.0);
			return 0.24;
		}
		if (action == "Open" || action == "Rest") return 1;
		if (action == "BlinkTwice")
		{
			Set(scene, "blink", 0.10);
			Set(scene, "nextBlink", 0.41);
			return 0.78;
		}
		object gesture = Enum.Parse(gestureType, action);
		if (legacy)
			Call(scene, "Play", gesture, 2.6);
		else
			Call(scene, "Perform", gesture, null);
		if (legacy) Set(scene, "nextBlink", 1000.0);
		return (double)Get(scene, "duration");
	}

	private static void Save(FrameworkElement scene, string label)
	{
		scene.UpdateLayout();
		var frame = new RenderTargetBitmap((int)scene.Width, (int)Math.Ceiling(scene.Height),
			96, 96, PixelFormats.Pbgra32);
		frame.Render(scene);
		var encoder = new PngBitmapEncoder();
		encoder.Frames.Add(BitmapFrame.Create(frame));
		using (var file = File.Create(Path.Combine(output, label + ".png"))) encoder.Save(file);
		count++;
	}

	private static void Check(bool condition, string message)
	{
		if (!condition) throw new InvalidOperationException(message);
	}

	private static void Render(string action, int width, int frames, bool reduced)
	{
		var scene = Create(width, reduced);
		// Keep the illustrated keystrokes and blink times reproducible across builds.
		// Only exported previews use this seed. Interactive scenes and tests stay random.
		if (!legacy) Set(scene, "random", new Random(12030));
		bool top = action == "Gold" || action == "GoldNoPop";
		if (action == "Glasses" || action == "NoPop" || top)
		{
			bool hidden = action == "NoPop" || action == "GoldNoPop";
			if (hidden) sceneType.GetProperty("ShowKeys", Members).SetValue(scene, false, null);
			// The offline review only replays ordinary strokes. No effect flag is forced.
			const string sample = "HelloShuanglingHelloShuangling";
			double At(int i)
			{
				if (!top) return 0.12 + Math.Min(i, 10) * 0.36 + Math.Max(i - 10, 0);
				if (i <= 8) return 0.12 + i * 0.37;
				if (i <= 20) return 3.08 + (i - 8) * 0.21;
				return 5.6 + (i - 20) * 0.5;
			}
			int next = 0;
			Set(scene, "nextBlink", top ? 6.12 : 2.4);
			for (int i = 0; i < frames; i++)
			{
				double t = frames == 1 ? (top ? 5.54 : 3.55) : (top ? 9.6 : 8.0) * i / (frames - 1);
				while (next < sample.Length && At(next) <= t)
				{
					double at = At(next);
					Call(scene, "RecordStroke", (long)Math.Round(at * Stopwatch.Frequency), at);
					if (hidden) Call(scene, "Tap", at);
					else Call(scene, "PlayKey", at, (int)char.ToUpperInvariant(sample[next]), sample[next].ToString());
					Step(scene, at);
					next++;
				}
				Step(scene, t);
				Save(scene, action + (frames == 1 ? "" : "-" + i.ToString("D3")));
			}
			return;
		}
		double duration = Start(scene, action);
		for (int i = 0; i < frames; i++)
		{
			double t = frames > 1 ? i * 1.0 / (frames - 1) : 0.50;
			Step(scene, t * duration);
			Save(scene, action + (frames == 1 ? "" : "-" + i.ToString("D3")));
		}
	}

	private static readonly string[] Added = { "Listen", "Glance", "RubEye", "Chuckle", "ChaseCloud", "HandHeart" };

	private static void CheckDeck(bool cloud)
	{
		var scene = Create(336);
		Set(scene, "showCloud", cloud);
		int length = cloud ? 26 : 24;
		string previous = null;
		for (int cycle = 0; cycle < 100; cycle++)
		{
			var seen = new HashSet<string>();
			for (int i = 0; i < length; i++)
			{
				object next = Call(scene, "NextIdle");
				string name = next.ToString();
				Check(name != previous, "Repeated " + name);
				Check(cloud || (name != "Look" && name != "ChaseCloud"), "Hidden cloud selected");
				Check(seen.Add(name), "Duplicate in deck " + name);
				previous = name;
				Set(scene, "gesture", next);
			}
			foreach (string name in Added)
				Check(seen.Contains(name) == (cloud || name != "ChaseCloud"), "Deck missing " + name);
		}
		Console.WriteLine("PASS 100 x " + length + " complete decks, cloud=" + cloud);
	}

	private static void CheckIdle()
	{
		var scene = Create(336);
		var seen = new HashSet<string>();
		string prev = "";
		int starts = 0;
		for (int tick = 0; tick <= 7200; tick++)
		{
			double now = tick / 10.0;
			if (tick % 300 == 0) Call(scene, "Wake");
			Step(scene, now);
			if (!(bool)Get(scene, "Acting") || (double)Get(scene, "start") != now) continue;
			string name = Get(scene, "gesture").ToString();
			Check(prev != name, "Timed schedule repeated " + name);
			double seconds = (double)Get(scene, "duration");
			double gap = (double)Get(scene, "nextIdle") - now - seconds;
			Check(gap >= 5.999 && gap <= 9.601, "Unexpected gap");
			seen.Add(name);
			starts++;
			prev = name;
		}
		Check(seen.Count == 26, "Timed schedule missing " + (26 - seen.Count));
		Console.WriteLine("PASS 720 simulated seconds, all 26 idles, " + starts + " starts");

		scene = Create(336);
		Step(scene, 85.1);
		Check((bool)Get(scene, "Asleep") && !(bool)Get(scene, "Acting"), "Sleep threshold");
		Call(scene, "Wake");
		Step(scene, 85.4);
		Check(!(bool)Get(scene, "Asleep"), "Wake");
		Call(scene, "Pause", true);
		Call(scene, "Tap", 85.6);
		Call(scene, "Perform", Enum.Parse(gestureType, "Chuckle"), null);
		Step(scene, 110);
		Check(!(bool)Get(scene, "Acting") && !(bool)Get(scene, "Typing"), "Paused");
		Call(scene, "Pause", false);
		Call(scene, "StartGame");
		Step(scene, 132);
		Check((bool)Get(scene, "Playing") && !(bool)Get(scene, "Acting"), "Game");
		Console.WriteLine("PASS sleep, wake, pause and game");
	}

	private static void CheckInput()
	{
		foreach (string name in Added)
		{
			foreach (bool reduced in new[] { false, true })
			{
				var scene = Create(336, reduced);
				double now = Start(scene, name) * 0.5;
				Step(scene, now);
				Call(scene, "PlayKey", now, 65, "A");
				Call(scene, "PlayKey", now + 0.01, 76, "L");
				Step(scene, now + 0.02);
				Check((bool)Get(scene, "Typing") && (int)Get(scene, "PopCount") == 2, "Typing " + name);
				Check((double)Get(scene, "nextPop") - now < 0.14, "Contact delayed " + name);
				Step(scene, now + 0.07);
				object motion = Call(scene, "Motion");
				foreach (string lift in new[] { "LeftLift", "RightLift", "Heart" })
					Check((double)motion.GetType().GetField(lift, Members).GetValue(motion) < 0.001, "Hand still raised " + name);
				Step(scene, now + 0.27);
				Check(!(bool)Get(scene, "Acting"), "Did not release " + name);
				Step(scene, now + 1.4);
				Check((int)Get(scene, "PopCount") == 0 && !(bool)Get(scene, "Typing"), "Stale popup " + name);
				scene = Create(336, reduced);
				now = Start(scene, name) * 0.5;
				Step(scene, now);
				Call(scene, "Pointer", now, -0.4, 0.4, true, false, false);
				Step(scene, now + 0.32);
				Check((bool)Get(scene, "Mousing") && (name == "Glance" || !(bool)Get(scene, "Acting")), "Mouse " + name);
			}
		}
		Console.WriteLine("PASS typing and pointer interrupts, 6 gestures x 2 modes");
	}

	private static System.Windows.Controls.MenuItem Theatre(Window window)
	{
		var menu = (System.Windows.Controls.ContextMenu)window.GetType().GetMethod("BuildMenu", Members).Invoke(window, null);
		foreach (object item in menu.Items)
		{
			var entry = item as System.Windows.Controls.MenuItem;
			if (entry != null && (string)entry.Header == "表情小剧场") return entry;
		}
		throw new InvalidOperationException("Expression menu missing");
	}

	private static void CheckMenu()
	{
		// No Show() or HWND creation. Do not register the input sensor or display a tray icon.
		Type pet = sceneType.Assembly.GetType("Pet");
		var window = (Window)Activator.CreateInstance(pet, true);
		try
		{
			var scene = (FrameworkElement)pet.GetField("View", Members).GetValue(window);
			Check(pet.GetProperty("Sensor", Members).GetValue(window, null) == null, "Unexpected sensor");
			Check(!window.ShowActivated && !window.Focusable, "Activation");
			var selected = new HashSet<string>();
			foreach (object item in Theatre(window).Items)
			{
				var entry = item as System.Windows.Controls.MenuItem;
				if (entry == null) continue;
				entry.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.MenuItem.ClickEvent));
				Check((bool)Get(scene, "Acting") && Get(scene, "bubble") != null, "Menu " + entry.Header);
				selected.Add(Get(scene, "gesture").ToString());
			}
			Check(selected.Count == 18, "Menu size");
			foreach (string name in Added) Check(selected.Contains(name), "Menu missing " + name);
			sceneType.GetProperty("CloudEnabled", Members).SetValue(scene, false, null);
			foreach (object item in Theatre(window).Items)
			{
				var entry = item as System.Windows.Controls.MenuItem;
				if (entry != null)
					Check(entry.IsEnabled == ((string)entry.Header != "追云朵"), "Hidden cloud " + entry.Header);
			}
			Call(scene, "Pause", true);
			Check(!Theatre(window).IsEnabled, "Paused menu");
			Console.WriteLine("PASS 18 menu actions, hidden cloud and paused menu");
		}
		finally { window.Close(); }
	}

	private static void CheckArt()
	{
		foreach (int width in new[] { 206, 266, 336, 420, 525, 650 })
		{
			foreach (bool reduced in new[] { false, true })
			{
				var scene = Create(width, reduced);
				double now = 0;
				foreach (string name in Enum.GetNames(gestureType))
				{
					Step(scene, now);
					double duration = Start(scene, name);
					foreach (double phase in new[] { 0.15, 0.5, 0.84 })
					{
						Step(scene, now + phase * duration);
						scene.UpdateLayout();
						var image = new RenderTargetBitmap(width, (int)Math.Ceiling(width * 0.9),
							96, 96, PixelFormats.Pbgra32);
						image.Render(scene);
						var center = new byte[4];
						image.CopyPixels(new Int32Rect(width / 2, (int)(width * 0.43), 1, 1), center, 4, 0);
						Check(center[3] > 230, "Unexpected transparency " + name);
					}
					now += duration + 0.01;
				}
			}
		}
		Console.WriteLine("PASS all 32 states at 6 sizes, both motion settings, 3 phases");
	}

	private static byte[] FacePixels(string action, double time, bool blink, bool right)
	{
		var scene = Create(1600, true);
		Start(scene, action);
		Set(scene, "nextBlink", 1000.0);
		Set(scene, "blink", blink ? time - 0.08 : -1000.0);
		Step(scene, time);
		scene.UpdateLayout();
		var frame = new RenderTargetBitmap(1600, 1440, 96, 96, PixelFormats.Pbgra32);
		frame.Render(scene);
		var region = right ? new Int32Rect(863, 532, 154, 112) : new Int32Rect(641, 600, 107, 95);
		var pixels = new byte[region.Width * region.Height * 4];
		frame.CopyPixels(region, pixels, region.Width * 4, 0);
		return pixels;
	}

	private static int Violet(byte[] pixels)
	{
		int count = 0;
		for (int i = 0; i < pixels.Length; i += 4)
			if (pixels[i] > pixels[i + 1] + 48 && pixels[i] > pixels[i + 2] + 25) count++;
		return count;
	}

	private static void CheckEyes()
	{
		var open = FacePixels("Open", 0.08, false, true);
		var wink = FacePixels("Wink", 0.8, true, true);
		int changed = 0;
		for (int i = 0; i < open.Length; i++)
			if (Math.Abs((int)open[i] - wink[i]) > 1) changed++;
		Check(changed == 0, "Wink altered other eye: " + changed);
		Check(Violet(FacePixels("Wink", 0.8, true, false)) < 10, "Wink left iris");
		foreach (bool right in new[] { true, false })
		{
			int normal = Violet(FacePixels("Open", 0.08, false, right));
			int closed = Violet(FacePixels("Open", 0.08, true, right));
			int sleeping = Violet(FacePixels("Sleep", 2, false, right));
			int smile = Violet(FacePixels("Hum", 1.2, false, right));
			int half = Violet(FacePixels("Pout", 1.15, false, right));
			Console.WriteLine("Violet pixels right={0}: open {1}, half {2}, closed {3}, sleep {4}, smile {5}",
				right, normal, half, closed, sleeping, smile);
			Check(normal > half && half > 100 && closed < 10 && sleeping < 10 && smile < 10, "Lid coverage");
		}
		Check(Violet(FacePixels("HandHeart", 1.83, true, false)) > 1000, "Heart wink overlap");
		Check(Violet(FacePixels("HandHeart", 1.83, true, true)) < 10, "Heart wink");
		Console.WriteLine("PASS gaze, lid occlusion and single eye isolation");
	}

	private static void CheckFilter()
	{
		var pulse = sceneType.Assembly.GetType("Pulse", true);
		var type = pulse.GetNestedType("StrokeFilter", BindingFlags.NonPublic);
		var filter = Activator.CreateInstance(type, true);
		var take = (Func<int, int, bool, bool>)type.GetMethod("Take", Members)
			.CreateDelegate(typeof(Func<int, int, bool, bool>), filter);
		var normalize = (Func<int, int, int, int>)pulse.GetMethod("Normalize", BindingFlags.Static | BindingFlags.NonPublic)
			.CreateDelegate(typeof(Func<int, int, int, int>));
		bool Key(int raw, bool pressed, int flags = 0) => take(raw, normalize(raw, 0, flags), pressed);

		foreach (int key in new[] { 65, 90, 48, 57, 96, 105, 106, 111, 188, 190, 219, 222, 226 })
		{
			Check(Key(key, true), "Text key rejected " + key);
			for (int i = 0; i < 20; i++) Check(!Key(key, true), "Held key counted twice");
			Check(!Key(key, false) && Key(key, true), "Release and press");
			Key(key, false);
		}
		foreach (int key in new[] { 8, 9, 13, 16, 20, 27, 32, 35, 37, 46, 93, 112, 123, 144, 229, 255 })
			Check(!Key(key, true) && !Key(key, false), "Non-character key counted " + key);
		foreach (int modifier in new[] { 17, 18, 91, 92 })
		{
			foreach (int flags in new[] { 0, 2 })
			{
				Key(modifier, true, flags);
				for (int i = 0; i < 6; i++)
				{
					Check(!Key(65 + i, true), "Shortcut counted " + modifier);
					Key(65 + i, false);
				}
				Key(modifier, false, flags);
				Check(Key(65, true), "Modifier not released " + modifier);
				Key(65, false);
			}
		}
		Key(16, true);
		Check(Key(65, true) && Key(49, true) && Key(97, true), "Shift or keypad error");
		type.GetMethod("Reset", Members).Invoke(filter, null);
		Check(Key(65, true), "Stale key after reset");
		Console.WriteLine("PASS text keys, repeat suppression, Shift, Ctrl, Alt, Win, function keys and keypad");
	}

	private static void Stroke(FrameworkElement scene, long ticks, double delay = 0)
	{
		double now = ticks / (double)Stopwatch.Frequency + delay;
		Call(scene, "RecordStroke", ticks, now);
		Call(scene, "PlayKey", now, 65, null);
		Step(scene, now);
	}

	private static bool InArcade(FrameworkElement scene) => (bool)Get(scene, "ArcadeActive");

	private static int Samples(FrameworkElement scene) =>
		((System.Collections.ICollection)Get(scene, "arcadePace.samples")).Count;

	private static void CheckPace()
	{
		long second = Stopwatch.Frequency;
		var scene = Create(336);
		for (int i = 0; i < 25; i++) Stroke(scene, i * second / 20);
		Check(!InArcade(scene), "One short burst triggered");
		for (int i = 1; i <= 20; i++) Step(scene, 1.25 + i * 0.2);
		Check(!InArcade(scene) && Samples(scene) == 0, "Stale burst");
		foreach (int rate in new[] { 60, 75, 89, 90 })
		{
			scene = Create(336);
			for (int i = 0; i < 60; i++)
			{
				Stroke(scene, i * 60L * second / rate);
				Check(!InArcade(scene), "Slow entry at " + rate);
			}
		}

		// A short flurry in just one of the two halves cannot start the mode.
		foreach (int first in new[] { 2, 5 })
		{
			scene = Create(336);
			for (int i = 0; i < first; i++) Stroke(scene, i * second / 10);
			for (int i = 0; i < 7 - first; i++) Stroke(scene, 11 * second / 4 + i * second / 8);
			Check(!InArcade(scene), "Uneven halves " + first);
		}
		// Six intervals at exactly 91/min, and one tick too long on the last interval.
		long Tick(int i) => i * 60L * second / 91;
		scene = Create(336);
		for (int i = 0; i < 7; i++) Stroke(scene, Tick(i) + (i == 6 ? 1 : 0));
		Check(!InArcade(scene), "Slower than 91/min by one tick");
		scene = Create(336);
		for (int i = 0; i < 7; i++)
		{
			Stroke(scene, Tick(i));
			Check(InArcade(scene) == (i == 6), "Entry at 91/min");
		}

		// Exactly three in 2.4 seconds may maintain the mode without a fade or re-entry.
		double start = (double)Get(scene, "arcadePace.Start");
		long last = Tick(6);
		long sustainStep = 4 * second / 5;
		for (int i = 1; i <= 30; i++)
		{
			if (i > 3)
			{
				Step(scene, (last + sustainStep - 1) / (double)second);
				Check((double)Get(scene, "ArcadeMix") > 0.999, "Flicker at sustain boundary");
			}
			last += sustainStep;
			Stroke(scene, last);
			Check(InArcade(scene) && (double)Get(scene, "arcadePace.Start") == start, "Dropped 75/min");
		}
		// A key just after the cutoff cannot extend or re-arm the previous combo.
		last += sustainStep + 1;
		Stroke(scene, last);
		Step(scene, last / (double)second + 0.20);
		Check(!InArcade(scene) && Samples(scene) == 1, "Slow key rescued a fading combo");
		Stroke(scene, last + second / 4);
		Check(!InArcade(scene) && Samples(scene) == 2, "Stale history reactivated mode");
		for (int i = 2; i < 14; i++) Stroke(scene, last + i * second / 4);
		Check(InArcade(scene) && (int)Get(scene, "arcadePace.Combo") == 14, "Clean re-entry");
		Step(scene, last / (double)second + 5.5);
		Check(!InArcade(scene) && Samples(scene) == 0, "Idle expiry without key messages");

		// Reproduce fast typing followed by continuous, slower input. No full stop.
		foreach (int rate in new[] { 45, 60, 70, 74 })
		{
			scene = Create(336);
			for (int i = 0; i <= 40; i++) Stroke(scene, i * second / 10);
			Check(InArcade(scene), "Fast start");
			for (int i = 1; i <= 48; i++)
			{
				Stroke(scene, 4 * second + i * 60L * second / rate);
				if (i >= 7) Check(!InArcade(scene), "Slow typing kept mode at " + rate);
			}
		}
		Call(scene, "Pause", true);
		for (int i = 0; i < 25; i++) Stroke(scene, 60 * second + i * second / 5);
		Check(!InArcade(scene) && Samples(scene) == 0, "Paused monitoring");

		scene = Create(336);
		Call(scene, "Demo");
		for (int i = 0; i < 80; i++) Step(scene, i / 25.0);
		for (int i = 0; i < 40; i++)
		{
			Step(scene, 3.2 + i / 10.0);
			Call(scene, "KeyPress", new Point(161, 235));
			Call(scene, "Tap", 3.2 + i / 10.0);
		}
		Check(!InArcade(scene) && Samples(scene) == 0, "Manual actions counted");
		Check(!Enum.IsDefined(gestureType, "Glasses") && !Enum.IsDefined(gestureType, "Gold"), "Typing effect exposed as gesture");
		Console.WriteLine("PASS short bursts, 90/min off, 91/min entry, 75/min sustain, 74/min exit, re-entry and manual actions");
	}

	private static void CheckSilentTyping()
	{
		// Exercise the app's display-off route without creating a window, registering
		// a sensor or querying another application's input field.
		var type = sceneType.Assembly.GetType("Pulse", true);
		object sensor = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
		void Init(string name, object value) => type.GetField(name, Members).SetValue(sensor, value);
		Init("enabled", true);
		Init("display", false);
		Init("strokes", Activator.CreateInstance(type.GetNestedType("StrokeFilter", BindingFlags.NonPublic), true));
		var scene = Create(336);
		var showKeys = sceneType.GetProperty("ShowKeys", Members);
		showKeys.SetValue(scene, false, null);
		int counted = 0, beats = 0;
		double time = 0;
		Init("TypingStroke", (Action<long>)(ticks =>
		{
			Check(ticks > 0, "Missing timestamp");
			counted++;
			Call(scene, "RecordStroke", (long)(time * Stopwatch.Frequency), time);
		}));
		Init("beat", (Action<int, string>)((key, glyph) =>
		{
			Check(key == -1 && glyph == null, "Hidden keyboard passed a key to the scene");
			beats++;
			Call(scene, "Tap", time);
			Step(scene, time);
		}));
		var input = type.GetMethod("Input", Members);
		void Key(int code, int flags) => input.Invoke(sensor, new object[] { code, 0, flags });
		for (int i = 0; i < 14; i++)
		{
			time = 0.25 * i;
			Key(65, 0);
			Key(65, 1);
		}
		Check(counted == 14 && beats == 14 && Golden(scene), "Raw display-off route failed");
		Step(scene, time + 0.2);
		Check((int)Get(scene, "PopCount") == 0 && (double)Call(scene, "CloudBeat") > 0.5,
			"Hidden input lost contact or generated a popup");
		time += 0.3;
		Key(17, 0);
		for (int i = 0; i < 8; i++) Key(67, 0);
		Key(67, 1);
		Key(17, 1);
		Check(counted == 14 && beats == 23, "Shortcut or repeat incremented speed / dropped hand feedback");

		// Unconfirmed target, rhythm-only fallback and toggling popups midway.
		foreach (bool reduced in new[] { false, true })
		foreach (string mode in new[] { "unknown", "rhythm", "toggle" })
		{
			scene = Create(336, reduced);
			for (int i = 0; i < 14; i++)
			{
				time = i * 0.25;
				Call(scene, "RecordStroke", i * Stopwatch.Frequency / 4, time);
				if (mode == "toggle" && i == 7) showKeys.SetValue(scene, false, null);
				if (mode == "unknown" || mode == "rhythm") Call(scene, "ClearKeys");
				if (mode == "unknown") Call(scene, "PlayKey", time, 65, null);
				else if (mode == "toggle" && i < 7) Call(scene, "PlayKey", time, 65, "a");
				else Call(scene, "Tap", time);
				Step(scene, time);
			}
			RenderAt(scene, time + 0.2);
			var contacts = (System.Collections.ICollection)Get(scene, "contacts");
			Check(Golden(scene) && (int)Get(scene, "arcadePace.Combo") == 14 && (int)Get(scene, "PopCount") == 0, mode);
			Check(contacts.Count > 0 && ((double)Call(scene, "CloudBeat") > 0) == !reduced, mode + " contact");
			showKeys.SetValue(scene, true, null);
			Check(Golden(scene), "Display switch ended gold");
			for (int i = 1; i <= 6; i++)
			{
				double at = time + i * 0.90;
				Call(scene, "RecordStroke", (long)(at * Stopwatch.Frequency), at);
				Call(scene, "Tap", at);
				Step(scene, at);
			}
			Check(!InArcade(scene) && contacts.Count == 0, mode + " exit");
		}
		Console.WriteLine("PASS display-off input, no key data, unknown field, rhythm fallback, toggle, impacts and cloud");
	}

	private static RenderTargetBitmap RenderAt(FrameworkElement scene, double at)
	{
		Step(scene, at);
		scene.UpdateLayout();
		var frame = new RenderTargetBitmap((int)scene.Width, (int)Math.Ceiling(scene.Height),
			96, 96, PixelFormats.Pbgra32);
		frame.Render(scene);
		return frame;
	}

	private static byte[] Region(BitmapSource frame, int x, int y, int w, int h)
	{
		double scale = frame.PixelWidth / 800.0;
		var rect = new Int32Rect((int)(x * scale), (int)(y * scale), (int)(w * scale), (int)(h * scale));
		var pixels = new byte[rect.Width * rect.Height * 4];
		frame.CopyPixels(rect, pixels, rect.Width * 4, 0);
		return pixels;
	}

	private static void CheckColour(byte[] a, byte[] b, byte[] after, string area)
	{
		int changed = 0, red = 0, blue = 0, dark = 0, remaining = 0;
		for (int i = 0; i < a.Length; i += 4)
		{
			if (Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1]) + Math.Abs(a[i + 2] - b[i + 2]) > 40)
				changed++;
			if (a[i] - a[i + 2] > 30 || b[i] - b[i + 2] > 30) blue++;
			if (a[i + 2] - a[i] > 30 || b[i + 2] - b[i] > 30) red++;
			if (a[i] + a[i + 1] + a[i + 2] < 285 && a[i + 3] == 255) dark++;
			if (after[i] + after[i + 1] + after[i + 2] < 285 && after[i + 3] == 255) remaining++;
		}
		Check(red > 3 && blue > 3 && changed > a.Length / 100 && dark > remaining + a.Length / 50,
			area + " RGB " + red + "/" + blue + ", motion " + changed + ", dark " + dark + "/" + remaining);
	}

	private static void CheckReflections()
	{
		foreach (int width in new[] { 206, 266, 336, 420, 525, 650 })
		foreach (bool reduced in new[] { false, true })
		{
			var scene = Create(width, reduced);
			for (int i = 0; i < 13; i++) Stroke(scene, i * 2 * Stopwatch.Frequency / 5);
			Check((int)Get(scene, "arcadePace.Combo") == 13 && !Golden(scene), "Regular combo");
			// Reset only the finger animation, leaving a longer interval for reduced motion.
			Call(scene, "ClearKeys");
			var first = RenderAt(scene, 4.90);
			var second = RenderAt(scene, 6.30);
			Check(InArcade(scene) && (int)Get(scene, "Delay") == (reduced ? 39 : 18), "Animation speed");
			var after = RenderAt(scene, 6.80);
			Check(!InArcade(scene) && (int)Get(scene, "arcadePace.Combo") == 0, "Combo did not clear");
			void Test(string name, int x, int y, int w, int h) =>
				CheckColour(Region(first, x, y, w, h), Region(second, x, y, w, h), Region(after, x, y, w, h),
					name + " " + width + " reduced=" + reduced);
			Test("Left lens", 318, 306, 75, 55);
			Test("Right lens", 422, 273, 78, 59);
			Test("Keyboard", 247, 549, 244, 74);
		}
		Console.WriteLine("PASS animated colour in both lenses and keyboard, 6 sizes x 2 modes, clean exit");
		var longRun = Create(336);
		for (int i = 0; i < 1050; i++)
		{
			double now = i / 16.0;
			Call(longRun, "RecordStroke", (long)Math.Round(now * Stopwatch.Frequency), now);
			Call(longRun, "PlayKey", now, 65, "a");
			Step(longRun, now);
			if (i == 99 || i == 1049) RenderAt(longRun, now);
			Check((int)Get(longRun, "PopCount") <= 8, "Unbounded key popups");
		}
		Check((int)Get(longRun, "arcadePace.Combo") == 999, "Counter overflow");
		Call(longRun, "Pause", true);
		Check((int)Get(longRun, "arcadePace.Combo") == 0 && !InArcade(longRun), "Stale paused combo");
		Console.WriteLine("PASS 1050 simulated strokes, bounded popups and 3-digit counter");
	}

	private static void CheckCloudFeedback()
	{
		foreach (int width in new[] { 206, 266, 336, 420, 525, 650 })
		foreach (bool reduced in new[] { false, true })
		{
			var scene = Create(width, reduced);
			for (int i = 0; i < 16; i++)
			{
				double now = i * 0.2;
				Call(scene, "RecordStroke", i * Stopwatch.Frequency / 5, now);
				Call(scene, "PlayKey", now, 65, "a");
				Step(scene, now);
			}
			var active = Region(RenderAt(scene, 3.2), 42, 127, 170, 120);
			var center = (Point)Call(scene, "CloudPosition");
			var local = new Point((center.X - 360) * width / 800, (center.Y + 44) * width / 800);
			Check(Call(scene, "Spot", local).ToString() == "Cloud", "Moving cloud hit test");
			double beat = (double)Call(scene, "CloudBeat");
			Check(reduced ? beat == 0 : beat > 0.5, "Cloud landing response");
			var property = sceneType.GetProperty("CloudEnabled", Members);
			property.SetValue(scene, false, null);
			var hidden = Region(RenderAt(scene, 3.2), 42, 127, 170, 120);
			int red = 0, blue = 0, residual = 0;
			for (int i = 0; i < active.Length; i += 4)
			{
				if (active[i + 2] > active[i] + 55 && active[i + 2] > 135) red++;
				if (active[i] > active[i + 2] + 55 && active[i] > 135) blue++;
				if (hidden[i + 3] > 0) residual++;
			}
			Check(red > 4 && blue > 4 && residual == 0, "Cloud headset or hidden particles " + width + "/" + reduced);
			Check(Golden(scene) && Call(scene, "Spot", local).ToString() != "Cloud", "Hidden cloud affects gold");
			property.SetValue(scene, true, null);
			Step(scene, 5.35);
			Check(!InArcade(scene) && (double)Call(scene, "CloudBeat") == 0, "Cloud did not settle");
		}
		Console.WriteLine("PASS cloud pads, key contact, moving hit test, hide and return, 6 sizes x 2 modes");
	}

	private static bool Golden(FrameworkElement scene) => (bool)Get(scene, "GoldActive");

	private static void CheckGoldPace()
	{
		long f = Stopwatch.Frequency;
		var scene = Create(336);
		for (int i = 0; i < 80; i++)
		{
			Stroke(scene, i * 60L * f / 179);
			Check(!Golden(scene), "179/min entered gold");
		}
		Check(InArcade(scene), "179/min should be regular arcade");
		scene = Create(336);
		for (int i = 0; i < 12; i++)
		{
			Stroke(scene, i * f / 3);
			Check(Golden(scene) == (i == 11), "Gold entry at exactly 180/min");
		}
		double entry = (double)Get(scene, "goldPace.Start");
		double regular = (double)Get(scene, "arcadePace.Start");
		long last = 11 * f / 3;
		for (int i = 0; i < 30; i++)
		{
			last += 2 * f / 5;
			Step(scene, (last - 1) / (double)f);
			Check((double)Get(scene, "GoldMix") > 0.999, "Gold flicker at 150/min");
			Stroke(scene, last);
			Check(Golden(scene) && (double)Get(scene, "goldPace.Start") == entry, "Drop at 150/min");
		}
		for (int i = 0; i < 10; i++)
		{
			last += 60L * f / 149;
			Stroke(scene, last);
		}
		Check(!Golden(scene) && InArcade(scene), "149/min did not demote");
		Check((int)Get(scene, "arcadePace.Combo") == 52 && (double)Get(scene, "arcadePace.Start") == regular,
			"Demotion interrupted the combo");
		for (int i = 0; i < 36; i++)
		{
			last += f / 5;
			Stroke(scene, last);
		}
		Check(Golden(scene), "Could not re-enter gold");
		Step(scene, last / (double)f + 1.45);
		Check(!Golden(scene) && InArcade(scene), "Missing intermediate tier on stop");
		Step(scene, last / (double)f + 2.6);
		Check(!Golden(scene) && !InArcade(scene), "Still active after stop");
		for (int i = 0; i < 40; i++) Stroke(scene, last + 3 * f + i * f / 8);
		Check(Golden(scene), "No gold before pause");
		Call(scene, "Pause", true);
		Call(scene, "Pause", false);
		Check(!Golden(scene) && !InArcade(scene) && (int)Get(scene, "goldPace.Combo") == 0, "Gold after pause");
		Console.WriteLine("PASS 179 regular, 180 gold, 150 sustain, 149 demote, combo continuity, re-entry, stop, pause");
	}

	private static int WarmPixels(byte[] pixels, bool white)
	{
		int count = 0;
		for (int i = 0; i < pixels.Length; i += 4)
		{
			int r = pixels[i + 2], g = pixels[i + 1], b = pixels[i];
			if (white ? r >= 250 && g >= 247 && b >= 235 : r > 180 && g > 105 && r - b > 80 && g - b > 34)
				count++;
		}
		return count;
	}

	private static void CheckGoldArt()
	{
		long f = Stopwatch.Frequency;
		foreach (int width in new[] { 206, 266, 336, 420, 525, 650 })
		foreach (bool reduced in new[] { false, true })
		{
			var scene = Create(width, reduced);
			sceneType.GetProperty("ShowKeys", Members).SetValue(scene, false, null);
			Set(scene, "nextBlink", 100.0);
			for (int i = 0; i < 24; i++)
			{
				double at = i * 0.15;
				Call(scene, "RecordStroke", i * 3 * f / 20, at);
				Call(scene, "Tap", at);
				Step(scene, at);
			}
			var active = RenderAt(scene, 3.65);
			Check(Golden(scene) && (double)Get(scene, "GoldMix") > 0.999 && (int)Get(scene, "PopCount") == 0,
				"Gold without popups " + width);
			var center = (Point)Call(scene, "CloudPosition");
			// At this beat the left eye sits lower than the right, especially while tilted.
			int x = (int)Math.Round(center.X) - 360, y = (int)Math.Round(center.Y) + 44;
			foreach (var eye in new[] { Region(active, x - 25, y - 12, 22, 24), Region(active, x - 1, y - 24, 22, 24) })
				Check(WarmPixels(eye, true) * 4 > eye.Length / 2, "Cloud eye core " + width + "/" + reduced);
			foreach (var eye in new[] { Region(active, 325, 317, 41, 37), Region(active, 430, 288, 45, 35) })
				Check(WarmPixels(eye, true) * 4 > eye.Length / 2, "Eye core " + width);
			var board = Region(active, 231, 554, 273, 69);
			Check(WarmPixels(board, false) > board.Length / 90, "Golden keyboard " + width);
			Set(scene, "blink", 3.57);
			var shut = Region(RenderAt(scene, 3.65), 310, 258, 194, 124);
			Call(scene, "ClearPace");
			var plain = Region(RenderAt(scene, 3.65), 310, 258, 194, 124);
			for (int i = 0; i < shut.Length; i++)
				Check(shut[i] == plain[i], "Residual glow on closed lids " + width);
		}
		Console.WriteLine("PASS white-gold eyes, cloud eyes and keyboard with popups off, no light across closed lids, all sizes and modes");
	}

	private static void Tests()
	{
		CheckFilter();
		CheckPace();
		CheckGoldPace();
		CheckGoldArt();
		CheckSilentTyping();
		CheckCloudFeedback();
		CheckReflections();
		CheckDeck(true);
		CheckDeck(false);
		CheckIdle();
		CheckInput();
		CheckMenu();
		CheckEyes();
		CheckArt();
	}

	[STAThread]
	private static int Main(string[] args)
	{
		try
		{
			if ((args.Length != 2 || args[1] != "--test") && args.Length < 5)
			{
				Console.Error.WriteLine("Review12 <exe> --test | <exe> <out> <width> <frames> <all|actions> [low]");
				return 2;
			}
			Assembly app = Assembly.LoadFrom(Path.GetFullPath(args[0]));
			sceneType = app.GetType("Scene", true);
			gestureType = app.GetType("Gesture", true);
			legacy = sceneType.GetMethod("Perform", Members) == null;
			if (args[1] == "--test")
			{
				Tests();
				return 0;
			}
			output = args[1];
			Directory.CreateDirectory(output);
			int width = int.Parse(args[2]);
			int frames = int.Parse(args[3]);
			string[] actions = args[4] == "all" ? Enum.GetNames(gestureType) : args[4].Split(',');
			foreach (string action in actions)
				Render(action, width, frames, args.Length > 5 && args[5] == "low");
			Console.WriteLine("{0}  {1} frames, width {2}", app.GetName().Version, count, width);
			return 0;
		}
		catch (Exception error)
		{
			Console.Error.WriteLine(error.GetBaseException());
			return 1;
		}
	}
}
