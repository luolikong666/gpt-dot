using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class Scene : FrameworkElement
{
	internal sealed class KeyCap
	{
		internal int Code;

		internal Point Center;

		internal double Width;

		internal double Height;

		internal string Legend;

		internal Geometry Mark;
	}

	private sealed class HandTrack
	{
		private struct Landing
		{
			public int Code;

			public double Begin;

			public double At;
		}

		private readonly bool rightSide;

		private readonly Point home;

		private Point from;

		private Point goal;

		private readonly Queue<Landing> coming = new Queue<Landing>(8);

		private double travel;

		private double began = -1000.0;

		private double height;

		private double reserved = -1000.0;

		public double LastContact => reserved;

		public int Key { get; private set; }

		public double Contact => began + travel;

		public HandTrack(bool right)
		{
			rightSide = right;
			home = (right ? new Point(808.0, 549.0) : new Point(687.0, 529.0));
			from = (goal = home);
			Key = -1;
		}

		public void Reset()
		{
			coming.Clear();
			from = (goal = home);
			began = (reserved = -1000.0);
			travel = 0.0;
			Key = -1;
		}

		public void Advance(double now, bool reduced)
		{
			while (coming.Count > 0 && coming.Peek().Begin <= now)
			{
				Landing next = coming.Dequeue();
				Move(next, Tip(next.Begin, reduced), reduced);
			}
			if (Key >= 0 && now - reserved >= 0.98)
			{
				Reset();
			}
		}

		private void Move(Landing next, Point origin, bool reduced)
		{
			from = origin;
			Key = next.Code;
			goal = KeyPoint(Key);
			began = next.Begin;
			travel = next.At - began;
			height = (reduced ? 3.0 : (7.0 + Math.Min(11.0, Distance(from, goal) * 0.12))) * Math.Min(1.0, travel / 0.066);
		}

		public void Start(double now, Random r, int key, bool reduced, Point? origin, double readyAt)
		{
			Advance(now, reduced);
			Point point = origin ?? Tip(now, reduced);
			bool flag = key >= 0;
			if (!flag)
			{
				int[] array = (rightSide ? rightZone : leftZone);
				for (int i = 0; i < 18; i++)
				{
					key = array[r.Next(array.Length)];
					if (key != Key && (i > 9 || Distance(point, KeyPoint(key)) < 89.0))
					{
						break;
					}
				}
				if (key == Key)
				{
					key = array[(Array.IndexOf(array, key) + 1) % array.Length];
				}
			}
			bool flag2 = reserved - now > 0.11;
			double num = (flag ? Math.Max(now, reserved + (flag2 ? 0.01 : 0.021)) : now);
			double num2 = (reduced ? 0.054 : 0.068) + Math.Min(0.048, Distance(point, KeyPoint(key)) * 0.00042);
			if (num > now)
			{
				num2 = Math.Max(flag2 ? 0.015 : 0.026, num2 * 0.74 - (num - now) * 0.45);
			}
			if (!flag || coming.Count >= 7)
			{
				coming.Clear();
				num = now;
			}
			reserved = Math.Max(readyAt, num + num2);
			Landing landing = default(Landing);
			landing.Code = key;
			landing.Begin = num;
			landing.At = reserved;
			Landing landing2 = landing;
			if (num <= now)
			{
				Move(landing2, point, reduced);
			}
			else
			{
				coming.Enqueue(landing2);
			}
		}

		public Point Tip(double now, bool reduced)
		{
			if (Key < 0)
			{
				return home;
			}
			double num = now - began;
			if (num < travel)
			{
				double num2 = Clamp(num / travel);
				Point result = Mix(from, goal, Ease(num2));
				result.Y -= height * Math.Sin(Math.PI * num2);
				return result;
			}
			double num3 = now - Contact;
			Point a = goal;
			a.Y += 2.5 * Wave(num3, 0.071) - (double)(reduced ? 7 : 14) * Ramp(num3, 0.018, 0.162);
			a.Y -= (reduced ? 0.0 : 2.5) * Wave(num3 - 0.08, 0.18);
			return Mix(a, home, Ramp(num3, 0.54, 0.97));
		}

		public double Force(double now)
		{
			double t = now - Contact;
			if (Key >= 0)
			{
				return Ramp(t, -0.019, 0.014) * (1.0 - Ramp(t, 0.034, 0.144));
			}
			return 0.0;
		}

		public double Light(double now)
		{
			double t = now - Contact;
			if (Key >= 0)
			{
				return Ramp(t, 0.0, 0.012) * (1.0 - Ramp(t, 0.052, 0.31));
			}
			return 0.0;
		}
	}

	private sealed class Pop
	{
		public const double Life = 0.94;

		public readonly int Code;

		public readonly int Order;

		public int Color => Order % 3;

		public double Hue => Order / 6.0;

		public readonly double At;

		public readonly double Width;

		public readonly Geometry Glyph;

		public readonly Geometry ArcadeGlyph;

		public Pop(int code, string glyph, double at, int order)
		{
			Code = code;
			At = at;
			Order = order;
			double emSize = ((glyph.Length == 1) ? 44 : ((glyph.Length <= 3) ? 30 : 23));
			Typeface typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
			FormattedText formattedText = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, emSize, Brushes.White, 1.0);
			Geometry geometry = formattedText.BuildGeometry(new Point(0.0, 0.0));
			Rect rect = geometry.Bounds;
			if (rect.IsEmpty)
			{
				rect = new Rect(0.0, 0.0, 1.0, 1.0);
			}
			Width = Math.Max(57.0, Math.Min(114.0, rect.Width + 25.0));
			double num = Math.Min(1.0, (Width - 16.0) / Math.Max(1.0, rect.Width));
			geometry.Transform = new MatrixTransform(num, 0.0, 0.0, num, (0.0 - num) * (rect.X + rect.Width * 0.5), (0.0 - num) * (rect.Y + rect.Height * 0.5));
			geometry.Freeze();
			Glyph = geometry;
			ArcadeGlyph = PixelFont.Find(glyph) ?? geometry;
		}
	}

	internal const double WidthUnits = 800.0;

	internal const double HeightUnits = 720.0;

	internal const double OriginX = 360.0;

	internal const double OriginY = -44.0;

	private const double Never = -1000.0;

	private static readonly BitmapSource body = Read("body");

	private static readonly BitmapSource sleeve = Read("sleeve");

	private static readonly BitmapSource cup = Read("cup");

	private static readonly BitmapSource wing = Read("wing");

	private static readonly BitmapSource cloud = Read("cloud");

	private static readonly Dictionary<string, Brush> paints = new Dictionary<string, Brush>();

	private static readonly Dictionary<string, Pen> strokes = new Dictionary<string, Pen>();

	private static readonly Dictionary<string, Geometry> paths = new Dictionary<string, Geometry>();

	private static readonly Brush ice = B("98EEFF");

	private static readonly Brush rose = B("FF8DB1");

	private static readonly Brush gold = B("FFE28C");

	private static readonly Brush lilac = B("DCC4FF");

	private static readonly Geometry star = Path("M 0,-1 C .14,-.19 .21,-.16 .89,0 C .19,.15 .16,.23 0,1 C -.15,.21 -.22,.15 -.89,0 C -.19,-.15 -.15,-.24 0,-1 Z");

	private static readonly Geometry heart = Path("M 0,1 C -2,-.35 -.7,-1.53 0,-.63 C .65,-1.53 2,-.35 0,1 Z");

	private static readonly Geometry petal = Path("M 0,-1 Q -1.1,-.51 0,1 Q 1.1,-.51 0,-1 Z");

	private static readonly Typeface font = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

	private static readonly Matrix screenMatrix = new Matrix(1.018, 0.155, 0.112, 1.06, 389.0, 238.0);

	private static readonly Matrix keyboardMatrix = new Matrix(0.94, 0.162, -0.55, 0.414, 652.0, 494.0);

	private static readonly Rect deck = new Rect(-5.0, -6.0, 286.0, 140.0);

	private static readonly Point pointerHome = new Point(931.0, 587.0);

	private readonly Random random = new Random();

	private readonly List<Pop> pops = new List<Pop>(8);

	private bool showKeys = true;

	private int colorIndex;

	private double nextPop = -1000.0;

	private readonly HandTrack left = new HandTrack(right: false);

	private readonly HandTrack right = new HandTrack(right: true);

	private readonly int[] replies = new int[11];

	private readonly DrawingGroup deskArt;

	private readonly DrawingGroup monitorArt;

	private readonly DrawingGroup keyboardArt;

	private readonly DrawingGroup mouseArt;

	private readonly DrawingGroup companion;

	private readonly DrawingGroup[] decals = new DrawingGroup[3];

	private readonly DrawingGroup[,] hands = new DrawingGroup[2, 3];

	private readonly DrawingGroup[] cuffs = new DrawingGroup[2];

	private readonly DrawingGroup[] zMarks = new DrawingGroup[3];

	private readonly Point[] stars = new Point[5]
	{
		new Point(41.0, 77.0),
		new Point(198.0, 116.0),
		new Point(116.0, 56.0),
		new Point(68.0, 133.0),
		new Point(202.0, 57.0)
	};

	private readonly Gesture[] idleSet =
	{
		Gesture.Look,
		Gesture.Nod,
		Gesture.Stretch,
		Gesture.Sip,
		Gesture.Wink,
		Gesture.Flutter,
		Gesture.Purr,
		Gesture.Yawn,
		Gesture.Hum,
		Gesture.Daydream,
		Gesture.Doze,
		Gesture.Giggle,
		Gesture.Snuggle,
		Gesture.Wave,
		Gesture.Munch,
		Gesture.Pout,
		Gesture.Shy,
		Gesture.Sparkle,
		Gesture.Cheer,
		Gesture.Smirk,
		Gesture.Listen,
		Gesture.Glance,
		Gesture.RubEye,
		Gesture.Chuckle,
		Gesture.ChaseCloud,
		Gesture.HandHeart
	};

	private int idleIndex;

	private int sceneIndex;

	private int streak;

	private int collected;

	private double last = -1000.0;

	private double lastAction;

	private double nextDemo = -1000.0;

	private double demoEnd = -1000.0;

	private double blink = -1000.0;

	private double nextBlink = 2.6;

	private double nextIdle = 6.0;

	private double start = -1000.0;

	private double duration = 1.0;

	private double cancel = -1000.0;

	private double bubbleStart = -1000.0;

	private double bubbleEnd = -1000.0;

	private double burst = -1000.0;

	private double bounce = -1000.0;

	private double mouseAt = -1000.0;

	private double click = -1000.0;

	private double changed = -1000.0;

	private double won = -1000.0;

	private double picked = -1000.0;

	private double lookX;

	private double lookY;

	private double wantX;

	private double wantY;

	private double mouseX;

	private double mouseY;

	private double mouseTargetX;

	private double mouseTargetY;

	private double asleepMix;

	private double mouseMix;

	private double focus;

	private double lastMotion = -1000.0;

	private double hoverAt = -1000.0;

	private bool nextRight;

	private bool asleep;

	private bool rightButton;

	private bool game;

	private bool paused;

	private bool lowMotion;

	private bool showCloud = true;

	private bool follow = true;

	private bool quiet;

	private Gesture gesture;

	private Hit hover = Hit.None;

	private FormattedText bubble;

	private string lineText;

	private static readonly Dictionary<int, KeyCap> keyboard = MakeKeyboard();

	private static readonly int[] leftZone = Zone(right: false);

	private static readonly int[] rightZone = Zone(right: true);

	private static readonly string[] edges = new string[3] { "5D8EAE", "AE557F", "8756A6" };

	private static readonly string[] keyShades = new string[3] { "A4DEFA/6DB6ED", "FFC1D0/EA86AF", "DFC8FF/B597E4" };

	private static readonly string[] keyFaces = new string[3] { "FFFFFF/D6F8FF", "FFFFFC/FFE0EF", "FFFEFF/F0E3FF" };

	private static readonly string[] keyInk = new string[3] { "245379", "863757", "593982" };

	private static readonly string[] glitters = new string[3] { "91F0FF", "FF9BC9", "C3A4FF" };

	internal bool ShowKeys
	{
		get
		{
			return showKeys;
		}
		set
		{
			showKeys = value;
			ClearKeys();
		}
	}

	internal int PopCount => pops.Count;

	public double Time { get; private set; }

	public bool Paused => paused;

	public bool Quiet
	{
		get
		{
			return quiet;
		}
		set
		{
			quiet = value;
			if (value)
			{
				Say(null);
			}
		}
	}

	public bool LowMotion
	{
		get
		{
			return lowMotion;
		}
		set
		{
			lowMotion = value;
			InvalidateVisual();
		}
	}

	public bool CloudEnabled
	{
		get
		{
			return showCloud;
		}
		set
		{
			showCloud = value;
			if (!value && gesture == Gesture.ChaseCloud)
				BreakGesture(Time);
			bounce = -1000.0;
			InvalidateVisual();
		}
	}

	internal bool FollowMouse
	{
		get
		{
			return follow;
		}
		set
		{
			follow = value;
			if (!value)
			{
				ResetMouse();
			}
		}
	}

	public bool Typing
	{
		get
		{
			if (!paused)
			{
				return Time - last < 1.15;
			}
			return false;
		}
	}

	public bool Asleep
	{
		get
		{
			if (!paused)
			{
				return Time - lastAction > 85.0;
			}
			return true;
		}
	}

	internal bool Playing => game;

	internal int Score => collected;

	internal int Theme => sceneIndex;

	private bool Acting
	{
		get
		{
			if (Time - start < duration)
			{
				if (!(cancel < start))
				{
					return Time - cancel < 0.26;
				}
				return true;
			}
			return false;
		}
	}

	private bool Mousing
	{
		get
		{
			if (Time - mouseAt < 1.12 && !Typing)
			{
				return !Asleep;
			}
			return false;
		}
	}

	public int Delay
	{
		get
		{
			if (paused && asleepMix > 0.99 && Time > bubbleEnd && !Acting)
			{
				if (!lowMotion)
				{
					return 135;
				}
				return 450;
			}
			if (ArcadeActive) return lowMotion ? 39 : 18;
			if (pops.Count > 0 || Typing || Mousing || Acting || Time - bounce < 1.3 || Time - blink < 0.22 || Time - changed < 0.6 || Time - picked < 0.65 || Time - won < 2.4 || Time - lastMotion < 0.32 || (Time < bubbleEnd && bubbleEnd - Time < 0.3) || Time - bubbleStart < 0.25 || (asleepMix > 0.01 && asleepMix < 0.99) || mouseMix > 0.01 || focus > 0.01)
			{
				if (!lowMotion)
				{
					return 18;
				}
				return 39;
			}
			if (!lowMotion)
			{
				if (!Asleep)
				{
					if (!game)
					{
						return 60;
					}
					return 43;
				}
				return 110;
			}
			return 145;
		}
	}

	internal static IEnumerable<KeyCap> Caps => keyboard.Values;

	internal void ClearKeys()
	{
		// A focus change clears visual key data, without breaking a typing streak.
		contacts.Clear();
		pops.Clear();
		left.Reset();
		right.Reset();
		nextPop = -1000.0;
		InvalidateVisual();
	}

	internal static bool HasKey(int code)
	{
		return keyboard.ContainsKey(code);
	}

	internal static BitmapSource Read(string key)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(key + ".png");
		if (stream == null)
		{
			throw new InvalidDataException(key);
		}
		BitmapFrame source = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0.0);
		formatConvertedBitmap.Freeze();
		return formatConvertedBitmap;
	}

	internal Scene()
	{
		base.Focusable = false;
		ShuffleIdles();
		RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
		deskArt = Art(PaintDesk);
		keyboardArt = Art(PaintKeyboard);
		monitorArt = Art(PaintMonitor);
		mouseArt = Art(PaintMouse);
		companion = Art(PaintBody);
		for (int j = 0; j < 3; j++)
		{
			int i = j;
			decals[j] = Art(delegate(DrawingContext d)
			{
				PaintDecal(d, i);
			});
			zMarks[j] = Art(delegate(DrawingContext d)
			{
				FormattedText formattedText = Label("z", 30 + 6 * i, Brushes.White);
				d.DrawGeometry(Brushes.White, Ink("6A4D84", 3.0), formattedText.BuildGeometry(default(Point)));
			});
		}
		for (int k = 0; k < 2; k++)
		{
			int side = k;
			cuffs[k] = Art(delegate(DrawingContext d)
			{
				PaintCuff(d, side);
			});
			for (int l = 0; l < 3; l++)
			{
				int bend = l;
				hands[k, l] = Art(delegate(DrawingContext d)
				{
					PaintHand(d, side, bend);
				});
			}
		}
	}

	private static DrawingGroup Art(Action<DrawingContext> paint)
	{
		DrawingGroup drawingGroup = new DrawingGroup();
		using (DrawingContext obj = drawingGroup.Open())
		{
			paint(obj);
		}
		drawingGroup.Freeze();
		return drawingGroup;
	}

	private static Geometry Path(string data)
	{
		if (!paths.TryGetValue(data, out var value))
		{
			value = Geometry.Parse(data);
			value.Freeze();
			paths.Add(data, value);
		}
		return value;
	}

	private static Color ColorOf(string hex)
	{
		return (Color)ColorConverter.ConvertFromString("#" + hex);
	}

	private static Brush B(string hex)
	{
		if (hex == null)
		{
			return null;
		}
		if (paints.TryGetValue(hex, out var value))
		{
			return value;
		}
		string[] array = hex.Split('/');
		if (array.Length == 1)
		{
			value = new SolidColorBrush(ColorOf(hex));
		}
		else
		{
			LinearGradientBrush linearGradientBrush = new LinearGradientBrush();
			linearGradientBrush.StartPoint = new Point(0.38, 0.0);
			linearGradientBrush.EndPoint = new Point(0.54, 1.0);
			LinearGradientBrush linearGradientBrush2 = linearGradientBrush;
			for (int i = 0; i < array.Length; i++)
			{
				linearGradientBrush2.GradientStops.Add(new GradientStop(ColorOf(array[i]), (double)i / ((double)array.Length - 1.0)));
			}
			value = linearGradientBrush2;
		}
		value.Freeze();
		paints.Add(hex, value);
		return value;
	}

	private static Pen Ink(string color, double thick = 1.0)
	{
		if (color == null)
		{
			return null;
		}
		string key = color + "@" + thick.ToString(CultureInfo.InvariantCulture);
		if (strokes.TryGetValue(key, out var value))
		{
			return value;
		}
		Pen pen = new Pen(B(color), thick);
		pen.StartLineCap = PenLineCap.Round;
		pen.EndLineCap = PenLineCap.Round;
		pen.LineJoin = PenLineJoin.Round;
		value = pen;
		value.Freeze();
		strokes.Add(key, value);
		return value;
	}

	private static FormattedText Label(string text, double size, Brush ink)
	{
		return new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, font, size, ink, 1.0);
	}

	private static void Shape(DrawingContext d, string data, string fill, string edge = null, double width = 1.0)
	{
		d.DrawGeometry(B(fill), Ink(edge, width), Path(data));
	}

	private static void Box(DrawingContext d, double x, double y, double w, double h, double rad, string fill, string edge = null, double thick = 1.0)
	{
		d.DrawRoundedRectangle(B(fill), Ink(edge, thick), new Rect(x, y, w, h), rad, rad);
	}

	private static void Dot(DrawingContext d, double x, double y, double rx, double ry, string fill, string edge = null, double thick = 1.0)
	{
		d.DrawEllipse(B(fill), Ink(edge, thick), new Point(x, y), rx, ry);
	}

	private static void Stamp(DrawingContext d, Geometry shape, Brush color, double x, double y, double size, double angle = 0.0)
	{
		if (!(size < 0.12))
		{
			Matrix matrix = new Matrix(size, 0.0, 0.0, size, 0.0, 0.0);
			if (angle != 0.0)
			{
				matrix.Rotate(angle);
			}
			matrix.Translate(x, y);
			d.PushTransform(new MatrixTransform(matrix));
			d.DrawGeometry(color, null, shape);
			d.Pop();
		}
	}

	private static void Picture(DrawingContext d, BitmapSource b, double x, double y)
	{
		d.DrawImage(b, new Rect(x, y, (double)b.PixelWidth * 0.5, (double)b.PixelHeight * 0.5));
	}

	private static void At(DrawingContext d, double x, double y, double rotation = 0.0)
	{
		Matrix identity = Matrix.Identity;
		if (rotation != 0.0)
		{
			identity.Rotate(rotation);
		}
		identity.Translate(x, y);
		d.PushTransform(new MatrixTransform(identity));
	}

	private static double Clamp(double x)
	{
		return Math.Min(1.0, Math.Max(0.0, x));
	}

	private static double Limit(double n, double extent)
	{
		return Math.Max(0.0 - extent, Math.Min(extent, n));
	}

	private static double Ease(double x)
	{
		x = Clamp(x);
		return x * x * (3.0 - 2.0 * x);
	}

	private static double Wave(double age, double length)
	{
		if (!(age < 0.0) && !(age >= length))
		{
			return Math.Sin(Math.PI * age / length);
		}
		return 0.0;
	}

	private static double Ramp(double t, double start, double end)
	{
		return Ease((t - start) / (end - start));
	}

	private static double Damp(double a, double b, double dt, double speed)
	{
		return b + (a - b) * Math.Exp((0.0 - dt) * speed);
	}

	private static Point Mix(Point a, Point b, double amount)
	{
		return a + (b - a) * amount;
	}

	private static Point Local(Point p, Matrix m)
	{
		m.Invert();
		return m.Transform(p);
	}

	private static double Distance(Point a, Point b)
	{
		return (a - b).Length;
	}

	private static bool Within(Point p, double x, double y, double rx, double ry)
	{
		double num = (p.X - x) / rx;
		double num2 = (p.Y - y) / ry;
		return num * num + num2 * num2 <= 1.0;
	}

	private static int[] Zone(bool right)
	{
		List<int> list = new List<int>();
		foreach (KeyCap value in keyboard.Values)
		{
			if (KeyPoint(value.Code).X >= 748.0 == right && value.Code >= 48 && value.Code <= 90)
			{
				list.Add(value.Code);
			}
		}
		return list.ToArray();
	}

	private static Dictionary<int, KeyCap> MakeKeyboard()
	{
		Dictionary<int, KeyCap> dictionary = new Dictionary<int, KeyCap>();
		AddRow(dictionary, 0, new int[17]
		{
			27, 112, 113, 114, 115, 116, 117, 118, 119, 120,
			121, 122, 123, 45, 46, 36, 35
		}, "Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Ins Del Home End", null);
		AddRow(dictionary, 1, new int[15]
		{
			192, 49, 50, 51, 52, 53, 54, 55, 56, 57,
			48, 189, 187, 8, 33
		}, "` 1 2 3 4 5 6 7 8 9 0 - = ⌫ Pg↑", new double[15]
		{
			1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0,
			1.0, 1.0, 1.0, 2.0, 1.0
		});
		AddRow(dictionary, 2, new int[15]
		{
			9, 81, 87, 69, 82, 84, 89, 85, 73, 79,
			80, 219, 221, 220, 34
		}, "Tab Q W E R T Y U I O P [ ] \\ Pg↓", new double[15]
		{
			1.5, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0,
			1.0, 1.0, 1.0, 1.5, 1.0
		});
		AddRow(dictionary, 3, new int[14]
		{
			20, 65, 83, 68, 70, 71, 72, 74, 75, 76,
			186, 222, 13, 44
		}, "Caps A S D F G H J K L ; ' ↵ Prt", new double[14]
		{
			1.75, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0,
			1.0, 1.0, 2.25, 1.0
		});
		AddRow(dictionary, 4, new int[14]
		{
			160, 90, 88, 67, 86, 66, 78, 77, 188, 190,
			191, 161, 38, 144
		}, "Shift Z X C V B N M , . / Shift ↑ Num", new double[14]
		{
			2.25, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0,
			1.0, 1.75, 1.0, 1.0
		});
		AddRow(dictionary, 5, new int[11]
		{
			162, 91, 164, 32, 165, 92, 93, 163, 37, 40,
			39
		}, "Ctrl Win Alt Space Alt Win ≡ Ctrl ← ↓ →", new double[11]
		{
			1.25, 1.25, 1.25, 5.25, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0,
			1.0
		});
		return dictionary;
	}

	private static void AddRow(Dictionary<int, KeyCap> board, int row, int[] codes, string legends, double[] weights)
	{
		string[] array = legends.Split(' ');
		double num = 0.0;
		double num2 = 0.0;
		double[] array2 = weights ?? new double[0];
		foreach (double num3 in array2)
		{
			num += num3;
		}
		if (weights == null)
		{
			num = codes.Length;
		}
		double height = ((row == 0) ? 18 : 22);
		double num4 = ((row == 0) ? 9 : (29 + 22 * (row - 1)));
		for (int j = 0; j < codes.Length; j++)
		{
			double num5 = 276.0 * ((weights == null) ? 1.0 : weights[j]) / num;
			string text = array[j];
			KeyCap keyCap = new KeyCap();
			keyCap.Code = codes[j];
			keyCap.Legend = text;
			keyCap.Center = new Point(276.0 - num2 - num5 * 0.5, 128.0 - num4);
			keyCap.Width = num5;
			keyCap.Height = height;
			KeyCap keyCap2 = keyCap;
			if (keyCap2.Code != 32)
			{
				FormattedText formattedText = Label(text, Math.Min(13.5, (num5 - 4.0) * 1.42 / (double)text.Length), Brushes.White);
				keyCap2.Mark = formattedText.BuildGeometry(new Point((0.0 - formattedText.Width) * 0.5, (0.0 - formattedText.Height) * 0.5));
				keyCap2.Mark.Freeze();
			}
			board.Add(keyCap2.Code, keyCap2);
			num2 += num5;
		}
	}

	internal static Point KeyCenter(int code)
	{
		return keyboard[code].Center;
	}

	internal static Point KeyPoint(int code)
	{
		return keyboardMatrix.Transform(KeyCenter(code));
	}

	internal static int KeyAt(Point local)
	{
		int result = -1;
		double num = double.MaxValue;
		foreach (KeyCap value in keyboard.Values)
		{
			double num2 = Math.Max(0.0, Math.Abs(local.X - value.Center.X) - value.Width * 0.5);
			double num3 = Math.Max(0.0, Math.Abs(local.Y - value.Center.Y) - value.Height * 0.5);
			if (num2 == 0.0 && num3 == 0.0)
			{
				return value.Code;
			}
			if (num2 * num2 + num3 * num3 < num)
			{
				num = num2 * num2 + num3 * num3;
				result = value.Code;
			}
		}
		return result;
	}

	public void Pause(bool state)
	{
		paused = state;
		ClearPace();
		ClearKeys();
		ResetMouse();
		streak = 0;
		last = (burst = (nextDemo = (demoEnd = (bounce = (won = (picked = (start = (bubbleEnd = -1000.0))))))));
		gesture = Gesture.Rest;
		game = false;
		collected = 0;
		hover = Hit.None;
		focus = 0.0;
		Wake();
	}

	public void Wake()
	{
		lastAction = Time;
		nextIdle = Time + 6.1 + random.NextDouble() * 2.7;
		nextBlink = Time + 1.8;
		InvalidateVisual();
	}

	private void BreakGesture(double now)
	{
		if (Acting && cancel < start)
		{
			cancel = now;
		}
	}

	public void Tap(double now)
	{
		if (!paused)
		{
			demoEnd = -1000.0;
			Strike(now, -1);
		}
	}

	internal void PlayKey(double now, int code, string glyph)
	{
		if (paused || !HasKey(code))
		{
			return;
		}
		demoEnd = -1000.0;
		Strike(now, code);
		if (showKeys && !string.IsNullOrEmpty(glyph))
		{
			HandTrack handTrack = ((KeyPoint(code).X >= 748.0) ? right : left);
			double at = (nextPop = handTrack.LastContact);
			if (pops.Count >= 8)
			{
				pops.RemoveAt(0);
			}
			pops.Add(new Pop(code, glyph, at, colorIndex));
			colorIndex = (colorIndex + 1) % 6;
		}
	}

	private void Strike(double now, int key)
	{
		if (paused)
		{
			return;
		}
		BreakGesture(now);
		if (game)
		{
			game = false;
			collected = 0;
			bubbleEnd = -1000.0;
		}
		double num = now - last;
		lastAction = now;
		nextIdle = now + 6.5;
		if (key >= 0 || !(num < 0.068))
		{
			streak = ((num > 0.36) ? 1 : Math.Min(14, streak + 1));
			if (key >= 0)
			{
				nextRight = KeyPoint(key).X >= 748.0;
			}
			HandTrack handTrack = (nextRight ? right : left);
			Point? origin = null;
			if (nextRight && mouseMix > 0.001)
			{
				Point point = MousePosition();
				origin = Mix(right.Tip(now, lowMotion), point + new Vector(-19.0, 6.0 + Wave(Time - click, 0.18) * 4.0), mouseMix);
				mouseMix = 0.0;
			}
			mouseAt = -1000.0;
			double num2 = ((key >= 0) ? Math.Max(now, nextPop + 0.025) : now);
			if ((gesture == Gesture.Sip || gesture == Gesture.Stretch) && cancel >= start && cancel > -1000.0)
			{
				num2 = Math.Max(num2, cancel + 0.28);
			}
			handTrack.Start(now, random, key, lowMotion, origin, num2);
			if (now < arcadePace.Until)
				RememberContact(key < 0 ? handTrack.Key : key, handTrack.LastContact);
			nextRight = !nextRight;
			last = now;
			if (streak >= 5 && now - burst > 1.45)
			{
				burst = now + 0.1;
			}
			InvalidateVisual();
		}
	}

	private void Play(Gesture next, double seconds)
	{
		gesture = next;
		start = Time;
		cancel = -1000.0;
		duration = seconds;
		if (next == Gesture.Sip || next == Gesture.Stretch || next == Gesture.Yawn || next == Gesture.Wave || next == Gesture.Cheer || RaisesHands(next))
		{
			demoEnd = (last = (burst = (mouseAt = -1000.0)));
			ClearKeys();
		}
		if (next == Gesture.Look && showCloud)
		{
			bounce = Time;
		}
		nextIdle = Time + seconds + 6.0 + random.NextDouble() * 3.6;
		InvalidateVisual();
	}

	private static double IdleDuration(Gesture kind)
	{
		return kind switch
		{
			Gesture.Yawn => 2.8,
			Gesture.Stretch => 2.55,
			Gesture.Sip => 3.1,
			Gesture.Hum => 2.4,
			Gesture.Daydream => 3.2,
			Gesture.Doze => 3.4,
			Gesture.Giggle => 1.9,
			Gesture.Snuggle => 2.8,
			Gesture.Wave => 2.2,
			Gesture.Munch => 2.5,
			Gesture.Pout => 2.3,
			Gesture.Shy => 2.6,
			Gesture.Sparkle => 2.3,
			Gesture.Cheer => 2.4,
			Gesture.Smirk => 2.6,
			Gesture.Listen => 2.65,
			Gesture.Glance => 3.2,
			Gesture.RubEye => 3.1,
			Gesture.Chuckle => 2.55,
			Gesture.ChaseCloud => 3.55,
			Gesture.HandHeart => 3,
			_ => 1.67,
		};
	}

	internal void Perform(Gesture kind, string line = null)
	{
		if (paused)
		{
			Say("先让我睡一会儿。");
			return;
		}
		Wake();
		Play(kind, IdleDuration(kind));
		if (!string.IsNullOrEmpty(line))
		{
			Say(line);
		}
	}

	private double Pose(Gesture kind)
	{
		if (gesture != kind || !Acting)
		{
			return 0.0;
		}
		double t = (Time - start) / duration;
		double num = Ramp(t, 0.0, 0.28) * (1.0 - Ramp(t, 0.68, 1.0));
		if (!(cancel < start))
		{
			return num * (1.0 - Ramp(Time - cancel, 0.0, 0.26));
		}
		return num;
	}

	public void Step(double now)
	{
		double dt = Math.Max(0.0, now - Time);
		Time = now;
		AdvancePace(now);
		for (int i = contacts.Count - 1; i >= 0; i--)
			if (!ArcadeActive || now - contacts[i].At >= 0.38) contacts.RemoveAt(i);
		left.Advance(now, lowMotion);
		right.Advance(now, lowMotion);
		for (int num = pops.Count - 1; num >= 0; num--)
		{
			if (now - pops[num].At >= 0.94)
			{
				pops.RemoveAt(num);
			}
		}
		if (now < demoEnd && now >= nextDemo)
		{
			Strike(now, -1);
			nextDemo = now + 0.095 + random.NextDouble() * 0.089;
		}
		if (!paused && !Asleep && !Acting && !Typing && !Mousing && !game && now >= nextIdle)
		{
			Gesture gesture = NextIdle();
			Play(gesture, IdleDuration(gesture));
		}
		if (Asleep && !asleep)
		{
			game = false;
			collected = 0;
			ResetMouse();
		}
		asleep = Asleep;
		if (now >= nextBlink && !asleep)
		{
			blink = now;
			nextBlink = now + ((random.Next(8) == 1) ? 0.31 : (2.35 + random.NextDouble() * 3.8));
		}
		asleepMix = Damp(asleepMix, asleep ? 1 : 0, dt, asleep ? 4.8 : 12.0);
		focus = Damp(focus, Typing ? 1 : 0, dt, Typing ? 22 : 6);
		mouseMix = Damp(mouseMix, Mousing ? 1 : 0, dt, Mousing ? 12 : 8);
		mouseX = Damp(mouseX, mouseTargetX, dt, 13.0);
		mouseY = Damp(mouseY, mouseTargetY, dt, 13.0);
		double num2 = ((Time - lastMotion < 2.0 && !asleep && !Typing) ? 1 : 0);
		lookX = Damp(lookX, wantX * num2, dt, 11.0);
		lookY = Damp(lookY, wantY * num2, dt, 11.0);
		InvalidateVisual();
	}

	private void ShuffleIdles()
	{
		for (int num = idleSet.Length - 1; num > 0; num--)
		{
			int num2 = random.Next(num + 1);
			Gesture gesture = idleSet[num];
			idleSet[num] = idleSet[num2];
			idleSet[num2] = gesture;
		}
	}

	internal void Pointer(double now, double x, double y, bool moved, bool primary, bool secondary)
	{
		if (paused || !follow)
		{
			return;
		}
		if (moved)
		{
			lastMotion = now;
			wantX = Limit(x, 1.0);
			wantY = Limit(y, 1.0);
			mouseTargetX = wantX * 15.0;
			mouseTargetY = wantY * 8.0;
		}
		if (!moved && !primary && !secondary)
		{
			return;
		}
		if (primary || secondary)
		{
			click = now;
			rightButton = secondary;
		}
		if (!game && !(now - last < 0.36) && (gesture != Gesture.Sip || !Acting))
		{
			lastAction = (mouseAt = now);
			nextIdle = now + 7.5;
			if (Acting && (gesture == Gesture.Stretch || gesture == Gesture.Yawn || gesture == Gesture.Wave || gesture == Gesture.Cheer || RaisesHands(gesture)))
			{
				BreakGesture(now);
			}
		}
	}

	private void ResetMouse()
	{
		mouseAt = (click = (lastMotion = -1000.0));
		wantX = (wantY = (mouseTargetX = (mouseTargetY = 0.0)));
		mouseMix = (mouseX = (mouseY = (lookX = (lookY = 0.0))));
	}

	public void Say(string message)
	{
		if (quiet || string.IsNullOrEmpty(message))
		{
			bubbleEnd = -1000.0;
			bubble = null;
			lineText = null;
			InvalidateVisual();
			return;
		}
		bubbleStart = Time;
		bubbleEnd = Time + 2.65;
		if (lineText != message)
		{
			lineText = message;
			bubble = Label(message, 28.0, B("51395F"));
			bubble.MaxTextWidth = 324.0;
			bubble.TextAlignment = TextAlignment.Center;
		}
		InvalidateVisual();
	}

	private void Reply(Hit hit, params string[] words)
	{
		Say(words[replies[(int)hit]]);
		replies[(int)hit] = (replies[(int)hit] + 1) % words.Length;
	}

	internal void Demo()
	{
		if (paused)
		{
			Say("先让我睡一会儿。");
			return;
		}
		Wake();
		demoEnd = Time + 2.68;
		nextDemo = Time + 0.16;
		Strike(Time, -1);
	}

	internal void StartGame()
	{
		if (paused)
		{
			Say("我还在打盹。");
			return;
		}
		Wake();
		game = !game;
		collected = 0;
		if (!game)
		{
			Say("星星先收好啦。");
			return;
		}
		last = (demoEnd = (won = (picked = (mouseAt = -1000.0))));
		BreakGesture(Time);
		left.Reset();
		right.Reset();
		Say("一起收集五颗星吧！");
	}

	internal void SelectTheme(int n)
	{
		sceneIndex = (n + decals.Length) % decals.Length;
		changed = Time;
		Wake();
		Say((new string[3] { "月亮陪我值夜班。", "换一张樱花贴纸。", "把海风带来了。" })[sceneIndex]);
	}

	internal void Stretch()
	{
		if (!paused)
		{
			Wake();
			Play(Gesture.Stretch, 2.52);
			Say("伸个懒腰吧。");
		}
	}

	internal void Hold(Hit hit)
	{
		if (paused)
		{
			Say("呼……再睡一会儿。");
			return;
		}
		Wake();
		switch (hit)
		{
		case Hit.Head:
		case Hit.Horn:
			Play(Gesture.Cuddle, 2.6);
			Say("再陪我一会儿嘛。");
			break;
		case Hit.Wing:
			Play(Gesture.Flutter, 2.95);
			Say("风够凉吗？");
			break;
		case Hit.Screen:
			StartGame();
			break;
		case Hit.Keys:
			Demo();
			break;
		default:
			React(hit);
			break;
		}
	}

	internal void KeyPress(Point point)
	{
		if (!paused)
		{
			demoEnd = -1000.0;
			int num = KeyAt(Local(ToWorld(point), keyboardMatrix));
			string glyph = Pulse.Legend(num, num, shift: false, upper: false);
			PlayKey(Time, num, glyph);
		}
	}

	public void React(Hit hit)
	{
		if (hit == Hit.None)
		{
			return;
		}
		if (paused)
		{
			Say("呼……再睡一会儿。");
			return;
		}
		Wake();
		switch (hit)
		{
		case Hit.Keys:
			Demo();
			break;
		case Hit.Head:
			Play(Gesture.Pet, 1.54);
			Reply(hit, "嗯，再摸一下。", "暖乎乎的。", "要蹭蹭吗？", "最喜欢这一下。");
			break;
		case Hit.Horn:
			Play(Gesture.Wink, 1.46);
			Reply(hit, "龙角有点痒！", "轻一点嘛。", "这里会发光哦。");
			break;
		case Hit.Wing:
			Play(Gesture.Flutter, 1.76);
			Reply(hit, "扇点小风给你。", "起飞前先热身。", "翅膀也醒啦。");
			break;
		case Hit.Cup:
			Play(Gesture.Sip, 3.16);
			Reply(hit, "你也喝一口吧。", "刚好是温的。", "给你留了半杯。");
			break;
		case Hit.Screen:
			if (game)
			{
				Say("差一点点。");
				break;
			}
			SelectTheme(sceneIndex + 1);
			Play(Gesture.Look, 1.35);
			break;
		case Hit.Star:
			if (game)
			{
				picked = Time;
				collected++;
				if (collected >= stars.Length)
				{
					game = false;
					won = Time;
					Play(Gesture.Celebrate, 2.25);
					Say("集齐啦，送你一场星雨！");
				}
			}
			break;
		case Hit.Cloud:
			if (!showCloud)
			{
				return;
			}
			bounce = Time;
			Play(Gesture.Bounce, 1.64);
			Reply(hit, "小云，转个圈！", "它碰到你的指尖了。", "云朵也想参加。");
			break;
		case Hit.Mouse:
			mouseAt = (click = Time);
			rightButton = false;
			mouseTargetX = ((mouseX > 0.0) ? (-11) : 11);
			mouseTargetY = -4.0;
			Reply(hit, "抓到光标啦！", "这边，我来点。", "哒，配合得真好。");
			break;
		case Hit.Body:
			Play(Gesture.Poke, 1.51);
			Reply(hit, "咦，谁戳我？", "我在呢。", "慢慢写，不着急。");
			break;
		}
		InvalidateVisual();
	}

	internal Point ToWorld(Point p)
	{
		return new Point(360.0 + p.X * 800.0 / Math.Max(1.0, base.ActualWidth), -44.0 + p.Y * 720.0 / Math.Max(1.0, base.ActualHeight));
	}

	private Point CloudPosition()
	{
		double num = Time - bounce;
		Point home = new Point(491.0 + (lowMotion ? 0.0 : (9.0 * Math.Cos(Time * 1.42) + 44.0 * Math.Sin(Math.PI * 2.0 * Clamp(num / 1.1)))), 153.0 + (lowMotion ? 0.0 : (10.0 * Math.Sin(Time * 2.33) - 57.0 * Wave(num, 1.1))));
		if (!lowMotion && showCloud && Pose(Gesture.ChaseCloud) > 0)
			home += CloudFlight(Clamp((Time - start) / duration)) * Pose(Gesture.ChaseCloud);
		if (showCloud && ArcadeActive && !lowMotion)
			home.Y -= 12 * CloudBeat();
		return home;
	}

	private Point MousePosition()
	{
		return pointerHome + new Vector(mouseX * mouseMix, mouseY * mouseMix);
	}

	private Point CupPosition()
	{
		double num = Ramp(Pose(Gesture.Sip), 0.29, 1.0);
		Point result = Mix(new Point(1024.0, 572.0), new Point(787.0, 343.0), num);
		result.Y -= Wave(num, 1.0) * 48.0;
		return result;
	}

	internal Point StarPosition()
	{
		Point result = stars[Math.Min(stars.Length - 1, collected)];
		if (!lowMotion)
		{
			result.Y += Math.Sin(Time * 2.2) * 5.0;
		}
		return result;
	}

	internal Hit Spot(Point p)
	{
		Point point = ToWorld(p);
		if (showCloud && Distance(point, CloudPosition()) < 60.0)
		{
			return Hit.Cloud;
		}
		Point point2 = CupPosition();
		if (Within(point, point2.X + 8.0, point2.Y, 60.0, 53.0))
		{
			return Hit.Cup;
		}
		Point point3 = MousePosition();
		Point a = Local(point, screenMatrix);
		if (a.X >= -12.0 && a.X <= 259.0 && a.Y >= -13.0 && a.Y <= 181.0)
		{
			if (!game || !(Distance(a, StarPosition()) <= 30.0))
			{
				return Hit.Screen;
			}
			return Hit.Star;
		}
		if (deck.Contains(Local(point, keyboardMatrix)))
		{
			return Hit.Keys;
		}
		if (Within(point, point3.X, point3.Y, 55.0, 36.0))
		{
			return Hit.Mouse;
		}
		if (Within(point, 650.0, 79.0, 42.0, 75.0) || Within(point, 866.0, 65.0, 38.0, 64.0))
		{
			return Hit.Horn;
		}
		if (Within(point, 1046.0, 333.0, 92.0, 77.0) || (point.X >= 1000.0 && point.Y >= 325.0 && point.Y < 528.0))
		{
			return Hit.Wing;
		}
		if (Within(point, 785.0, 210.0, 198.0, 159.0))
		{
			return Hit.Head;
		}
		if (Within(point, 798.0, 392.0, 216.0, 143.0))
		{
			return Hit.Body;
		}
		if (Within(point, 506.0, 496.0, 101.0, 73.0))
		{
			return Hit.Screen;
		}
		return Hit.None;
	}

	internal void Hover(Hit region)
	{
		if (hover != region)
		{
			hover = region;
			hoverAt = Time;
			InvalidateVisual();
		}
	}

	private static void PaintDesk(DrawingContext d)
	{
		Dot(d, 913.0, 638.0, 155.0, 18.0, "218D6E99");
		Shape(d, "M 381,502 Q 378,484 414,472 L 457,452 L 1095,561 Q 1139,570 1139,589 L 1139,603 Q 1137,617 1108,623 L 988,658 Q 963,666 926,660 L 419,563 Q 381,556 381,535 Z", "F5D5D4/D9B0BF/AD88A2", "604463", 2.8);
		Shape(d, "M 390,541 Q 400,551 433,557 L 922,650 Q 960,658 990,649 L 1104,618 Q 1126,612 1135,603", null, "FFF4E2", 2.4);
		Shape(d, "M 413,555 L 922,652 Q 963,661 997,651 L 1100,621", null, "CE9CAB", 1.2);
		Shape(d, "M 381,509 Q 378,487 415,470 L 454,453 Q 463,448 489,451 L 1094,557 Q 1182,574 1103,601 L 989,638 Q 960,648 919,640 L 415,543 Q 381,537 381,509 Z", "FFFEF1/FFF0DF/F8DEC8", "946982", 1.9);
		d.PushClip(Path("M 381,509 Q 378,487 415,470 L 454,453 Q 463,448 489,451 L 1094,557 Q 1182,574 1103,601 L 989,638 Q 960,648 919,640 L 415,543 Q 381,537 381,509 Z"));
		Shape(d, "M 377,509 Q 511,541 615,546 T 1030,620 L 934,661 L 401,560 Z", "60FFFAEE");
		Shape(d, "M 495,482 L 612,502 M 718,551 L 849,576 M 998,564 L 1074,578 M 645,593 L 754,615", null, "98EBC6BD");
		Shape(d, "M 786,593 L 918,547 Q 926,544 943,547 L 1081,572 Q 1116,579 1085,592 L 975,631 Q 960,636 945,634 L 793,607 Q 770,603 786,593 Z", "CFC3EF/DBC9F3/BAACDB", "90719E", 1.6);
		Shape(d, "M 809,597 L 923,553 Q 935,550 948,553 L 1075,578 Q 1092,581 1078,586 L 976,625 Q 964,629 950,627 L 811,602 Z", null, "EEEDFF", 1.6);
		Stamp(d, star, Brushes.White, 958.0, 610.0, 9.0);
		Stamp(d, star, B("FAE3FF"), 977.0, 601.0, 6.0);
		Stamp(d, star, B("FFFFE7"), 997.0, 616.0, 5.0);
		Shape(d, "M 382,507 Q 382,534 431,541 L 920,635 Q 958,643 989,633 L 1119,590", null, "DCFFF8E9", 3.0);
		d.Pop();
		Dot(d, 511.0, 530.0, 106.0, 18.0, "50846691");
		Dot(d, 1028.0, 607.0, 62.0, 13.0, "54856387");
		Dot(d, 1026.0, 604.0, 57.0, 12.0, "B58FAC", "875C83", 1.7);
		Dot(d, 1026.0, 601.0, 57.0, 12.0, "FFF6E7/EFC7D8", "FFF4E8", 1.8);
		Dot(d, 1026.0, 601.0, 48.0, 8.0, "E7BED3", "B689AB");
	}

	private static void PaintKeyboard(DrawingContext d)
	{
		d.PushTransform(new MatrixTransform(keyboardMatrix));
		Box(d, -7.0, 14.0, 297.0, 144.0, 18.0, "46846098");
		Box(d, -7.0, 1.0, 292.0, 153.0, 15.0, "DFBFDF/B79CC6/9875A4", "654568", 3.3);
		Box(d, -8.0, -9.0, 292.0, 147.0, 14.0, "F5E2F5/FFF6FB/E5CDEC", "7A527D", 2.8);
		Box(d, -4.0, -5.0, 284.0, 138.0, 11.0, "C3ABCE", "FFFCFF", 2.7);
		foreach (KeyCap value in keyboard.Values)
		{
			At(d, value.Center.X, value.Center.Y);
			PaintKey(d, value.Code, null);
			d.Pop();
		}
		Shape(d, "M 14,144 L 257,144", null, "FDF1FF", 2.1);
		d.Pop();
	}

	private static void PaintKey(DrawingContext d, int id, string shine)
	{
		KeyCap keyCap = keyboard[id];
		double num = keyCap.Width - 1.85;
		double num2 = keyCap.Height - 3.6;
		object obj;
		switch (id)
		{
		default:
			obj = ((num > 18.0 || (id >= 37 && id <= 40)) ? "E8E2FF/C2AFE3" : ((id % 4 == 0) ? "FBF3FF/E6D8FB" : "FFFFFC/F8EEFC"));
			break;
		case 32:
			obj = "D4FAFF/A9DAFB";
			break;
		case 8:
		case 13:
		case 27:
			obj = "FFD8E7/EBAAC6";
			break;
		}
		string text = (string)obj;
		Box(d, (0.0 - num) * 0.5, (0.0 - num2) * 0.5 + 1.75, num, num2, 3.6, "C39FCD/9674A4", "816398", 1.1);
		Box(d, (0.0 - num) * 0.5, (0.0 - num2) * 0.5 - 1.55, num, num2, 3.6, shine ?? text, "9C77AA", 0.98);
		Box(d, 1.3 - num * 0.5, (0.0 - num2) * 0.5 - 0.5, num - 2.6, num2 - 3.2, 2.9, null, "BCFFFFFF", 0.83);
		At(d, 0.0, -1.65, 180.0);
		if (id == 32)
		{
			Shape(d, "M -19,-1 L -19,2 L 19,2 L 19,-1", null, "8C73A0", 1.6);
		}
		else
		{
			d.DrawGeometry(B((shine == null) ? "795880" : "533663"), null, keyCap.Mark);
		}
		d.Pop();
	}

	private void LitKey(DrawingContext d, HandTrack track, bool r)
	{
		double num = track.Light(Time);
		double num2 = track.Force(Time);
		if (!(num < 0.001))
		{
			Point point = KeyCenter(track.Key);
			d.PushTransform(new TranslateTransform(0.0, num2 * 2.5));
			d.PushTransform(new MatrixTransform(keyboardMatrix));
			At(d, point.X, point.Y);
			d.PushOpacity(num);
			string tint = ArcadeActive ? Arcade.Tint(point.X / 292 - ArcadePhase, GoldColours) : null;
			Dot(d, 0.0, 0.0, 26.0, 31.0, tint == null ? (r ? "77FF8FAF" : "978DEEFF") : "D0" + tint);
			PaintKey(d, track.Key, tint == null ? (r ? "FFFDE7/FF94BB" : "FBFFFF/64DBF6") : "FFFFFF/" + tint);
			d.Pop();
			d.Pop();
			d.Pop();
			d.Pop();
		}
	}

	private static void PaintMouse(DrawingContext d)
	{
		Dot(d, 1.0, 10.0, 48.0, 16.0, "4D684C8E");
		Shape(d, "M -45,8 C -44,-3 -18,-23 11,-27 C 46,-31 65,-2 34,11 Q -6,28 -36,22 Q -49,20 -45,8 Z", "F8E6FA/C0ABDB/907DAD", "71527B", 2.0);
		Shape(d, "M -45,7 C -42,-6 -15,-28 15,-31 C 43,-33 60,-9 37,4 C 15,15 -33,27 -44,15 Z", "FFFCFF/FFF4F8/E3D8F8", "92749D", 1.6);
		Shape(d, "M -29,17 Q -21,0 6,-15 L 16,-19 M -5,-25 L 11,-15 L 26,-2", null, "BC9EC9", 1.4);
		Shape(d, "M -22,3 Q -11,-9 -6,-9 C 2,-10 1,-4 -2,-1 L -16,9 Q -26,10 -22,3 Z", "8B70A8/C0ACDD", "9375A4");
		Shape(d, "M -17,3 L -8,-4", null, "FFF6FE", 2.2);
		Stamp(d, star, B("E2ACD8"), 24.0, -15.0, 7.0);
		Shape(d, "M 17,14 Q 32,10 40,4", null, "AEECFF", 2.5);
	}

	private void DrawMouse(DrawingContext d)
	{
		Point point = MousePosition();
		double num = Wave(Time - click, 0.22);
		At(d, point.X, point.Y + num * 2.0);
		d.DrawDrawing(mouseArt);
		if (num > 0.0 || hover == Hit.Mouse)
		{
			d.PushOpacity((num > 0.0) ? num : 0.45);
			Shape(d, "M -31,17 Q -2,21 37,6", null, rightButton ? "FFAFE1" : "86F2FF", 3.4);
			d.Pop();
		}
		d.Pop();
	}

	private static void PaintMonitor(DrawingContext d)
	{
		Shape(d, "M 416,519 L 465,507 Q 472,505 485,507 L 568,525 Q 580,527 580,534 L 580,540 Q 580,546 565,549 L 515,560 Q 505,562 496,560 L 417,542 Q 411,540 411,532 L 411,525 Z", "F9F0FF/BCABCC/9E87AC", "674867", 2.2);
		Shape(d, "M 413,523 L 464,509 Q 474,506 485,509 L 572,527 Q 587,531 570,536 L 512,550 Q 504,552 496,550 L 416,533 Q 406,530 413,523 Z", "FFF9F1/DCCDE8", "AC86A4", 1.4);
		Shape(d, "M 426,528 L 500,544 Q 507,546 514,543 L 565,532", null, "FFFAF8", 2.5);
		Shape(d, "M 490,396 L 532,405 L 524,497 Q 522,513 544,525 Q 524,542 468,530 L 482,495 Z", "D4C6E3/947CA6", "725475", 2.2);
		Shape(d, "M 481,419 L 519,427 L 510,497 Q 510,519 529,531 Q 501,537 458,528 Q 470,524 474,498 Z", "AEA1C4/E9E1ED", "8E7093", 1.6);
		Shape(d, "M 482,464 L 479,502 Q 477,518 469,525", null, "FFF8EC", 3.1);
		Shape(d, "M 564,441 C 567,476 551,505 572,515 Q 585,520 620,520", null, "6C5378", 4.8);
		Shape(d, "M 564,441 Q 566,464 564,478", null, "F3D3E5", 1.4);
		d.PushTransform(new MatrixTransform(screenMatrix));
		Box(d, -2.0, -17.0, 263.0, 202.0, 13.0, "FFFBF3/E6D9EA/AF9ABC", "5B405E", 2.6);
		Box(d, -12.0, -11.0, 264.0, 201.0, 13.0, "FFF9F0/EEE2F1/D4BFDC", "775473", 2.5);
		Box(d, -8.0, -7.0, 256.0, 193.0, 11.0, null, "FFFCFA", 2.3);
		Box(d, 1.0, 2.0, 239.0, 174.0, 9.0, "F6EAF4/E3D3EC/D7C5DF", "B69AB7", 1.55);
		Shape(d, "M 8,12 Q 94,36 225,4 H 9 Q 4,4 4,10 Z", "67FFFFFC");
		Shape(d, "M 242,-6 Q 253,-5 254,4 L 254,175", null, "FFFFFF", 2.4);
		Box(d, 41.0, 51.0, 151.0, 94.0, 14.0, "CFB8DC/BEAACA", "AC8DB4", 1.55);
		Box(d, 39.0, 48.0, 151.0, 90.0, 14.0, "EDE1F0/D9C7E7", "B294B9", 1.55);
		Shape(d, "M 43,69 Q 43,52 56,52 L 172,52", null, "FFFAFE", 2.4);
		for (int i = 0; i < 18; i++)
		{
			Box(d, 65.0 + (double)i * 5.7, 58.0, 2.5, 10.0, 1.2, "AB8CAC");
		}
		for (int j = 0; j < 7; j++)
		{
			Box(d, 135 + j * 6, 123.0, 3.1, 9.0, 1.1, "A78FAE");
		}
		Box(d, 56.0, 90.0, 64.0, 47.0, 6.0, "A587AF/BEA2C3", "88668C", 1.8);
		Box(d, 65.0, 94.0, 48.0, 36.0, 4.0, "907492", "7B5D85", 1.2);
		Box(d, 129.0, 141.0, 51.0, 14.0, 4.0, "B296B9", "AD86AC", 1.1);
		Box(d, 137.0, 145.0, 16.0, 5.0, 1.0, "72557C");
		Box(d, 158.0, 145.0, 12.0, 5.0, 1.0, "72557C");
		Shape(d, "M 142,146 L 142,161 Q 143,178 151,181 L 151,191", null, "725378", 4.2);
		Shape(d, "M 72,104 L 107,104 L 100,190 L 58,190 Z", "A28BA9/CFBAD3", "745376", 2.0);
		Shape(d, "M 64,104 L 98,104 L 89,190 L 52,190 Z", "F7E9F4/CEBBD6", "9E7FA6", 1.5);
		Shape(d, "M 68,108 L 57,186", null, "FFF9F0", 2.5);
		Dot(d, 80.0, 119.0, 5.5, 5.5, "B6A0C6", "897399", 1.1);
		Shape(d, "M 78,119 L 82,119", null, "FFFAFF", 1.3);
		for (int k = 0; k < 3; k++)
		{
			Box(d, 14.0, 148 + k * 6, 28.0, 2.5, 1.2, "AE92AE");
		}
		Dot(d, 13.0, 15.0, 2.6, 2.6, "B7A1B8", "F8F2FD", 1.6);
		Dot(d, 229.0, 164.0, 2.6, 2.6, "B7A1B8", "F8F2FD", 1.6);
		Stamp(d, star, B("AA86B7"), 29.0, 53.0, 14.0, -8.0);
		Stamp(d, star, Brushes.White, 29.0, 53.0, 11.0, -8.0);
		Stamp(d, star, B("F7B5CA"), 36.0, 33.0, 6.0);
		Stamp(d, heart, Brushes.White, 210.0, 142.0, 15.0, -14.0);
		Stamp(d, heart, rose, 210.0, 142.0, 12.0, -14.0);
		d.Pop();
	}

	private static void PaintDecal(DrawingContext d, int n)
	{
		At(d, 191.0, 51.0, -13.0);
		switch (n)
		{
		case 0:
			Shape(d, "M 7,-26 C -16,-14 -5,17 23,7 C 14,35 -29,31 -27,0 Q -24,-26 7,-26 Z", "FFF3AD/FFC280", "FFFEFD", 4.7);
			Stamp(d, star, Brushes.White, 12.0, -9.0, 17.0, 5.0);
			Stamp(d, star, B("B594EC"), 12.0, -9.0, 13.0, 5.0);
			Stamp(d, star, Brushes.White, -36.0, -20.0, 8.0, 5.0);
			Stamp(d, star, gold, 29.0, -27.0, 7.0);
			break;
		case 1:
		{
			for (int i = 0; i < 5; i++)
			{
				d.PushTransform(new RotateTransform(72 * i));
				Shape(d, "M 0,0 Q -26,-19 -7,-32 L 0,-26 L 7,-32 Q 25,-18 0,0 Z", "FFB8D5/EB76A3", "FFFFFF", 3.2);
				d.Pop();
			}
			Dot(d, 0.0, 0.0, 8.0, 8.0, "FFE8AF", "FFF5F7", 2.0);
			Stamp(d, petal, rose, -34.0, 21.0, 9.0, 32.0);
			break;
		}
		default:
			Shape(d, "M -28,10 H 27 L 17,23 H -13 Z", "6A9AD0/4275B7", "FFFFFF", 3.0);
			Shape(d, "M -4,5 V -28 L -26,4 Z M 3,-23 L 23,5 H 3 Z", "F5FEFF/93DFE6", "FFFFFF", 3.0);
			Shape(d, "M -12,28 Q -3,24 4,28 T 32,27", null, "8ABBDE", 4.0);
			Stamp(d, star, Brushes.White, 25.0, -14.0, 8.0);
			break;
		}
		d.Pop();
	}

	private void Screen(DrawingContext d)
	{
		d.DrawDrawing(monitorArt);
		d.PushTransform(new MatrixTransform(screenMatrix));
		d.DrawDrawing(decals[sceneIndex]);
		if (ArcadeActive && !game) DrawCombo(d);
		double num = (lowMotion ? 0.0 : Time);
		if (!game)
		{
			if (!Asleep)
			{
				double num2 = Wave(Time - last, 0.34);
				Dot(d, 229.0, 164.0, 3.0 + num2 * 2.0, 3.0 + num2 * 2.0, "AEF5F5", "8E7CAA", 1.1);
				if (hover == Hit.Screen || Time - changed < 0.86)
				{
					Stamp(d, star, Brushes.White, 218.0, 84.0, 10.0 + 2.0 * Math.Cos(num * 8.0), 15.0);
				}
			}
		}
		else
		{
			Point point = StarPosition();
			Dot(d, point.X, point.Y, 26.0, 26.0, "B175558E", (hover == Hit.Star) ? "FFFFFC" : "FFF3C2", 2.7);
			Stamp(d, star, gold, point.X, point.Y, 23.0 + 2.0 * Math.Sin(num * 4.0));
			Stamp(d, star, Brushes.White, point.X, point.Y, 13.0);
			for (int i = 0; i < stars.Length; i++)
			{
				Stamp(d, star, B("9F83B1"), 38 + 23 * i, 20.0, 11.0);
				Stamp(d, star, (i < collected) ? gold : Brushes.White, 38 + 23 * i, 20.0, (i < collected) ? 9.0 : 6.3);
			}
			if (Time - picked < 0.55 && collected > 0 && !lowMotion)
			{
				double num3 = (Time - picked) / 0.55;
				Point point2 = Mix(stars[collected - 1], new Point(15 + collected * 23, 20.0), Ease(num3));
				Stamp(d, star, Brushes.White, point2.X, point2.Y, 15.0 - 5.0 * num3, num3 * 135.0);
			}
		}
		d.Pop();
	}

	private static void PaintBody(DrawingContext d)
	{
		Picture(d, body, 564.0, -6.0);
		Picture(d, sleeve, 650.0, 350.0);
		Shape(d, "M 699,416 Q 711,410 738,419 C 728,445 725,487 698,493 L 676,499 Q 686,472 699,416 Z", "CBB8DD/9585B4/7E699D", "755279", 1.4);
		Shape(d, "M 702,422 Q 673,438 673,490 Q 702,469 719,429 Q 717,463 714,475 Q 730,453 730,418 Z", "FFF6FE/E8E1F5/BBAACC", "826D94", 1.2);
		Shape(d, "M 681,478 Q 698,457 704,434 L 712,422 Q 700,459 681,478", "FDFAFF");
		Shape(d, "M 819,406 Q 832,401 846,413 L 870,468 Q 875,481 888,490 L 856,504 Q 829,495 810,466 L 812,433 Z", "AA94C1/766088/A990BC", "694973", 1.35);
		Shape(d, "M 819,405 C 798,414 826,443 807,459 Q 803,477 831,492 Q 819,465 837,433 L 852,420 Z", "FFF7FF/E9DEF4/CDB9DC", "886996", 1.3);
		Shape(d, "M 818,413 Q 825,433 813,458 L 813,473 Q 814,440 832,429 Z", "FFFDFE");
		Shape(d, "M 838,415 Q 858,408 871,421 L 885,474 Q 848,470 837,431 Z", "D5C6EA/FFFBFF/C4AFD8", "805F8E", 1.35);
		Shape(d, "M 841,426 Q 860,424 871,447 L 868,427 Z", "FBF6FF");
		Shape(d, "M 834,413 Q 823,390 806,404 L 799,400 Q 784,419 787,449 Q 789,458 809,453 L 819,414 Z", "FFF7F9/FCF3F9/DBCDEB");
		Shape(d, "M 807,403 Q 808,412 800,418 L 811,432 L 807,441 M 792,422 L 787,429", null, "CBADCB", 0.95);
	}

	private static void PaintCuff(DrawingContext d, int side)
	{
		Shape(d, "M -20,-9 Q -11,-5 0,-6 L 19,-10 L 21,1 Q 27,9 18,11 Q 16,16 10,13 Q 4,20 0,14 Q -8,18 -11,13 Q -19,17 -20,9 Q -27,6 -20,0 Z", "C4B5D8/FFFAFF/EDE3F9", "795E83", 1.6);
		Shape(d, "M -20,-8 Q 0,-1 20,-10 L 20,-1 Q 0,7 -20,1 Z", "D6C7EF/AC95CB", "89709D", 1.2);
		Shape(d, "M -17,1 L -15,9 M -4,5 L -6,11 M 8,4 L 8,9 M 16,2 L 18,7", null, "B6A4CA", 1.15);
		Shape(d, "M -15,-6 Q 1,-3 16,-8", null, "FFFAFF", 1.55);
		At(d, (side == 0) ? (-12) : 12, -3.0, 14.0);
		Shape(d, "M 0,0 Q -14,-12 -11,2 Q -9,8 0,1 Q 10,-10 10,0 Q 13,8 0,0 Z", "ECE1FE/A48DC7", "78538A", 1.2);
		Dot(d, 0.0, 0.0, 4.2, 4.2, "FFFBCB/E5AA61", "925D85", 1.2);
		Dot(d, -0.8, -1.2, 1.5, 1.5, "FFFFFE");
		Shape(d, "M 0,4 L 1,12", null, "906595", 1.3);
		Stamp(d, star, B("825E93"), 1.0, 13.0, 5.5);
		Stamp(d, star, gold, 1.0, 13.0, 4.0);
		d.Pop();
	}

	private static void PaintHand(DrawingContext d, int side, int bend)
	{
		if (side == 1)
		{
			d.PushTransform(new ScaleTransform(-1.0, 1.0));
		}
		string data = bend switch
		{
			2 => "M -21,-36 Q -34,-27 -32,-16 Q -34,-8 -27,-7 Q -24,-2 -17,-5 Q -10,-1 -6,-6 Q 3,-1 7,-7 L 9,-16 Q 18,-9 19,-19 Q 21,-24 6,-34 Z",
			1 => "M -21,-38 Q -23,-29 -29,-24 Q -36,-17 -33,-10 Q -31,-6 -27,-7 Q -24,-3 -20,-4 Q -15,1 -9,-4 Q -6,-4 -5,-5 Q -2,3 4,0 Q 9,-2 7,-16 Q 18,-9 19,-15 Q 20,-20 12,-25 L 5,-35 Z",
			_ => "M -21,-37 Q -23,-29 -28,-25 Q -37,-17 -32,-10 Q -30,-7 -27,-8 Q -24,-3 -19,-5 Q -14,-1 -9,-4 L -6,-7 Q -2,1 4,-1 Q 9,-4 6,-17 Q 15,-11 18,-16 Q 20,-20 12,-26 L 5,-36 Z",
		};
		Shape(d, data, "F6BDB8/FFE6D7/FFF1DC/FFD9C9", "714452", 1.68);
		d.PushClip(Path(data));
		Shape(d, "M -38,-12 Q -32,-9 -27,-13 Q -21,-6 -19,-11 Q -12,-5 -6,-11 Q -2,-3 10,-9 L 18,2 H -36 Z", "70F3A0A1");
		Shape(d, "M -27,-7 Q -28,-12 -24,-16 M -19,-4 Q -20,-9 -17,-13 M -6,-6 Q -9,-12 -7,-15 M 7,-17 L 5,-20", null, "A0676E", 1.38);
		Shape(d, "M -15,-19 Q -10,-23 -6,-21", null, "B6FFFAEC", 2.7);
		d.Pop();
		if (side == 1)
		{
			d.Pop();
		}
	}

	private static Point Offset(Point origin, double angle, double x, double y)
	{
		double num = angle * Math.PI / 180.0;
		return new Point(origin.X + x * Math.Cos(num) - y * Math.Sin(num), origin.Y + x * Math.Sin(num) + y * Math.Cos(num));
	}

	private static void ShoulderLace(DrawingContext d, Point shoulder, bool right, double tilt)
	{
		At(d, shoulder.X, shoulder.Y, tilt + (double)(right ? (-9) : 13));
		if (!right)
		{
			d.PushTransform(new ScaleTransform(-1.0, 1.0));
		}
		Shape(d, "M -25,11 Q -26,5 -21,0 Q -25,-7 -16,-10 Q -14,-18 -7,-15 Q -3,-22 4,-16 Q 11,-22 15,-15 Q 23,-15 21,-8 Q 29,-7 26,3 L 23,17 Q 13,5 5,7 Q -8,3 -25,11 Z", "FFFDFF/E6DDF6/C6B0D4", "724A72", 1.6);
		Shape(d, "M -23,4 Q -10,-10 2,-8 Q 15,-7 24,7", null, "FFFCFF", 3.0);
		Shape(d, "M -24,8 Q -13,-3 -1,-3 Q 13,-2 24,12", null, "AF87B8", 1.4);
		Shape(d, "M 13,11 Q 30,7 40,31 Q 28,24 24,26 L 31,41 Q 16,35 13,11 Z", "FAF2FF/D4C2E8", "87689A", 1.35);
		Dot(d, 19.0, 9.0, 10.0, 9.0, "FFF8FA/D4BCE8", "71527C", 1.2);
		Shape(d, "M 20,17 Q 11,16 12,9 C 13,1 24,2 25,9 Q 24,15 18,13 Q 13,9 18,7 Q 23,6 21,10 L 19,10", null, "9673A3", 1.4);
		if (!right)
		{
			d.Pop();
		}
		d.Pop();
	}

	private static Geometry Curve(Point a, Point c, Point b)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
		{
			streamGeometryContext.BeginFigure(a, isFilled: false, isClosed: false);
			streamGeometryContext.QuadraticBezierTo(c, b, isStroked: true, isSmoothJoin: false);
		}
		streamGeometry.Freeze();
		return streamGeometry;
	}

	private static Point Along(Point a, Point b, Point c, double t)
	{
		return Mix(Mix(a, b, t), Mix(b, c, t), t);
	}

	private static StreamGeometry Cloth(Point a, Point b, Point c)
	{
		StreamGeometry streamGeometry = new StreamGeometry();
		streamGeometry.FillRule = FillRule.Nonzero;
		StreamGeometry streamGeometry2 = streamGeometry;
		using (StreamGeometryContext streamGeometryContext = streamGeometry2.Open())
		{
			Point point = a;
			double num = 23.0;
			for (int i = 1; i <= 12; i++)
			{
				double num2 = (double)i / 12.0;
				double num3 = 23.0 - 4.5 * num2 + 2.5 * Math.Sin(num2 * Math.PI) - 2.0 * Ramp(num2, 0.68, 1.0);
				Point point2 = Along(a, b, c, num2);
				Vector vector = point2 - point;
				if (!(vector.Length < 0.05))
				{
					vector.Normalize();
					Vector vector2 = new Vector(vector.Y, 0.0 - vector.X);
					streamGeometryContext.BeginFigure(point + vector2 * num, isFilled: true, isClosed: true);
					streamGeometryContext.LineTo(point2 + vector2 * num3, isStroked: true, isSmoothJoin: false);
					streamGeometryContext.BezierTo(point2 + vector2 * num3 + vector * num3 * 1.333, point2 - vector2 * num3 + vector * num3 * 1.333, point2 - vector2 * num3, isStroked: true, isSmoothJoin: false);
					streamGeometryContext.LineTo(point - vector2 * num, isStroked: true, isSmoothJoin: false);
					streamGeometryContext.BezierTo(point - vector2 * num - vector * num * 1.333, point + vector2 * num - vector * num * 1.333, point + vector2 * num, isStroked: true, isSmoothJoin: false);
					point = point2;
					num = num3;
				}
			}
		}
		streamGeometry2.Freeze();
		return streamGeometry2;
	}

	private void Limb(DrawingContext d, int side, Point tip, double angle, double pressure, double lift, bool holding, Matrix bodyPose, double tilt, double heartPose)
	{
		bool flag = side != 0;
		int num = (flag ? 1 : (-1));
		Point point = bodyPose.Transform(flag ? new Point(853.0, 416.0) : new Point(716.0, 417.0));
		Point point2 = Offset(tip, angle, flag ? 7 : (-7), -33.0);
		double num2 = Limit((point2.X - point.X) * 0.09, 14.0);
		Point point3 = point + new Vector((double)(num * 14) + num2, 82.0 + lift * 7.0);
		StreamGeometry streamGeometry = Cloth(point, point3, point2);
		d.DrawGeometry(null, Ink("674669", 3.6), streamGeometry);
		d.DrawGeometry(B("DED1EB/EBE5FA/B39BCD"), null, streamGeometry);
		d.PushClip(streamGeometry);
		Vector vector = new Vector(-num * 6, -5.0);
		d.DrawGeometry(null, Ink("FFF9FF/FCF8FF/EAE1F6", 31.0), Curve(point + vector, point3 + vector, point2 + vector));
		d.DrawGeometry(null, Ink("80FFFFFF", 7.0), Curve(point + vector, point3 + vector, point2 + vector));
		Geometry geometry = Curve(point + new Vector(num * 12, 4.0), point3 + new Vector(num * 13, 6.0), point2 + new Vector(num * 9, 1.0));
		d.DrawGeometry(null, Ink("979D84AE", 1.4), geometry);
		Point point4 = Along(point, point3, point2, 0.53);
		Vector vector2 = point2 - point;
		double rotation = Math.Atan2(vector2.Y, vector2.X) * 180.0 / Math.PI - 90.0;
		At(d, point4.X, point4.Y, rotation);
		if (!flag)
		{
			d.PushTransform(new ScaleTransform(-1.0, 1.0));
		}
		Shape(d, "M -23,-22 Q -15,-7 6,-3 Q -11,-3 -17,-8 L -10,-2 L -22,-6 Z", "55AC8BBF");
		Shape(d, "M -22,-6 Q -12,0 0,2 Q -13,2 -20,0 Z", "98FFFFFF");
		Shape(d, "M 24,-20 Q 22,-11 8,7 Q 17,3 19,-5 L 17,8 L 24,3 Z", "5F937AA4");
		Shape(d, "M 19,-3 Q 18,3 12,8 M -19,-18 Q -13,-8 -5,-7", null, "78AA86B1", 0.95);
		if (!flag)
		{
			d.Pop();
		}
		d.Pop();
		d.Pop();
		ShoulderLace(d, point, flag, tilt);
		int bend = holding ? 2 : pressure > 0.34 ? 1 : 0;
		DrawHand(d, tip, angle, side, bend, lift, tilt, heartPose);
		At(d, point2.X, point2.Y, angle * 0.89 + (double)(flag ? 4 : (-4)));
		d.DrawDrawing(cuffs[side]);
		d.Pop();
	}

	private void Cloud(DrawingContext d)
	{
		if (!showCloud)
		{
			return;
		}
		Point point = CloudPosition();
		double num = Clamp((Time - bounce) / 1.1);
		double num2 = (lowMotion ? 0.0 : Time);
		double num3 = ((hover == Hit.Cloud) ? 1 : 0);
		At(d, point.X, point.Y, lowMotion ? 0.0 : (-7.0 + Math.Sin(num2 * 1.44) * 8.0 + 360.0 * Ease(num)));
		double num4 = 55.0 + 4.0 * num3 + 5.0 * Wave(Time - bounce, 0.7);
		if (ArcadeActive) CloudAura(d, num4);
		d.DrawImage(cloud, new Rect(0.0 - num4, (0.0 - num4) * 0.93, num4 * 2.0, num4 * 1.86));
		if (GoldMix > 0) CloudEyes(d, num4);
		if (ArcadeActive) CloudHeadphones(d, num4);
		if (num < 1.0)
		{
			Shape(d, "M -8,8 Q 2,21 13,7", null, "473C75", 3.5);
		}
		d.Pop();
		if (ArcadeActive)
			CloudPixels(d, point);
		else
		{
			Stamp(d, star, ice, point.X - 52.0, point.Y + 26.0, 8.0 + Math.Sin(num2 * 2.0) * 2.0, -6.0);
			Stamp(d, star, gold, point.X + 44.0, point.Y - 39.0, 10.0 + Math.Cos(num2 * 3.0) * 3.0, 12.0);
		}
		if (num < 1.0 && !lowMotion)
		{
			for (int i = 0; i < 5; i++)
			{
				double num5 = Math.PI * 2.0 * ((double)i * 0.2 + num * 0.33);
				Stamp(d, star, (i % 2 == 0) ? rose : gold, point.X + 72.0 * Math.Cos(num5), point.Y + 54.0 * Math.Sin(num5), 12.0 * Wave(num, 1.0), num5 * 25.0);
			}
		}
	}

	private void DrawCup(DrawingContext d, Point pos, double sip)
	{
		At(d, pos.X, pos.Y, -8.0 * sip);
		double num = 1.0 - sip * 0.26;
		d.PushTransform(new ScaleTransform(num, num));
		Picture(d, cup, -68.0, -62.0);
		Dot(d, 2.0, -33.0, 36.0, 6.0, "CE9872/AE6A60", "FFF3DA");
		Shape(d, "M -9,-34 Q -7,-39 0,-35 Q 10,-39 12,-34 Q 8,-32 0,-31 Q -6,-31 -9,-34 Z", "FFEFD0");
		if (!lowMotion && sip < 0.1 && !paused)
		{
			for (int i = 0; i < 3; i++)
			{
				double num2 = (Time * 0.45 + (double)i * 0.33) % 1.0;
				d.PushOpacity(0.65 * Wave(num2, 1.0));
				At(d, -18 + 17 * i, -40.0 - num2 * 35.0);
				Shape(d, "M 0,0 Q -6,-7 0,-13 Q 5,-19 0,-25", null, "F7F1FF", 3.3);
				d.Pop();
				d.Pop();
			}
		}
		d.Pop();
		d.Pop();
	}

	protected override void OnRender(DrawingContext d)
	{
		base.OnRender(d);
		if (!(base.ActualWidth <= 0.0) && !(base.ActualHeight <= 0.0))
		{
			d.PushTransform(new ScaleTransform(base.ActualWidth / 800.0, base.ActualHeight / 720.0));
			d.PushTransform(new TranslateTransform(-360.0, 44.0));
			double num = (lowMotion ? 0.0 : Time);
			double num2 = Time - start;
			double num3 = ((!lowMotion) ? 1 : 0);
			double num4 = Math.Max(Pose(Gesture.Pet), Pose(Gesture.Cuddle));
			double t = Pose(Gesture.Sip);
			double num5 = Ramp(t, 0.29, 1.0);
			double num6 = Pose(Gesture.Stretch);
			double num7 = Pose(Gesture.Flutter);
			double num8 = Math.Max(Pose(Gesture.Poke), Pose(Gesture.Bounce));
			double num9 = Math.Max(Pose(Gesture.Celebrate), Pose(Gesture.Bounce));
			double num10 = Pose(Gesture.Nod);
			double num11 = Pose(Gesture.Look);
			double num12 = Pose(Gesture.Purr);
			double num13 = Pose(Gesture.Yawn);
			double num14 = asleepMix;
			double pHum = Pose(Gesture.Hum);
			double pDaydream = Pose(Gesture.Daydream);
			double pDoze = Pose(Gesture.Doze);
			double pGiggle = Pose(Gesture.Giggle);
			double pSnuggle = Pose(Gesture.Snuggle);
			double pWave = Pose(Gesture.Wave);
			double pMunch = Pose(Gesture.Munch);
			double pPout = Pose(Gesture.Pout);
			double pShy = Pose(Gesture.Shy);
			double pSparkle = Pose(Gesture.Sparkle);
			double pCheer = Pose(Gesture.Cheer);
			double pSmirk = Pose(Gesture.Smirk);
			double num15 = num3 * (2.65 * lookX + 4.8 * num4 * Math.Sin(num2 * 5.0) - 4.3 * num11 + 2.3 * num8 + 6.0 * num12 - 3.2 * Pose(Gesture.Wink) - 2.7 * focus - 3.8 * num14 + 3.2 * pHum * Math.Sin(num2 * 4.2) + 4.6 * pDaydream * Math.Sin(num2 * 1.5) - 4.2 * pDoze * (0.55 + 0.45 * Math.Sin(num2 * 1.6)) + 2.2 * pGiggle * Math.Sin(num2 * 15.0) + 5.2 * pSnuggle * Math.Sin(num2 * 3.1) - 2.4 * pWave * Math.Sin(num2 * 3.4) + 1.5 * pMunch * Math.Sin(num2 * 8.0) - 2.6 * pPout * Math.Sin(num2 * 2.2) + 3.6 * pShy * Math.Sin(num2 * 2.7) + 1.8 * pSparkle * Math.Sin(num2 * 5.5) + 2.0 * pCheer * Math.Sin(num2 * 6.0) + 2.6 * pSmirk);
			double offsetY = num3 * (Math.Sin(num * ((num14 > 0.5) ? 1.2 : 1.73)) * 2.2 + 4.0 * lookY + 6.0 * num4 - 13.0 * num6 - 7.0 * num5 + 3.5 * focus + 6.0 * num10 * Math.Sin(num2 * 8.0) - 8.0 * num8 - 4.0 * num9 * Math.Cos(num2 * 13.0) + 9.0 * num14 + 4.0 * num13 - 1.8 * pHum * Math.Abs(Math.Sin(num2 * 4.2)) + 2.4 * pDaydream * Math.Sin(num * 1.2) + 7.5 * pDoze * (0.55 + 0.45 * Math.Sin(num2 * 1.6)) - 2.8 * pGiggle * Math.Abs(Math.Sin(num2 * 15.0)) + 2.2 * pSnuggle * Math.Sin(num2 * 3.1 + 0.8) - 3.0 * pWave - 1.6 * pMunch * Math.Abs(Math.Sin(num2 * 17.0)) + 1.4 * pPout + 1.8 * pShy + 1.4 * pShy * Math.Sin(num2 * 2.7) - 3.4 * pSparkle * Math.Abs(Math.Sin(num2 * 5.5)) - 8.0 * pCheer * Math.Abs(Math.Sin(num2 * 7.5)) + 0.9 * pSmirk);
			IdleMotion motion = Motion();
			num15 += motion.Tilt;
			offsetY += motion.Vertical;
			Cloud(d);
			Matrix identity = Matrix.Identity;
			identity.RotateAt(num15, 785.0, 394.0);
			identity.Translate((lookX * 3.0 - focus * 3.0) * num3 + motion.Lean, offsetY);
			d.PushTransform(new MatrixTransform(identity));
			double angle = num3 * (2.4 * Math.Sin(num * 2.25) + num7 * 15.0 * Math.Sin(num2 * 16.0) - 11.0 * num6 + 4.0 * num14 - 5.0 * num9 + pCheer * 12.0 * Math.Sin(num2 * 14.0) + pHum * 5.0 * Math.Sin(num2 * 5.0) + pSparkle * 6.0 * Math.Sin(num2 * 7.0) + pSnuggle * 5.0 * Math.Sin(num2 * 4.0));
			d.PushTransform(new RotateTransform(angle + motion.Wing, 975.0, 329.0));
			Picture(d, wing, 965.0, 282.0);
			d.Pop();
			d.DrawDrawing(companion);
			Expression(d, num4, Ramp(num5, 0.65, 0.94), num8, num6, num9, motion);
			if (ArcadeActive && GoldMix < 1) DrawGlasses(d);
			d.Pop();
			d.DrawDrawing(deskArt);
			d.DrawDrawing(keyboardArt);
			if (ArcadeActive) DrawChargedBoard(d);
			LitKey(d, left, r: false);
			LitKey(d, right, r: true);
			DrawMouse(d);
			Point pos = CupPosition();
			Point point = MousePosition();
			Point a = left.Tip(Time, lowMotion);
			Point a2 = right.Tip(Time, lowMotion);
			double num16 = (Typing ? 0.0 : (num3 * (1.0 - focus) * Math.Sin(Time * 1.7)));
			a.Y += num16 * 2.5 + (Typing ? 0.0 : (num14 * 10.0));
			a2.Y += num16 * 2.0 + (Typing ? 0.0 : (num14 * 10.0));
			a2 = Mix(a2, new Point(point.X - 19.0, point.Y + 6.0 + Wave(Time - click, 0.18) * 4.0), mouseMix);
			double num17 = num6 * (0.65 + num3 * 0.35);
			a = Mix(a, new Point(669.0, 360.0), num17);
			a2 = Mix(a2, new Point(888.0, 361.0), num17);
			double num18 = Ramp(t, 0.0, 0.286);
			double num19 = Ramp(num5, 0.42, 0.94);
			if (num18 > 0.001)
			{
				Point b = new Point(pos.X - 17.0, pos.Y + 14.0);
				Point b2 = new Point(pos.X - 30.0 + 55.0 * num19, pos.Y + 12.0);
				a = Mix(a, b, num19);
				a2 = Mix(a2, b2, num18);
				a2.Y -= 18.0 * Wave(num18, 1.0);
			}
			if (!lowMotion && !Typing)
			{
				a.Y -= num9 * (20.0 + 12.0 * Math.Sin(num2 * 11.0));
				a2.Y -= num9 * (20.0 - 12.0 * Math.Sin(num2 * 11.0));
				a.Y -= num7 * 8.0;
				a2.Y -= num7 * 8.0;
				a.Y -= pCheer * (5.0 + 4.0 * Math.Sin(num2 * 12.0));
				a2.Y -= pCheer * (5.0 + 4.0 * Math.Sin(num2 * 12.0 + 1.0));
			}
			if (pWave > 0.001)
			{
				Point waveTarget = new Point(930.0 + 18.0 * Math.Sin(num2 * 11.0), 346.0 + 5.0 * Math.Sin(num2 * 11.0 + 0.6));
				a2 = Mix(a2, waveTarget, pWave);
			}
			if (pCheer > 0.001)
			{
				Point cheerL = new Point(668.0 + 7.0 * Math.Sin(num2 * 12.0), 350.0 + 5.0 * Math.Sin(num2 * 12.0));
				Point cheerR = new Point(890.0 - 7.0 * Math.Sin(num2 * 12.0), 347.0 + 5.0 * Math.Sin(num2 * 12.0 + 1.0));
				a = Mix(a, cheerL, pCheer);
				a2 = Mix(a2, cheerR, pCheer);
			}
			if (motion.LeftLift > 0)
				a = Mix(a, identity.Transform(motion.LeftHand), motion.LeftLift);
			if (motion.RightLift > 0)
				a2 = Mix(a2, identity.Transform(motion.RightHand), motion.RightLift);
			double pressure = left.Force(Time);
			double pressure2 = right.Force(Time);
			if (num5 < 0.1 && pWave < 0.1 && pCheer < 0.1 && Math.Max(motion.LeftLift, motion.RightLift) < 0.1)
			{
				Dot(d, a.X - 9.0, Math.Max(525.0, a.Y + 5.0), 26.0, 5.0, "30784D79");
				Dot(d, a2.X + 9.0, Math.Max(538.0, a2.Y + 5.0), 26.0, 5.0, "30784D79");
			}
			double num20 = Limit((690.0 - a.X) * 0.31, 24.0) + 7.0;
			double num21 = Limit((820.0 - a2.X) * 0.33, 30.0) - 6.0;
			num20 += (131.0 - num20) * num17;
			num21 += (-131.0 - num21) * num17;
			num20 += (-105.0 - num20) * num19;
			num21 += (-46.0 + 151.0 * num19 - num21) * num18;
			num21 += ((-124.0 + 9.0 * Math.Sin(num2 * 11.0)) - num21) * pWave;
			num20 += (131.0 - num20) * pCheer;
			num21 += (-131.0 - num21) * pCheer;
			double liftL = Math.Max(Math.Max(num17, num5), pCheer);
			double liftR = Math.Max(Math.Max(Math.Max(num17, num5), pWave), pCheer);
			num20 += (motion.LeftAngle + num15 - num20) * motion.LeftLift;
			num21 += (motion.RightAngle + num15 - num21) * motion.RightLift;
			Limb(d, 0, a, num20, pressure, Math.Max(liftL, motion.LeftLift), num19 > 0.6, identity, num15, motion.Heart);
			Limb(d, 1, a2, num21, pressure2, Math.Max(liftR, motion.RightLift), num18 > 0.6, identity, num15, motion.Heart);
			IdleDetails(d, motion, identity);
			if (ArcadeActive && !lowMotion) DrawImpacts(d);
			Screen(d);
			DrawCup(d, pos, num5);
			ExtraEffects(d);
			Effects(d, num14, num4, num7, num9);
			if (showKeys && pops.Count > 0)
			{
				DrawPops(d);
			}
			d.Pop();
			d.Pop();
		}
	}

	private void DrawPops(DrawingContext d)
	{
		int count = pops.Count;
		for (int i = 0; i < count; i++)
		{
			Pop pop = pops[i];
			double num = Time - pop.At;
			if (num < 0.0 || num >= 0.94)
			{
				continue;
			}
			double num2 = 0.0;
			for (int j = i + 1; j < count; j++)
			{
				double num3 = (lowMotion ? ((double)((Time >= pops[j].At) ? 1 : 0)) : Ramp(Time - pops[j].At, -0.028, 0.064));
				num2 += (pops[j].Width + 16.0) * num3;
			}
			double num4 = Ramp(num, 0.015, 0.097) * (1.0 - Ramp(num, 0.66, 0.94)) * (1.0 - Ramp(num2, 286.0, 359.0));
			if (num4 <= 0.002)
			{
				continue;
			}
			Point point = KeyPoint(pop.Code);
			double num5 = (lowMotion ? 1.0 : (1.0 - Math.Pow(1.0 - Clamp(num / 0.208), 3.0)));
			double num6 = (lowMotion ? 0.0 : Math.Sin(Clamp(num / 0.265) * Math.PI));
			double num7 = 1008.0 - num2 - pop.Width * 0.5;
			double num8 = num7 + (lowMotion ? 0.0 : (Limit(point.X - num7, 34.0) * (1.0 - Ramp(num, 0.0, 0.088))));
			double num9 = point.Y - 9.0 + (475.0 - point.Y) * num5 - 11.0 * num6 - (lowMotion ? 0.0 : (16.0 * Ramp(num, 0.45, 0.94)));
			double num10 = (lowMotion ? 1.0 : (0.32 + 0.68 * num5 + 0.112 * num6 - 0.04 * Wave(num - 0.225, 0.13)));
			int color = pop.Color;
			d.PushOpacity(num4);
			if (ArcadeActive && !lowMotion)
			{
				num9 -= 9 * num6;
				num10 += 0.10 * num6;
			}
			else if (!lowMotion && num < 0.24)
			{
				double num11 = num / 0.24;
				d.PushOpacity(0.85 * (1.0 - num11));
				Dot(d, point.X, point.Y, 12.0 + 24.0 * num11, 4.0 + 10.0 * num11, null, glitters[color], 3.5);
				d.Pop();
				for (int k = 1; k <= 3; k++)
				{
					double num12 = Ramp(num11, (double)(k - 1) * 0.09, 1.0);
					double x = point.X + (num8 - point.X) * num12 + (double)((k - 2) * 14);
					double y = point.Y + (num9 - point.Y) * num12 - 12.0 * Math.Sin(num12 * Math.PI);
					Stamp(d, star, B(glitters[color]), x, y, 10.0 * Wave(num11, 1.0), 24 * k);
					Stamp(d, star, Brushes.White, x, y, 5.0 * Wave(num11, 1.0), 24 * k);
				}
			}
			At(d, num8, num9, lowMotion ? 0.0 : ((double)((color - 1) * 7) * num6));
			d.PushTransform(new ScaleTransform(num10, num10));
			if (ArcadeActive)
			{
				DrawChargedPop(d, pop, num, lowMotion);
			}
			else
			{
				double width = pop.Width;
				Box(d, (0.0 - width) / 2.0 + 1.0, -23.0, width, 58.0, 14.0, "40785189");
				Box(d, (0.0 - width) / 2.0, -27.0, width, 57.0, 14.0, keyShades[color], edges[color], 2.4);
				Box(d, (0.0 - width) / 2.0, -30.0, width, 53.0, 13.0, keyFaces[color], edges[color], 2.2);
				Box(d, 3.0 - width / 2.0, -27.0, width - 6.0, 47.0, 10.5, null, "EDFFFFFF", 2.1);
				At(d, 0.0, -3.0);
				d.DrawGeometry(B(keyInk[color]), null, pop.Glyph);
				d.Pop();
				if (!lowMotion && num < 0.5)
				{
					double num13 = Wave(num, 0.5);
					Stamp(d, star, Brushes.White, (0.0 - width) * 0.5 + 6.0, -22.0, 9.0 * num13);
					Stamp(d, star, gold, width * 0.5 + 3.0, -26.0, 12.0 * num13, 12.0);
					Stamp(d, star, Brushes.White, width * 0.5 + 3.0, -26.0, 6.0 * num13, 12.0);
				}
			}
			d.Pop();
			d.Pop();
			d.Pop();
		}
	}

	private void ExtraEffects(DrawingContext d)
	{
		double pHum = Pose(Gesture.Hum);
		double pDaydream = Pose(Gesture.Daydream);
		double pDoze = Pose(Gesture.Doze);
		double pGiggle = Pose(Gesture.Giggle);
		double pSnuggle = Pose(Gesture.Snuggle);
		double pWave = Pose(Gesture.Wave);
		double pMunch = Pose(Gesture.Munch);
		double pPout = Pose(Gesture.Pout);
		double pShy = Pose(Gesture.Shy);
		double pSparkle = Pose(Gesture.Sparkle);
		double pCheer = Pose(Gesture.Cheer);
		double pSmirk = Pose(Gesture.Smirk);
		double anim = lowMotion ? 0.0 : (Time - start);
		double wob = lowMotion ? 0.0 : Time;
		if (pHum > 0.02)
		{
			string[] notes = new string[3] { "♪", "♫", "♪" };
			for (int i = 0; i < 3; i++)
			{
				double u = ((lowMotion ? (0.25 + (double)i * 0.2) : ((Time - start) * 0.5 + (double)i * 0.3)) % 1.0);
				double x = 968.0 + (double)i * 21.0 + 7.0 * Math.Sin(u * 6.5 + (double)i);
				double y = 252.0 - u * 72.0 + (double)i * 3.0;
				d.PushOpacity(pHum * (0.75 + 0.25 * Wave(u, 1.0)));
				d.DrawText(Label(notes[i], 25.0 + (double)i * 3.0, B((i % 2 == 0) ? "7C56AD" : "D45F8C")), new Point(x, y));
				d.Pop();
			}
		}
		if (pDaydream > 0.02)
		{
			double bx = 944.0 + 4.0 * Math.Sin(wob * 1.7);
			double by = 130.0 + 3.0 * Math.Sin(wob * 2.1);
			d.PushOpacity(pDaydream);
			Dot(d, 899.0, 169.0, 4.0, 4.0, "F6F1FF", "A28BBC", 1.5);
			Dot(d, 889.0, 181.0, 2.6, 2.6, "F6F1FF", "A28BBC", 1.3);
			Dot(d, bx, by, 44.0, 29.0, "FBF6FF/F2F6FF", "A28BBC", 1.8);
			d.Pop();
			Stamp(d, star, gold, bx - 12.0, by - 2.0, 11.0 * (0.8 + 0.2 * Math.Sin(anim * 4.0)), 14.0 * Math.Sin(anim * 1.3));
			Stamp(d, star, ice, bx + 14.0, by + 5.0, 7.0 * pDaydream, -18.0 + 16.0 * Math.Sin(anim * 1.6));
			Stamp(d, star, rose, bx + 2.0, by - 11.0, 5.5 * pDaydream, 12.0 * Math.Sin(anim * 1.9));
			d.PushOpacity(pDaydream * 0.7);
			Dot(d, bx + 2.0, by + 5.0, 19.0, 7.0, "55D8C8FF");
			d.Pop();
		}
		if (pDoze > 0.05)
		{
			for (int j = 0; j < 3; j++)
			{
				double u = ((lowMotion ? (0.3 + (double)j * 0.15) : ((Time - start) * 0.34 + (double)j * 0.33)) % 1.0);
				d.PushOpacity(pDoze * (0.35 + 0.65 * Wave(u, 1.0)));
				At(d, 922.0 + (double)j * 28.0 + 6.0 * Math.Sin(u * 5.0 + (double)j), 205.0 - u * 88.0, 8.0 * Math.Sin(anim * 2.0 + (double)j * 1.2));
				d.DrawDrawing(zMarks[j]);
				d.Pop();
				d.Pop();
			}
		}
		if (pGiggle > 0.02)
		{
			for (int k = 0; k < 5; k++)
			{
				double u = ((lowMotion ? (0.25 + (double)k * 0.14) : ((Time - start) * 1.4 + (double)k * 0.23)) % 1.0);
				double x = 880.0 + (double)k * 17.0 + 6.0 * Math.Sin(u * 9.0 + (double)k);
				double y = 300.0 - u * 70.0 - (double)(k % 2) * 12.0;
				d.PushOpacity(pGiggle * (0.3 + 0.7 * Wave(u, 1.0)));
				Stamp(d, star, (k % 2 == 0) ? rose : gold, x, y, 7.0 + 3.0 * (double)(k % 3), u * 120.0);
				d.Pop();
			}
			d.PushOpacity(pGiggle * 0.85);
			Shape(d, "M 668,296 Q 660,288 662,278 M 676,292 Q 669,283 672,274 M 872,250 Q 881,243 884,233 M 879,255 Q 888,248 892,239", null, "E996B4", 2.6);
			d.Pop();
		}
		if (pSnuggle > 0.02)
		{
			for (int l = 0; l < 5; l++)
			{
				double u = ((lowMotion ? (0.28 + (double)l * 0.14) : ((Time - start) * 0.65 + (double)l * 0.21)) % 1.0);
				double x = 892.0 + (double)l * 18.0 + 12.0 * Math.Sin(u * 6.0 + (double)l * 1.1);
				double y = 292.0 - u * 105.0 - (double)(l % 3) * 8.0;
				d.PushOpacity(pSnuggle * (0.25 + 0.75 * Wave(u, 1.0)));
				Stamp(d, heart, (l % 2 == 0) ? rose : gold, x, y, 12.0 + (double)(l % 3) * 3.0, -12.0 + 12.0 * Math.Sin(u * 4.0 + (double)l));
				d.Pop();
			}
		}
		if (pWave > 0.02)
		{
			double cx = 930.0 + 18.0 * Math.Sin(anim * 11.0);
			double cy = 346.0 + 5.0 * Math.Sin(anim * 11.0 + 0.6);
			At(d, cx + 28.0, cy - 8.0, 5.0 * Math.Sin(anim * 11.0));
			d.PushOpacity(pWave * 0.85);
			Shape(d, "M 0,-15 Q 11,0 0,15 M 8,-22 Q 22,0 8,22", null, "B79AD8", 2.5);
			d.Pop();
			d.Pop();
			Stamp(d, star, gold, cx + 36.0, cy - 28.0, 8.0 * pWave, 22.0 * Math.Sin(anim * 6.0));
			Stamp(d, star, ice, cx + 44.0, cy + 12.0, 6.0 * pWave, -15.0 * Math.Sin(anim * 5.0));
		}
		if (pMunch > 0.02)
		{
			for (int m = 0; m < 3; m++)
			{
				double u = ((lowMotion ? (0.35 + (double)m * 0.2) : ((Time - start) * 1.25 + (double)m * 0.33)) % 1.0);
				double x = 758.0 + 8.0 * Math.Sin(u * 5.0 + (double)m) + (double)m * 9.0;
				double y = 342.0 + u * 24.0 - (double)m * 3.0;
				d.PushOpacity(pMunch * (0.3 + 0.7 * Wave(u, 1.0)));
				Dot(d, x, y, 2.4 + 0.6 * (double)m, 2.0 + 0.4 * (double)m, (m % 2 == 0) ? "E6B072" : "F3C98B", "B88350", 1.0);
				d.Pop();
			}
			Stamp(d, star, gold, 830.0 + 2.0 * Math.Sin(anim * 5.0), 305.0, 5.0 * pMunch, 18.0 * Math.Sin(anim * 2.0));
		}
		if (pPout > 0.02)
		{
			double u = lowMotion ? 0.5 : ((Time - start) * 0.8 % 1.0);
			double px = 842.0 + u * 30.0;
			double py = 322.0 - u * 8.0;
			d.PushOpacity(pPout * 0.9);
			Dot(d, px, py, 7.0 + 4.0 * u, 5.5 + 3.0 * u, "FFF8FF", "C6A6CE", 1.7);
			Dot(d, px + 11.0, py + 3.0, 4.5 + 2.5 * u, 3.5 + 2.0 * u, "FFF8FF", "C6A6CE", 1.5);
			Dot(d, px - 4.0, py + 6.0, 3.0 + 1.5 * u, 2.4 + 1.2 * u, "FFF8FF", "C6A6CE", 1.4);
			d.Pop();
			d.PushOpacity(pPout * 0.9);
			At(d, 885.0, 198.0 + 2.0 * Math.Sin(anim * 10.0));
			Shape(d, "M -7,-7 Q 0,-2 7,-7 M -7,7 Q 0,2 7,7", null, "D97898", 2.5);
			d.Pop();
			d.Pop();
		}
		if (pShy > 0.02)
		{
			for (int n = 0; n < 4; n++)
			{
				double u = ((lowMotion ? (0.3 + (double)n * 0.16) : ((Time - start) * 0.8 + (double)n * 0.25)) % 1.0);
				double x = 678.0 + (double)n * 9.0 + 6.0 * Math.Sin(u * 5.0 + (double)n);
				double y = 310.0 - u * 55.0 - (double)(n % 2) * 8.0;
				d.PushOpacity(pShy * (0.25 + 0.75 * Wave(u, 1.0)));
				Stamp(d, heart, (n % 2 == 0) ? rose : gold, x, y, 7.5 + (double)(n % 2) * 2.5, -10.0 + 10.0 * Math.Sin(u * 5.0 + (double)n));
				d.Pop();
			}
			Stamp(d, star, rose, 840.0 + 3.0 * Math.Sin(wob * 4.0), 288.0, 6.0 * pShy, 12.0 * Math.Sin(wob * 2.0));
		}
		if (pSparkle > 0.02)
		{
			Point[] pts = new Point[6]
			{
				new Point(884.0, 190.0),
				new Point(915.0, 232.0),
				new Point(690.0, 232.0),
				new Point(650.0, 300.0),
				new Point(950.0, 300.0),
				new Point(830.0, 172.0)
			};
			for (int p = 0; p < pts.Length; p++)
			{
				double s = (8.0 + 5.0 * Math.Sin(wob * 4.0 + (double)p * 1.3)) * pSparkle;
				if (s < 0.5)
				{
					s = 0.5;
				}
				double ox = pts[p].X + 4.0 * Math.Sin(wob * 1.9 + (double)p);
				double oy = pts[p].Y + 3.0 * Math.Cos(wob * 1.6 + (double)p);
				Stamp(d, star, (p % 3 == 0) ? rose : ((p % 3 == 1) ? gold : ice), ox, oy, s, wob * 45.0 + (double)p * 20.0);
				Stamp(d, star, Brushes.White, ox, oy, s * 0.45, wob * 45.0 + (double)p * 20.0);
			}
		}
		if (pCheer > 0.02)
		{
			for (int q = 0; q < 11; q++)
			{
				double u = ((lowMotion ? (0.4 + (double)(q % 5) * 0.1) : ((Time - start) * 0.9 + (double)(q % 5) * 0.18)) % 1.0);
				double side = ((q % 2 == 0) ? (-1.0) : 1.0);
				double x = 785.0 + side * (128.0 + (double)(q % 5) * 19.0) + 12.0 * Math.Sin(u * 6.0 + (double)q);
				double y = 300.0 - u * 160.0 - (double)(q % 3) * 15.0;
				d.PushOpacity(pCheer * (0.2 + 0.8 * Wave(u, 1.0)));
				if (q % 3 == 0)
				{
					Stamp(d, heart, rose, x, y, 10.0 + (double)(q % 3) * 2.0, -14.0 + 14.0 * Math.Sin(u * 5.0 + (double)q));
				}
				else
				{
					Stamp(d, star, (q % 3 == 1) ? gold : ice, x, y, 9.0 + (double)(q % 4) * 1.5, u * 180.0 + (double)q * 17.0);
				}
				d.Pop();
			}
		}
		if (pSmirk > 0.02)
		{
			Stamp(d, star, gold, 866.0 + 2.0 * Math.Sin(wob * 3.5), 224.0 - 2.0 * Math.Sin(wob * 4.2), (8.0 + 2.0 * Math.Sin(wob * 5.1)) * pSmirk, 12.0 + 15.0 * Math.Sin(wob * 2.0));
			Stamp(d, star, ice, 880.0, 238.0, 5.0 * pSmirk, -10.0 + 12.0 * Math.Sin(wob * 2.6));
		}
	}

	private void Effects(DrawingContext d, double rest, double cuddle, double flap, double joy)
	{
		if (!lowMotion)
		{
			if (pops.Count == 0 && Time - burst >= 0.0 && Time - burst < 0.92)
			{
				for (int i = 0; i < 6; i++)
				{
					double num = Clamp((Time - burst - 0.035 * (double)i) / 0.68);
					Stamp(d, star, (i % 2 == 1) ? ice : gold, (double)(667 + i * 34) + (double)((i - 3) * 6) * num, 544.0 - 100.0 * num - 17.0 * Math.Sin(3.0 * num + (double)i), Wave(num, 1.0) * (double)(8 + 3 * (i % 3)), num * 70.0);
				}
			}
			if (cuddle > 0.01 || joy > 0.01 || Time - won < 2.4)
			{
				for (int j = 0; j < 6; j++)
				{
					double num2 = Clamp((Time - start - (double)j * 0.195) / 1.08);
					Stamp(d, (joy > 0.01) ? star : heart, (j % 2 == 0) ? rose : gold, (double)(966 + j * 27) + 11.0 * Math.Sin(num2 * 7.0 + (double)j), (double)(194 + 12 * (j % 3)) - 121.0 * num2, Wave(num2, 1.0) * (double)(16 + j % 3 * 3), -14 + 7 * j);
				}
			}
			if (Time - won < 2.4)
			{
				for (int k = 0; k < 22; k++)
				{
					double num3 = Clamp((Time - won - (double)(k % 7) * 0.13) / 1.4);
					Stamp(d, star, (k % 2 == 0) ? gold : ice, (double)(409 + k * 37 % 699) + 29.0 * Math.Sin(4.0 * num3 + (double)k), -18.0 + num3 * (double)(306 + 45 * (k % 6)), Wave(num3, 1.0) * (double)(8 + 3 * (k % 4)), num3 * 135.0);
				}
			}
			if (flap > 0.02)
			{
				d.PushOpacity(flap);
				Shape(d, "M 1077,306 Q 1111,304 1130,325 M 1092,294 Q 1118,296 1133,310 M 1084,367 Q 1110,370 1123,362", null, "F5F5FF", 4.0);
				d.Pop();
			}
			if (hover != Hit.None && hover != Hit.Keys && hover != Hit.Screen && hover != Hit.Star && hover != Hit.Mouse && Time - hoverAt < 1.18 && !Asleep)
			{
				Point point = ((hover == Hit.Cup) ? new Point(1082.0, 515.0) : ((hover == Hit.Wing) ? new Point(1096.0, 288.0) : ((hover == Hit.Cloud) ? (CloudPosition() + new Vector(48.0, 4.0)) : ((hover == Hit.Body) ? new Point(895.0, 380.0) : new Point(916.0, 75.0)))));
				Stamp(d, star, gold, point.X, point.Y, 14.0 * Wave(Time - hoverAt, 1.18), 48.0 * (Time - hoverAt));
			}
		}
		if (rest > 0.05)
		{
			for (int l = 0; l < 3; l++)
			{
				d.PushOpacity(rest);
				At(d, 955 + l * 34, (double)(157 - l * 40) + (lowMotion ? 0.0 : (5.0 * Math.Sin(Time * 2.0 + (double)l))));
				d.DrawDrawing(zMarks[l]);
				d.Pop();
				d.Pop();
			}
		}
		if (!quiet && bubble != null && Time < bubbleEnd)
		{
			double num4 = Math.Min(Ease((Time - bubbleStart) / 0.14), Ease((bubbleEnd - Time) / 0.24));
			double num5 = Math.Min(369.0, bubble.Width + 42.0);
			double h = bubble.Height + 21.0;
			d.PushOpacity(num4);
			At(d, 377.0, -29.0 + 7.0 * (1.0 - num4));
			Box(d, 1.0, 4.0, num5, h, 20.0, "3491699D");
			Box(d, 0.0, 0.0, num5, h, 20.0, "FFFCFF/FFF4FD", "9B7FAE", 2.15);
			d.DrawText(bubble, new Point(num5 * 0.5 - bubble.MaxTextWidth * 0.5, 9.0));
			d.Pop();
			d.Pop();
		}
	}
}
