using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Threading;

internal sealed class Pulse : IDisposable
{
	private struct Pending
	{
		public int Raw;

		public int Code;

		public bool Shift;

		public bool Upper;

		public long Time;
	}

	// Only the speed estimate suppresses auto-repeat. Keep the usual hand and key feedback.
	private sealed class StrokeFilter
	{
		private readonly bool[] held = new bool[256];

		internal void Reset()
		{
			Array.Clear(held, 0, held.Length);
		}

		internal bool Take(int raw, int code, bool pressed)
		{
			// Distinguish the keypad from the number row and the two sides of Ctrl/Alt.
			int key = raw == 17 || raw == 18 ? code : raw;
			if ((uint)key >= held.Length) return false;
			bool repeat = held[key];
			held[key] = pressed;
			if (!pressed || repeat || held[162] || held[163] || held[164] || held[165]
				|| held[91] || held[92]) return false;

			// Count characters, including shifted symbols. Exclude IME confirmation and navigation.
			return (code >= 65 && code <= 90) || (code >= 48 && code <= 57)
				|| (code >= 186 && code <= 192) || (code >= 219 && code <= 222);
		}
	}

	private struct GuiInfo
	{
		internal int size;

		internal int flags;

		internal IntPtr active;

		internal IntPtr focus;

		internal IntPtr capture;

		internal IntPtr menu;

		internal IntPtr move;

		internal IntPtr caret;

		internal int left;

		internal int top;

		internal int right;

		internal int bottom;
	}

	private delegate void ForegroundChanged(IntPtr hook, uint kind, IntPtr window, int item, int child, uint thread, uint time);

	private enum Feedback
	{
		Rhythm,
		Keys,
		Letters
	}

	private struct Device
	{
		public ushort page;

		public ushort usage;

		public uint flags;

		public IntPtr handle;
	}

	[StructLayout(LayoutKind.Explicit, Size = 40)]
	private struct Packet
	{
		[FieldOffset(0)]
		public uint kind;

		[FieldOffset(16)]
		public ushort scan32;

		[FieldOffset(18)]
		public ushort flags32;

		[FieldOffset(22)]
		public ushort key32;

		[FieldOffset(24)]
		public ushort scan64;

		[FieldOffset(26)]
		public ushort flags64;

		[FieldOffset(30)]
		public ushort key64;
	}

	private const int WM_INPUT = 255;

	private const int WM_MOUSEACTIVATE = 33;

	private const int MA_NOACTIVATE = 3;

	private const uint InputSink = 256u;

	private const uint Remove = 1u;

	private const uint Keyboard = 1u;

	private const uint RidInput = 268435459u;

	private const int ExStyle = -20;

	private const int NoActivate = 134217728;

	private const int ToolWindow = 128;

	private const int Transparent = 32;

	private readonly HwndSource source;

	private readonly Action<int, string> beat;

	private readonly StrokeFilter strokes = new StrokeFilter();

	internal event Action<long> TypingStroke;

	private readonly Action clear;

	private bool display = true;

	private bool stopped;

	private bool busy;

	private int epoch;

	private int shiftBits;

	private bool caps;

	private bool capsDown;

	private readonly uint self;

	private IntPtr lastFocus;

	private IntPtr lastWindow;

	private readonly Queue<Pending> pending = new Queue<Pending>(8);

	private long started;

	private long checkedAt;

	private long watchUntil;

	private int[] fieldId;

	private static readonly int[] nativeField = new int[0];

	private static readonly long deadline = Stopwatch.Frequency / 5;

	private readonly Action home;

	private readonly Action screen;

	private readonly int showMessage;

	private readonly uint headerSize = (uint)(8 + IntPtr.Size * 2);

	private readonly uint deviceSize = (uint)Marshal.SizeOf(typeof(Device));

	private bool enabled;

	private IntPtr temporaryWindow;

	private IntPtr foregroundHook;

	private uint temporaryOwner;

	private ForegroundChanged foregroundHandler;

	private static readonly int[] unknownField = new int[1] { -1 };

	internal bool Display
	{
		get
		{
			return display;
		}
		set
		{
			if (display != value)
			{
				display = value;
				Reset();
			}
		}
	}

	public bool Connected => enabled;

	internal bool Temporary => temporaryWindow != IntPtr.Zero;

	internal event Action TemporaryChanged;

	public Pulse(IntPtr handle, Action<int, string> onBeat, Action restore, Action displayChanged, Action clearDisplay)
	{
		source = HwndSource.FromHwnd(handle);
		GetWindowThreadProcessId(handle, out self);
		beat = onBeat;
		home = restore;
		screen = displayChanged;
		clear = clearDisplay;
		showMessage = ShowMessage();
		source.AddHook(Handle);
		ClickThrough(through: false);
	}

	internal static int ShowMessage()
	{
		return RegisterWindowMessage("Shuangling.Restore.2.1.F89927");
	}

	internal static void ShowInstance()
	{
		int num = ShowMessage();
		if (num > 0)
		{
			PostMessage((IntPtr)65535, num, IntPtr.Zero, IntPtr.Zero);
		}
	}

	public void ClickThrough(bool through)
	{
		int num = GetWindowLong(source.Handle, -20) | 0x8000000 | 0x80;
		SetWindowLong(source.Handle, -20, through ? (num | 0x20) : (num & -33));
	}

	public bool Listen(bool on)
	{
		if (on == enabled)
		{
			return true;
		}
		Device device = default(Device);
		device.page = 1;
		device.usage = 6;
		device.flags = ((!on) ? 1u : 256u);
		device.handle = (on ? source.Handle : IntPtr.Zero);
		Device device2 = device;
		if (!RegisterRawInputDevices(new Device[1] { device2 }, 1u, deviceSize))
		{
			return false;
		}
		enabled = on;
		strokes.Reset();
		Reset();
		return true;
	}

	private void Reset()
	{
		StopTemporary();
		Forget(reset: true);
		shiftBits = 0;
		capsDown = false;
		caps = (GetKeyState(20) & 1) != 0;
	}

	private void Forget(bool reset = false)
	{
		bool flag = fieldId != null;
		epoch++;
		pending.Clear();
		lastFocus = (lastWindow = IntPtr.Zero);
		watchUntil = 0L;
		fieldId = null;
		if (flag || reset)
		{
			clear();
		}
	}

	internal static int Normalize(int key, int scan, int flags)
	{
		switch (key)
		{
		case 16:
			if (scan != 54)
			{
				return 160;
			}
			return 161;
		case 17:
			if ((flags & 2) == 0)
			{
				return 162;
			}
			return 163;
		case 18:
			if ((flags & 2) == 0)
			{
				return 164;
			}
			return 165;
		case 96:
		case 97:
		case 98:
		case 99:
		case 100:
		case 101:
		case 102:
		case 103:
		case 104:
		case 105:
			return key - 48;
		default:
			return key switch
			{
				106 => 56, 
				107 => 187, 
				108 => 188, 
				109 => 189, 
				110 => 190, 
				111 => 191, 
				226 => 220, 
				_ => key, 
			};
		}
	}

	internal static string Legend(int raw, int code, bool shift, bool upper)
	{
		if (raw >= 96 && raw <= 105)
		{
			return ((char)(48 + raw - 96)).ToString();
		}
		if (raw >= 106 && raw <= 111)
		{
			return "*+,-./"[raw - 106].ToString();
		}
		if (code >= 65 && code <= 90)
		{
			return ((char)(code + ((!(shift ^ upper)) ? 32 : 0))).ToString();
		}
		if (code >= 48 && code <= 57)
		{
			return (shift ? ")!@#$%^&*(" : "0123456789")[code - 48].ToString();
		}
		if (code >= 112 && code <= 123)
		{
			return "F" + (code - 111);
		}
		switch (code)
		{
		case 8:
			return "⌫";
		case 9:
			return "Tab";
		case 13:
			return "↵";
		case 160:
		case 161:
			return "Shift";
		case 162:
		case 163:
			return "Ctrl";
		case 164:
		case 165:
			return "Alt";
		case 20:
			return "Caps";
		case 27:
			return "Esc";
		case 32:
			return "Space";
		case 33:
			return "PgUp";
		case 34:
			return "PgDn";
		case 35:
			return "End";
		case 36:
			return "Home";
		case 37:
			return "←";
		case 38:
			return "↑";
		case 39:
			return "→";
		case 40:
			return "↓";
		case 44:
			return "Prt";
		case 45:
			return "Ins";
		case 46:
			return "Del";
		case 91:
		case 92:
			return "Win";
		case 93:
			return "Menu";
		case 144:
			return "Num";
		case 186:
			if (!shift)
			{
				return ";";
			}
			return ":";
		case 187:
			if (!shift)
			{
				return "=";
			}
			return "+";
		case 188:
			if (!shift)
			{
				return ",";
			}
			return "<";
		case 189:
			if (!shift)
			{
				return "-";
			}
			return "_";
		case 190:
			if (!shift)
			{
				return ".";
			}
			return ">";
		case 191:
			if (!shift)
			{
				return "/";
			}
			return "?";
		case 192:
			if (!shift)
			{
				return "`";
			}
			return "~";
		case 219:
			if (!shift)
			{
				return "[";
			}
			return "{";
		case 220:
			if (!shift)
			{
				return "\\";
			}
			return "|";
		case 221:
			if (!shift)
			{
				return "]";
			}
			return "}";
		case 222:
			if (!shift)
			{
				return "'";
			}
			return "\"";
		default:
			return null;
		}
	}

	private static bool Press(uint kind, ushort flags)
	{
		if (kind == 1)
		{
			return (flags & 1) == 0;
		}
		return false;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

	[DllImport("user32.dll")]
	private static extern short GetKeyState(int code);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr h, StringBuilder name, int capacity);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);

	[DllImport("user32.dll")]
	private static extern IntPtr GetShellWindow();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string caption);

	[DllImport("user32.dll")]
	private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, ForegroundChanged callback, uint process, uint thread, uint flags);

	[DllImport("user32.dll")]
	private static extern bool UnhookWinEvent(IntPtr hook);

	internal IntPtr CurrentTarget()
	{
		IntPtr foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero || foregroundWindow == source.Handle || GetWindowThreadProcessId(foregroundWindow, out var process) == 0 || process == 0 || process == self || IsDesktopWindow(foregroundWindow))
		{
			return IntPtr.Zero;
		}
		return foregroundWindow;
	}

	internal bool StartTemporary(IntPtr target)
	{
		if (!enabled || stopped || !display || target == IntPtr.Zero || target != CurrentTarget())
		{
			return false;
		}
		if (GetWindowThreadProcessId(target, out var process) == 0 || process == 0)
		{
			return false;
		}
		StopTemporary();
		if (foregroundHandler == null)
		{
			foregroundHandler = OnForegroundChanged;
		}
		foregroundHook = SetWinEventHook(3u, 3u, IntPtr.Zero, foregroundHandler, 0u, 0u, 0u);
		if (foregroundHook == IntPtr.Zero)
		{
			return false;
		}
		temporaryWindow = target;
		temporaryOwner = process;
		Forget(reset: true);
		if (!StillTemporary())
		{
			return false;
		}
		if (this.TemporaryChanged != null)
		{
			this.TemporaryChanged();
		}
		return true;
	}

	private void OnForegroundChanged(IntPtr hook, uint kind, IntPtr window, int item, int child, uint thread, uint time)
	{
		if (hook == foregroundHook && Temporary && window != temporaryWindow)
		{
			StopTemporary();
		}
	}

	private bool StillTemporary()
	{
		if (!Temporary)
		{
			return false;
		}
		if (GetForegroundWindow() == temporaryWindow && GetWindowThreadProcessId(temporaryWindow, out var process) != 0 && process == temporaryOwner)
		{
			return true;
		}
		StopTemporary();
		return false;
	}

	internal void StopTemporary()
	{
		if (Temporary)
		{
			temporaryWindow = IntPtr.Zero;
			temporaryOwner = 0u;
			IntPtr intPtr = foregroundHook;
			foregroundHook = IntPtr.Zero;
			if (intPtr != IntPtr.Zero)
			{
				UnhookWinEvent(intPtr);
			}
			Forget(reset: true);
			if (this.TemporaryChanged != null)
			{
				this.TemporaryChanged();
			}
		}
	}

	private static string WindowClass(IntPtr window)
	{
		StringBuilder stringBuilder = new StringBuilder(128);
		if (GetClassName(window, stringBuilder, stringBuilder.Capacity) <= 0)
		{
			return "";
		}
		return stringBuilder.ToString();
	}

	private static bool IsDesktopWindow(IntPtr window)
	{
		if (window == IntPtr.Zero)
		{
			return false;
		}
		IntPtr shellWindow = GetShellWindow();
		if (shellWindow == IntPtr.Zero)
		{
			return false;
		}
		if (window == shellWindow)
		{
			return true;
		}
		if (WindowClass(window) == "WorkerW" && GetWindowThreadProcessId(shellWindow, out var process) != 0 && GetWindowThreadProcessId(window, out var process2) != 0 && process == process2)
		{
			return FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero;
		}
		return false;
	}

	private static bool IsDesktop(IntPtr window, IntPtr control)
	{
		if (!IsDesktopWindow(window))
		{
			return false;
		}
		if (control == window)
		{
			return true;
		}
		IntPtr intPtr = FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		if (!(control == intPtr))
		{
			return control == FindWindowEx(intPtr, IntPtr.Zero, "SysListView32", null);
		}
		return true;
	}

	private static bool Focus(out IntPtr window, out IntPtr control)
	{
		window = GetForegroundWindow();
		control = IntPtr.Zero;
		GuiInfo guiInfo = default(GuiInfo);
		guiInfo.size = Marshal.SizeOf(typeof(GuiInfo));
		GuiInfo info = guiInfo;
		if (window == IntPtr.Zero || !GetGUIThreadInfo(0u, ref info) || info.active != window || info.menu != IntPtr.Zero)
		{
			return false;
		}
		control = ((info.focus == IntPtr.Zero) ? window : info.focus);
		return true;
	}

	private static bool SameFocus(IntPtr window, IntPtr control)
	{
		if (Focus(out var window2, out var control2) && window == window2)
		{
			return control == control2;
		}
		return false;
	}

	private static Feedback FocusedMode(uint owner, out int[] identity)
	{
		CacheRequest cacheRequest = new CacheRequest();
		cacheRequest.Add(AutomationElement.IsPasswordProperty);
		cacheRequest.Add(AutomationElement.HasKeyboardFocusProperty);
		cacheRequest.Add(AutomationElement.ControlTypeProperty);
		cacheRequest.Add(AutomationElement.ProcessIdProperty);
		cacheRequest.Add(AutomationElement.IsEnabledProperty);
		cacheRequest.Add(ValuePattern.IsReadOnlyProperty);
		using (cacheRequest.Activate())
		{
			return FieldMode(AutomationElement.FocusedElement, owner, out identity);
		}
	}

	private static Feedback FieldMode(AutomationElement field, uint process, out int[] identity)
	{
		identity = unknownField;
		if (field == null)
		{
			return Feedback.Keys;
		}
		object cachedPropertyValue = field.GetCachedPropertyValue(AutomationElement.IsPasswordProperty, ignoreDefaultValue: true);
		if (object.Equals(cachedPropertyValue, true))
		{
			return Feedback.Rhythm;
		}
		if (!object.Equals(field.GetCachedPropertyValue(AutomationElement.HasKeyboardFocusProperty, ignoreDefaultValue: true), true))
		{
			return Feedback.Keys;
		}
		int[] runtimeId = field.GetRuntimeId();
		if (runtimeId != null && runtimeId.Length > 0)
		{
			identity = runtimeId;
		}
		object cachedPropertyValue2 = field.GetCachedPropertyValue(AutomationElement.ControlTypeProperty, ignoreDefaultValue: true);
		if (!object.Equals(cachedPropertyValue, false) || !object.Equals(field.GetCachedPropertyValue(AutomationElement.ProcessIdProperty, ignoreDefaultValue: true), (int)process) || !object.Equals(field.GetCachedPropertyValue(AutomationElement.IsEnabledProperty, ignoreDefaultValue: true), true) || (!object.Equals(cachedPropertyValue2, ControlType.Edit) && !object.Equals(cachedPropertyValue2, ControlType.Document)))
		{
			return Feedback.Keys;
		}
		object obj = field.GetCachedPropertyValue(ValuePattern.IsReadOnlyProperty, ignoreDefaultValue: true);
		if (obj == AutomationElement.NotSupported && field.TryGetCurrentPattern(TextPattern.Pattern, out var patternObject))
		{
			obj = ((TextPattern)patternObject).DocumentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
		}
		if (!object.Equals(obj, false))
		{
			return Feedback.Keys;
		}
		return Feedback.Letters;
	}

	private static Feedback Inspect(IntPtr window, IntPtr control, out int[] identity)
	{
		identity = nativeField;
		try
		{
			if (!SameFocus(window, control))
			{
				return Feedback.Rhythm;
			}
			if (IsDesktop(window, control))
			{
				return Feedback.Letters;
			}
			string text = WindowClass(control);
			if (text.Length == 0)
			{
				return Feedback.Rhythm;
			}
			if (text.Equals("Edit", StringComparison.OrdinalIgnoreCase) || text.Equals("RichEdit", StringComparison.OrdinalIgnoreCase) || text.Equals("RichEdit20A", StringComparison.OrdinalIgnoreCase) || text.Equals("RichEdit20W", StringComparison.OrdinalIgnoreCase) || text.Equals("RichEdit50W", StringComparison.OrdinalIgnoreCase) || text.Equals("RichEditD2DPT", StringComparison.OrdinalIgnoreCase) || text.StartsWith("WindowsForms10.EDIT.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("WindowsForms10.RichEdit", StringComparison.OrdinalIgnoreCase))
			{
				int windowLong = GetWindowLong(control, -16);
				if (windowLong == 0 || ((uint)windowLong & 0x8000020u) != 0)
				{
					return Feedback.Rhythm;
				}
				if (SendMessageTimeout(control, 210u, IntPtr.Zero, IntPtr.Zero, 2u, 32u, out var result) == IntPtr.Zero || result != IntPtr.Zero)
				{
					return Feedback.Rhythm;
				}
				return (((uint)windowLong & 0x800u) != 0) ? Feedback.Keys : Feedback.Letters;
			}
			if (GetWindowThreadProcessId(control, out var process) == 0 || process == 0)
			{
				return Feedback.Rhythm;
			}
			return FocusedMode(process, out identity);
		}
		catch (Exception)
		{
			return Feedback.Rhythm;
		}
	}

	private static bool SameField(int[] a, int[] b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	private void RhythmOnly()
	{
		bool flag = pending.Count > 0;
		Forget();
		if (flag)
		{
			beat(-1, null);
		}
	}

	internal void CheckFocus()
	{
		if (Temporary)
		{
			StillTemporary();
		}
		if (!display || !enabled || stopped || lastWindow == IntPtr.Zero)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		if (!SameFocus(lastWindow, lastFocus))
		{
			Forget();
		}
		else if (busy && timestamp - started >= deadline)
		{
			RhythmOnly();
		}
		else if (!busy && pending.Count <= 0 && fieldId != null)
		{
			if (timestamp < watchUntil && timestamp - checkedAt >= Stopwatch.Frequency / 10)
			{
				Validate();
			}
			if (timestamp >= watchUntil)
			{
				lastWindow = (lastFocus = IntPtr.Zero);
				fieldId = null;
			}
		}
	}

	private void Validate()
	{
		if (busy || stopped || !enabled || !display || lastWindow == IntPtr.Zero)
		{
			return;
		}
		int generation = epoch;
		int count = pending.Count;
		IntPtr window = lastWindow;
		IntPtr control = lastFocus;
		busy = true;
		started = Stopwatch.GetTimestamp();
		Dispatcher dispatcher = source.Dispatcher;
		ThreadPool.QueueUserWorkItem(delegate
		{
			int[] identity;
			Feedback mode = Inspect(window, control, out identity);
			if (!dispatcher.HasShutdownStarted)
			{
				dispatcher.BeginInvoke((Action)delegate
				{
					busy = false;
					if (!stopped && enabled && display)
					{
						if (Temporary)
						{
							StillTemporary();
						}
						if (generation != epoch)
						{
							if (this.pending.Count > 0)
							{
								Validate();
							}
						}
						else
						{
							long timestamp = Stopwatch.GetTimestamp();
							checkedAt = timestamp;
							if (mode == Feedback.Rhythm || timestamp - started >= deadline || !SameFocus(window, control) || (this.pending.Count > 0 && timestamp - this.pending.Peek().Time >= deadline))
							{
								RhythmOnly();
							}
							else if (fieldId != null && !SameField(fieldId, identity))
							{
								RhythmOnly();
							}
							else
							{
								bool flag = mode == Feedback.Letters || (Temporary && temporaryWindow == window);
								fieldId = identity;
								for (int i = 0; i < count; i++)
								{
									Pending pending = this.pending.Dequeue();
									beat(pending.Code, flag ? Legend(pending.Raw, pending.Code, pending.Shift, pending.Upper) : null);
									watchUntil = timestamp + Stopwatch.Frequency * 3 / 2;
								}
								if (this.pending.Count > 0)
								{
									Validate();
								}
							}
						}
					}
				});
			}
		});
	}

	private void Input(int raw, int scan, int flags)
	{
		if (!enabled || stopped)
		{
			return;
		}
		bool flag = (flags & 1) == 0;
		int num = Normalize(raw, scan, flags);
		// The rhythm signal carries only time. Never wait for or replay it from field inspection.
		long timestamp = flag ? Stopwatch.GetTimestamp() : 0;
		if (strokes.Take(raw, num, flag)) TypingStroke?.Invoke(timestamp);
		if (!display)
		{
			// Do not inspect focus, enqueue a key or derive a glyph in rhythm-only mode.
			if (flag) beat(-1, null);
			return;
		}
		if (num == 160 || num == 161)
		{
			int num2 = ((num == 160) ? 1 : 2);
			if (flag)
			{
				shiftBits |= num2;
			}
			else
			{
				shiftBits &= ~num2;
			}
		}
		if (num == 20)
		{
			if (flag && !capsDown)
			{
				caps = !caps;
			}
			capsDown = flag;
		}
		if (!flag || raw == 255)
		{
			return;
		}
		if (Temporary)
		{
			StillTemporary();
		}
		if (!Focus(out var window, out var control) || window == source.Handle)
		{
			if (lastWindow != IntPtr.Zero)
			{
				Forget();
			}
			beat(-1, null);
			return;
		}
		if (window != lastWindow || control != lastFocus)
		{
			if (lastWindow != IntPtr.Zero)
			{
				Forget();
			}
			lastWindow = window;
			lastFocus = control;
		}
		if (!Scene.HasKey(num))
		{
			if (!busy && fieldId == null)
			{
				Forget();
			}
			beat(-1, null);
		}
		else if (pending.Count >= 8 || (busy && timestamp - started >= deadline))
		{
			Forget();
			beat(-1, null);
		}
		else
		{
			pending.Enqueue(new Pending
			{
				Raw = raw,
				Code = num,
				Shift = (shiftBits != 0),
				Upper = caps,
				Time = timestamp
			});
			Validate();
		}
	}

	internal static bool Check()
	{
		if (!Press(0u, 0) && !Press(1u, 1) && !Press(1u, 3) && Press(1u, 0) && Press(1u, 2))
		{
			return Press(1u, 4);
		}
		return false;
	}

	private IntPtr Handle(IntPtr hwnd, int message, IntPtr w, IntPtr data, ref bool handled)
	{
		if (message == 33)
		{
			handled = true;
			return (IntPtr)3;
		}
		if (message == showMessage && message != 0)
		{
			home();
			handled = true;
			return IntPtr.Zero;
		}
		if (message == 126)
		{
			screen();
		}
		if (message == 255 && enabled)
		{
			uint size = headerSize + 16;
			Packet data2;
			uint rawInputData = GetRawInputData(data, 268435459u, out data2, ref size, headerSize);
			if (rawInputData == headerSize + 16 && data2.kind == 1)
			{
				bool flag = IntPtr.Size == 8;
				ushort flags = (flag ? data2.flags64 : data2.flags32);
				Input(flag ? data2.key64 : data2.key32, flag ? data2.scan64 : data2.scan32, flags);
			}
		}
		return IntPtr.Zero;
	}

	public void Dispose()
	{
		stopped = true;
		StopTemporary();
		if (!Listen(on: false))
		{
			Reset();
		}
		if (!source.IsDisposed)
		{
			source.RemoveHook(Handle);
		}
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterRawInputDevices([In] Device[] devices, uint count, uint size);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint GetRawInputData(IntPtr raw, uint command, out Packet data, ref uint size, uint headerSize);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
	internal static extern int GetWindowLong(IntPtr h, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
	private static extern int SetWindowLong(IntPtr h, int index, int value);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int RegisterWindowMessage(string name);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
}
