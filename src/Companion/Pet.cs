using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

internal sealed class Pet : Window
{
	internal readonly Scene View = new Scene();

	private readonly Stopwatch clock = Stopwatch.StartNew();

	private readonly DispatcherTimer frames = new DispatcherTimer(DispatcherPriority.Render);

	private readonly NotifyIcon tray = new NotifyIcon();

	private readonly System.Windows.Forms.ContextMenu trayMenu = new System.Windows.Forms.ContextMenu();

	private readonly System.Windows.Forms.MenuItem trayPause;

	private readonly System.Windows.Forms.MenuItem trayShow;

	private readonly System.Windows.Forms.MenuItem trayThrough;

	private readonly System.Windows.Forms.MenuItem trayFollow;

	private readonly System.Windows.Forms.MenuItem trayKeys;

	private readonly Icon icon;

	private bool pressed;

	private bool dragging;

	private bool through;

	private bool shuttingDown;

	private bool pointerReady;

	private bool held;

	private System.Drawing.Point previousPointer;

	private MouseButtons previousButtons;

	private double pressedAt;

	private Hit pressRegion;

	private System.Windows.Point pressScreen;

	private System.Windows.Point pressOffset;

	private System.Windows.Point pressPosition;

	private int scaleIndex = 2;

	private static readonly double[] widths = new double[6] { 206.0, 266.0, 336.0, 420.0, 525.0, 650.0 };

	private System.Windows.Controls.ContextMenu menu;

	internal Pulse Sensor { get; private set; }

	public Pet()
	{
		base.Title = "霜铃 · 桌面打字伴侣";
		base.WindowStyle = WindowStyle.None;
		base.ResizeMode = ResizeMode.NoResize;
		base.AllowsTransparency = true;
		base.Background = System.Windows.Media.Brushes.Transparent;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Focusable = false;
		base.Topmost = true;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Width = widths[scaleIndex];
		base.Height = base.Width * 0.9;
		base.Content = View;
		base.Cursor = System.Windows.Input.Cursors.Hand;
		Dock();
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("frost.ico"))
		{
			icon = new Icon(stream, 32, 32);
		}
		tray.Icon = icon;
		tray.Text = "霜铃";
		tray.MouseClick += delegate(object sender, System.Windows.Forms.MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				Dispatch(ToggleVisible);
			}
		};
		trayShow = TrayCommand("隐藏霜铃", ToggleVisible);
		trayPause = TrayCommand("暂停陪打", TogglePause);
		trayKeys = TrayCommand("按键弹字", ToggleKeys);
		trayFollow = TrayCommand("跟随鼠标", ToggleFollow);
		trayThrough = TrayCommand("鼠标穿透", ToggleThrough);
		TrayCommand("回到右下角", Restore);
		trayMenu.MenuItems.Add("-");
		TrayCommand("退出霜铃", base.Close);
		tray.ContextMenu = trayMenu;
		base.SourceInitialized += delegate
		{
			Sensor = new Pulse(new WindowInteropHelper(this).Handle, Beat, delegate
			{
				Dispatch(Restore);
			}, delegate
			{
				Dispatch(KeepOnScreen);
			}, View.ClearKeys);
			Sensor.TypingStroke += ticks =>
			{
				if (IsVisible && !shuttingDown)
					View.RecordStroke(ticks, clock.Elapsed.TotalSeconds);
			};
			Sensor.TemporaryChanged += delegate
			{
				if (!shuttingDown)
				{
					UpdateTray();
				}
			};
		};
		base.Loaded += delegate
		{
			tray.Visible = true;
			Sync();
			if (!Sensor.Connected)
			{
				View.Say("陪打连接失败");
			}
		};
		frames.Tick += delegate
		{
			Frame();
		};
		base.MouseLeftButtonDown += BeginPress;
		base.MouseMove += MovePress;
		base.MouseLeftButtonUp += EndPress;
		base.LostMouseCapture += delegate
		{
			pressed = false;
		};
		base.MouseLeave += delegate
		{
			View.Hover(Hit.None);
		};
		base.MouseRightButtonUp += delegate(object sender, MouseButtonEventArgs e)
		{
			if (!pressed)
			{
				menu = BuildMenu();
				menu.Placement = PlacementMode.MousePoint;
				menu.PlacementTarget = View;
				menu.IsOpen = true;
				e.Handled = true;
			}
		};
		base.MouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			if (!pressed && e.Delta != 0)
			{
				ResizeAt(scaleIndex + Math.Sign(e.Delta));
			}
			e.Handled = true;
		};
		base.Closing += delegate
		{
			shuttingDown = true;
			CancelPress();
			frames.Stop();
			if (menu != null)
			{
				menu.IsOpen = false;
			}
			if (Sensor != null)
			{
				Sensor.Dispose();
			}
			tray.Visible = false;
			tray.Dispose();
			trayMenu.Dispose();
			icon.Dispose();
		};
	}

	private void Dispatch(Action callback)
	{
		if (shuttingDown)
		{
			return;
		}
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			if (!shuttingDown)
			{
				callback();
			}
		});
	}

	private System.Windows.Forms.MenuItem TrayCommand(string text, Action callback)
	{
		System.Windows.Forms.MenuItem menuItem = new System.Windows.Forms.MenuItem(text, delegate
		{
			Dispatch(callback);
		});
		trayMenu.MenuItems.Add(menuItem);
		return menuItem;
	}

	private void Rate()
	{
		int num = ((pressed && !dragging) ? 20 : View.Delay);
		if ((int)frames.Interval.TotalMilliseconds != num)
		{
			frames.Interval = TimeSpan.FromMilliseconds(num);
		}
	}

	private void Beat(int code, string glyph)
	{
		if (!View.Paused && base.IsVisible && !shuttingDown)
		{
			double totalSeconds = clock.Elapsed.TotalSeconds;
			if (View.ShowKeys && code >= 0)
			{
				View.PlayKey(totalSeconds, code, glyph);
			}
			else
			{
				View.Tap(totalSeconds);
			}
			View.Step(totalSeconds);
			Rate();
		}
	}

	private void Sync()
	{
		if (!shuttingDown && Sensor != null)
		{
			bool flag = base.IsVisible && !View.Paused;
			if (!Sensor.Listen(flag) && flag)
			{
				View.Pause(state: true);
			}
			trayShow.Text = (base.IsVisible ? "隐藏霜铃" : "显示霜铃");
			trayPause.Text = (View.Paused ? "继续陪打" : "暂停陪打");
			trayThrough.Checked = through;
			trayFollow.Checked = View.FollowMouse;
			trayKeys.Checked = View.ShowKeys;
			ResetPointer();
			UpdateTray();
			if (base.IsVisible)
			{
				View.Step(clock.Elapsed.TotalSeconds);
				Rate();
				frames.Start();
			}
			else
			{
				frames.Stop();
			}
		}
	}

	private void UpdateTray()
	{
		tray.Text = "霜铃 1.2 · " + ((!base.IsVisible) ? "已隐藏" : (View.Paused ? "已暂停" : (Sensor.Temporary ? "本窗口临时跟键中" : (through ? "鼠标穿透" : "正在陪打"))));
	}

	private void ToggleTemporary(IntPtr target, bool wasOn)
	{
		if (!shuttingDown && Sensor != null)
		{
			if (wasOn)
			{
				Sensor.StopTemporary();
				View.Say("临时跟键已关闭");
			}
			else if (Sensor.StartTemporary(target))
			{
				View.Say("临时弹字已开启");
			}
			else
			{
				View.Say("请先选中目标窗口");
			}
		}
	}

	internal void TogglePause()
	{
		View.Pause(!View.Paused);
		Sync();
	}

	internal void ToggleKeys()
	{
		View.ShowKeys = !View.ShowKeys;
		Sensor.Display = View.ShowKeys;
		Sync();
	}

	internal void ToggleThrough()
	{
		CancelPress();
		View.Hover(Hit.None);
		through = !through;
		Sensor.ClickThrough(through);
		if (through)
		{
			View.Say("我在这儿陪着你。");
		}
		Sync();
	}

	internal void ToggleVisible()
	{
		if (base.IsVisible)
		{
			CancelPress();
			View.Pause(View.Paused);
			Hide();
		}
		else
		{
			KeepOnScreen();
			Show();
			View.Step(clock.Elapsed.TotalSeconds);
			View.Wake();
		}
		Sync();
	}

	internal void Restore()
	{
		if (through)
		{
			ToggleThrough();
		}
		Dock();
		if (!base.IsVisible)
		{
			Show();
		}
		View.Wake();
		Sync();
	}

	internal void ResizeAt(int requested)
	{
		scaleIndex = Math.Max(0, Math.Min(widths.Length - 1, requested));
		double num = base.Left + base.Width * 0.5;
		double num2 = base.Top + base.Height;
		base.Width = widths[scaleIndex];
		base.Height = base.Width * 0.9;
		base.Left = num - base.Width * 0.5;
		base.Top = num2 - base.Height;
		KeepOnScreen();
	}

	private void Dock()
	{
		Rect workArea = SystemParameters.WorkArea;
		base.Left = workArea.Right - base.Width - 12.0;
		base.Top = workArea.Bottom - base.Height - 4.0;
	}

	private void KeepOnScreen()
	{
		if (!base.IsLoaded)
		{
			Dock();
			return;
		}
		IntPtr handle = new WindowInteropHelper(this).Handle;
		Rectangle workingArea = Screen.FromHandle(handle).WorkingArea;
		Matrix matrix = PresentationSource.FromVisual(this)?.CompositionTarget.TransformFromDevice ?? Matrix.Identity;
		System.Windows.Point point = matrix.Transform(new System.Windows.Point(workingArea.Left, workingArea.Top));
		System.Windows.Point point2 = matrix.Transform(new System.Windows.Point(workingArea.Right, workingArea.Bottom));
		base.Left = Math.Max(point.X, Math.Min(base.Left, point2.X - base.Width));
		base.Top = Math.Max(point.Y, Math.Min(base.Top, point2.Y - base.Height));
	}

	private System.Windows.Point CursorPoint()
	{
		System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
		PresentationSource presentationSource = PresentationSource.FromVisual(this);
		return presentationSource.CompositionTarget.TransformFromDevice.Transform(new System.Windows.Point(position.X, position.Y));
	}

	private void ResetPointer()
	{
		pointerReady = false;
		previousButtons = MouseButtons.None;
	}

	private void Frame()
	{
		double totalSeconds = clock.Elapsed.TotalSeconds;
		if (Sensor != null && View.ShowKeys && !View.Paused)
		{
			Sensor.CheckFocus();
		}
		if (pressed && !dragging && !held && CanHold(pressRegion) && totalSeconds - pressedAt >= 0.58)
		{
			held = true;
			View.Step(totalSeconds);
			View.Hold(pressRegion);
		}
		if (!pressed && !View.Paused && View.FollowMouse && (menu == null || !menu.IsOpen))
		{
			System.Drawing.Point position = System.Windows.Forms.Cursor.Position;
			MouseButtons mouseButtons = System.Windows.Forms.Control.MouseButtons;
			bool flag = pointerReady && Math.Abs(position.X - previousPointer.X) + Math.Abs(position.Y - previousPointer.Y) > 1;
			bool flag2 = pointerReady && (mouseButtons & ~previousButtons & MouseButtons.Left) != 0;
			bool flag3 = pointerReady && (mouseButtons & ~previousButtons & MouseButtons.Right) != 0;
			if (flag || flag2 || flag3)
			{
				System.Windows.Point point = View.PointFromScreen(new System.Windows.Point(position.X, position.Y));
				double num = point.X / Math.Max(1.0, View.ActualWidth) - 0.53;
				double num2 = point.Y / Math.Max(1.0, View.ActualHeight) - 0.43;
				bool flag4 = !through && base.IsMouseOver;
				View.Pointer(totalSeconds, num / Math.Sqrt(num * num + 1.2), num2 / Math.Sqrt(num2 * num2 + 1.2), flag, flag2 && !flag4, flag3 && !flag4);
			}
			previousPointer = position;
			previousButtons = mouseButtons;
			pointerReady = true;
		}
		else
		{
			ResetPointer();
		}
		View.Step(totalSeconds);
		Rate();
	}

	private void CancelPress()
	{
		pressed = (dragging = (held = false));
		if (base.IsMouseCaptured)
		{
			ReleaseMouseCapture();
		}
		base.Cursor = System.Windows.Input.Cursors.Hand;
	}

	private static bool CanHold(Hit hit)
	{
		if (hit != 0 && hit != Hit.Horn && hit != Hit.Wing && hit != Hit.Screen)
		{
			return hit == Hit.Keys;
		}
		return true;
	}

	private void BeginPress(object sender, MouseButtonEventArgs e)
	{
		if (!through && !pressed)
		{
			pressScreen = CursorPoint();
			pressOffset = new System.Windows.Point(pressScreen.X - base.Left, pressScreen.Y - base.Top);
			pressPosition = e.GetPosition(View);
			pressRegion = View.Spot(pressPosition);
			dragging = (held = false);
			pressedAt = clock.Elapsed.TotalSeconds;
			pressed = CaptureMouse();
			Rate();
			e.Handled = true;
		}
	}

	private void MovePress(object sender, System.Windows.Input.MouseEventArgs e)
	{
		if (through)
		{
			return;
		}
		if (!pressed)
		{
			Hit hit = View.Spot(e.GetPosition(View));
			View.Hover(hit);
			base.Cursor = hit switch
			{
				Hit.Star => System.Windows.Input.Cursors.Cross, 
				Hit.None => System.Windows.Input.Cursors.SizeAll, 
				_ => System.Windows.Input.Cursors.Hand, 
			};
			return;
		}
		if (e.LeftButton != MouseButtonState.Pressed)
		{
			CancelPress();
			return;
		}
		System.Windows.Point point = CursorPoint();
		if (dragging || !((point - pressScreen).Length < Math.Max(5.0, SystemParameters.MinimumHorizontalDragDistance)))
		{
			dragging = true;
			base.Cursor = System.Windows.Input.Cursors.SizeAll;
			View.Hover(Hit.None);
			base.Left = point.X - pressOffset.X;
			base.Top = point.Y - pressOffset.Y;
			e.Handled = true;
		}
	}

	private void EndPress(object sender, MouseButtonEventArgs e)
	{
		if (!pressed)
		{
			return;
		}
		bool flag = dragging;
		bool flag2 = held;
		Hit hit = pressRegion;
		CancelPress();
		if (flag)
		{
			KeepOnScreen();
		}
		else if (!flag2)
		{
			double totalSeconds = clock.Elapsed.TotalSeconds;
			View.Step(totalSeconds);
			if (CanHold(hit) && totalSeconds - pressedAt >= 0.58)
			{
				View.Hold(hit);
			}
			else if (hit == Hit.Keys && !View.Paused)
			{
				View.KeyPress(pressPosition);
			}
			else if (hit == Hit.Star && View.Playing)
			{
				View.React(Hit.Star);
			}
			else if (hit != Hit.None)
			{
				View.React(hit);
			}
			Rate();
		}
		e.Handled = true;
	}

	internal void React(Hit region)
	{
		View.Step(clock.Elapsed.TotalSeconds);
		View.React(region);
		Rate();
	}

	private void ToggleFollow()
	{
		View.FollowMouse = !View.FollowMouse;
		ResetPointer();
		Sync();
	}

	private static System.Windows.Controls.MenuItem Command(string label, Action callback, bool check = false)
	{
		System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
		menuItem.Header = label;
		menuItem.Padding = new Thickness(7.0, 5.0, 14.0, 5.0);
		menuItem.IsChecked = check;
		System.Windows.Controls.MenuItem menuItem2 = menuItem;
		menuItem2.Click += delegate
		{
			if (callback != null)
			{
				callback();
			}
		};
		return menuItem2;
	}

	internal System.Windows.Controls.ContextMenu BuildMenu()
	{
		System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu();
		contextMenu.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 251, byte.MaxValue));
		contextMenu.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(219, 205, 228));
		contextMenu.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(67, 49, 84));
		contextMenu.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
		contextMenu.FontSize = 13.0;
		contextMenu.HasDropShadow = true;
		contextMenu.Padding = new Thickness(4.0);
		contextMenu.MinWidth = 172.0;
		System.Windows.Controls.ContextMenu contextMenu2 = contextMenu;
		contextMenu2.Items.Add(Command(View.Paused ? "继续陪打" : "暂停陪打", TogglePause));
		contextMenu2.Items.Add(Command("按键弹字", ToggleKeys, View.ShowKeys));
		bool wasOn = Sensor != null && Sensor.Temporary;
		IntPtr target = ((Sensor == null) ? IntPtr.Zero : Sensor.CurrentTarget());
		System.Windows.Controls.MenuItem menuItem = Command("本窗口临时跟键", delegate
		{
			base.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)delegate
			{
				ToggleTemporary(target, wasOn);
			});
		}, wasOn);
		menuItem.IsEnabled = View.ShowKeys && !View.Paused && (wasOn || target != IntPtr.Zero);
		menuItem.ToolTip = "仅本窗口允许未知输入框弹字，切走即关闭。自绘密码框可能无法识别。";
		contextMenu2.Items.Add(menuItem);
		System.Windows.Controls.MenuItem menuItem2 = Command("一起玩", null);
		menuItem2.IsEnabled = !View.Paused;
		menuItem2.Items.Add(Command("敲一小段", delegate
		{
			React(Hit.Keys);
		}));
		menuItem2.Items.Add(Command("摸摸龙角", delegate
		{
			React(Hit.Horn);
		}));
		menuItem2.Items.Add(Command("揉揉脑袋", delegate
		{
			React(Hit.Head);
		}));
		menuItem2.Items.Add(Command("伸个懒腰", View.Stretch));
		menuItem2.Items.Add(Command("扇扇翅膀", delegate
		{
			React(Hit.Wing);
		}));
		menuItem2.Items.Add(Command("喝口热可可", delegate
		{
			React(Hit.Cup);
		}));
		contextMenu2.Items.Add(menuItem2);
		System.Windows.Controls.MenuItem menuEmote = Command("表情小剧场", null);
		menuEmote.IsEnabled = !View.Paused;
		menuEmote.Items.Add(Command("哼歌", delegate
		{
			View.Perform(Gesture.Hum, "啦啦啦～今天也要加油。");
		}));
		menuEmote.Items.Add(Command("发呆", delegate
		{
			View.Perform(Gesture.Daydream, "要是能把云朵摘下来就好了……");
		}));
		menuEmote.Items.Add(Command("打瞌睡", delegate
		{
			View.Perform(Gesture.Doze, "呼……再眯一小会儿。");
		}));
		menuEmote.Items.Add(Command("偷笑", delegate
		{
			View.Perform(Gesture.Giggle, "嘿嘿，想到开心的事了。");
		}));
		menuEmote.Items.Add(Command("蹭蹭", delegate
		{
			View.Perform(Gesture.Snuggle, "贴贴最舒服啦。");
		}));
		menuEmote.Items.Add(Command("挥手", delegate
		{
			View.Perform(Gesture.Wave, "你好呀！我在这里～");
		}));
		menuEmote.Items.Add(Command("嚼嚼", delegate
		{
			View.Perform(Gesture.Munch, "啊呜啊呜，偷偷吃一口点心。");
		}));
		menuEmote.Items.Add(Command("鼓起脸", delegate
		{
			View.Perform(Gesture.Pout, "哼，才没有生气呢。");
		}));
		menuEmote.Items.Add(Command("害羞", delegate
		{
			View.Perform(Gesture.Shy, "别、别一直盯着我看啦……");
		}));
		menuEmote.Items.Add(Command("闪亮亮", delegate
		{
			View.Perform(Gesture.Sparkle, "眼睛里有星星哦～");
		}));
		menuEmote.Items.Add(Command("欢呼", delegate
		{
			View.Perform(Gesture.Cheer, "好耶！一起加油！");
		}));
		menuEmote.Items.Add(Command("得意", delegate
		{
			View.Perform(Gesture.Smirk, "这点小事，难不倒我～");
		}));
		menuEmote.Items.Add(new System.Windows.Controls.Separator());
		menuEmote.Items.Add(Command("歪头听", () => View.Perform(Gesture.Listen, "咦？好像听到你在叫我。")));
		menuEmote.Items.Add(Command("左右张望", () => View.Perform(Gesture.Glance, "刚才是什么闪了一下？")));
		menuEmote.Items.Add(Command("揉困眼", () => View.Perform(Gesture.RubEye, "唔……再陪你一会儿。")));
		menuEmote.Items.Add(Command("捂嘴偷乐", () => View.Perform(Gesture.Chuckle, "嘘，先不告诉你。")));
		var chase = Command("追云朵", () => View.Perform(Gesture.ChaseCloud, "小云朵，等等我呀！"));
		chase.IsEnabled = View.CloudEnabled;
		menuEmote.Items.Add(chase);
		menuEmote.Items.Add(Command("悄悄比心", () => View.Perform(Gesture.HandHeart, "这一颗，送给你。")));
		contextMenu2.Items.Add(menuEmote);
		System.Windows.Controls.MenuItem menuItem3 = Command(View.Playing ? "结束摘星" : "摘星星", View.StartGame);
		menuItem3.IsEnabled = !View.Paused;
		contextMenu2.Items.Add(menuItem3);
		System.Windows.Controls.MenuItem menuItem4 = Command("显示器贴纸", null);
		string[] array = new string[3] { "月牙", "樱花", "帆船" };
		for (int i = 0; i < array.Length; i++)
		{
			int index2 = i;
			menuItem4.Items.Add(Command(array[i], delegate
			{
				View.SelectTheme(index2);
			}, i == View.Theme));
		}
		contextMenu2.Items.Add(menuItem4);
		contextMenu2.Items.Add(new Separator());
		System.Windows.Controls.MenuItem menuItem5 = Command("桌宠大小", null);
		string[] array2 = new string[6] { "迷你", "小巧", "标准", "大号", "超大", "特写" };
		for (int j = 0; j < widths.Length; j++)
		{
			int index = j;
			menuItem5.Items.Add(Command(array2[j], delegate
			{
				ResizeAt(index);
			}, index == scaleIndex));
		}
		contextMenu2.Items.Add(menuItem5);
		contextMenu2.Items.Add(Command("跟随鼠标", ToggleFollow, View.FollowMouse));
		contextMenu2.Items.Add(Command("小云朵", delegate
		{
			View.CloudEnabled = !View.CloudEnabled;
			View.InvalidateVisual();
		}, View.CloudEnabled));
		contextMenu2.Items.Add(Command("互动气泡", delegate
		{
			View.Quiet = !View.Quiet;
			View.Say(null);
			View.InvalidateVisual();
		}, !View.Quiet));
		contextMenu2.Items.Add(Command("减少动态效果", delegate
		{
			View.LowMotion = !View.LowMotion;
			Rate();
		}, View.LowMotion));
		contextMenu2.Items.Add(new Separator());
		contextMenu2.Items.Add(Command("保持置顶", delegate
		{
			base.Topmost = !base.Topmost;
		}, base.Topmost));
		contextMenu2.Items.Add(Command("鼠标穿透", ToggleThrough, through));
		contextMenu2.Items.Add(Command("回到右下角", Restore));
		contextMenu2.Items.Add(Command("隐藏到托盘", ToggleVisible));
		contextMenu2.Items.Add(new Separator());
		contextMenu2.Items.Add(Command("退出霜铃", base.Close));
		return contextMenu2;
	}
}
