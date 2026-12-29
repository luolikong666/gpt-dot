using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

internal sealed class Pulse : IDisposable
{
    const int WM_INPUT=0xff, WM_MOUSEACTIVATE=0x21, MA_NOACTIVATE=3;
    const uint InputSink=0x100, Remove=0x1, Keyboard=1, RidInput=0x10000003;
    const int ExStyle=-20, NoActivate=0x08000000, ToolWindow=0x80, Transparent=0x20;
    readonly HwndSource source;
    readonly Action<int,string> beat;
    readonly Action clear;
    bool display=true, stopped, busy;
    int epoch, shiftBits;
    bool caps, capsDown;
    IntPtr lastFocus;
    IntPtr lastWindow;
    // Only the UI thread owns these short-lived animation requests.
    struct Pending
    {
        public int Raw,Code;
        public bool Shift,Upper;
        public long Time;
    }
    readonly Queue<Pending> pending=new Queue<Pending>(8);
    long started,checkedAt,watchUntil;
    int[] fieldId;
    static readonly int[] nativeField=new int[0];
    static readonly long deadline=Stopwatch.Frequency/5;
    internal bool Display
    {
        get {return display;}
        set {if(display!=value) {display=value; Reset();}}
    }
    readonly Action home;
    readonly Action screen;
    readonly int showMessage;
    readonly uint headerSize=(uint)(8+IntPtr.Size*2);
    readonly uint deviceSize=(uint)Marshal.SizeOf(typeof(Device));
    bool enabled;
    public bool Connected { get { return enabled; } }
    public Pulse(IntPtr handle,Action<int,string> onBeat,Action restore,Action displayChanged,Action clearDisplay)
    {
        source=HwndSource.FromHwnd(handle);
        beat=onBeat; home=restore; screen=displayChanged; clear=clearDisplay;
        showMessage=ShowMessage();
        source.AddHook(Handle);
        ClickThrough(false);
    }
    internal static int ShowMessage() { return RegisterWindowMessage("Shuangling.Restore.2.1.F89927"); }
    internal static void ShowInstance()
    {
        int msg=ShowMessage();
        if (msg>0) PostMessage((IntPtr)0xffff,msg,IntPtr.Zero,IntPtr.Zero);
    }
    public void ClickThrough(bool through)
    {
        int style=GetWindowLong(source.Handle,ExStyle)|NoActivate|ToolWindow;
        SetWindowLong(source.Handle,ExStyle,through ? style|Transparent : style&~Transparent);
    }
    public bool Listen(bool on)
    {
        if(on==enabled) return true;
        var device=new Device { page=1, usage=6, flags=on ? InputSink:Remove, handle=on ? source.Handle:IntPtr.Zero };
        if(!RegisterRawInputDevices(new[]{device},1,deviceSize)) return false;
        enabled=on;
        Reset();
        return true;
    }
    void Reset()
    {
        Forget(true);
        shiftBits=0;capsDown=false;
        caps=(GetKeyState(20)&1)!=0;
    }
    void Forget(bool reset=false)
    {
        bool visible=fieldId!=null;
        epoch++;
        pending.Clear();
        lastFocus=lastWindow=IntPtr.Zero;
        watchUntil=0;
        fieldId=null;
        if(visible || reset) clear();
    }
    internal static int Normalize(int key,int scan,int flags)
    {
        if(key==16) return scan==54?161:160;
        if(key==17) return (flags&2)!=0?163:162;
        if(key==18) return (flags&2)!=0?165:164;
        if(key>=96 && key<=105) return key-48;
        switch(key)
        {
            case 106:return 56;
            case 107:return 187;
            case 108:return 188;
            case 109:return 189;
            case 110:return 190;
            case 111:return 191;
            case 226:return 220;
            default:return key;
        }
    }
    internal static string Legend(int raw,int code,bool shift,bool upper)
    {
        if(raw>=96 && raw<=105) return ((char)(48+raw-96)).ToString();
        if(raw>=106 && raw<=111) return "*+,-./"[raw-106].ToString();
        if(code>=65 && code<=90) return ((char)(code+((shift^upper)?0:32))).ToString();
        if(code>=48 && code<=57) return (shift?")!@#$%^&*(":"0123456789")[code-48].ToString();
        if(code>=112 && code<=123) return "F"+(code-111);
        switch(code)
        {
            case 8:return "⌫"; case 9:return "Tab"; case 13:return "↵";
            case 160:case 161:return "Shift"; case 162:case 163:return "Ctrl";
            case 164:case 165:return "Alt"; case 20:return "Caps"; case 27:return "Esc";
            case 32:return "Space"; case 33:return "PgUp"; case 34:return "PgDn";
            case 35:return "End"; case 36:return "Home";
            case 37:return "←"; case 38:return "↑"; case 39:return "→"; case 40:return "↓";
            case 44:return "Prt"; case 45:return "Ins"; case 46:return "Del";
            case 91:case 92:return "Win"; case 93:return "Menu"; case 144:return "Num";
            case 186:return shift?":":";"; case 187:return shift?"+":"=";
            case 188:return shift?"<":","; case 189:return shift?"_":"-";
            case 190:return shift?">":"."; case 191:return shift?"?":"/";
            case 192:return shift?"~":"\u0060"; case 219:return shift?"{":"[";
            case 220:return shift?"|":"\\"; case 221:return shift?"}":"]";
            case 222:return shift?"\"":"'";
            default:return null;
        }
    }
    static bool Press(uint kind,ushort flags) { return kind==Keyboard && (flags&1)==0; }
    [StructLayout(LayoutKind.Sequential)]
    struct GuiInfo
    {
        internal int size,flags;
        internal IntPtr active,focus,capture,menu,move,caret;
        internal int left,top,right,bottom;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")] static extern short GetKeyState(int code);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int capacity);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);

    static bool Focus(out IntPtr window,out IntPtr control)
    {
        window=Review.TestWindow;control=Review.TestControl;return control!=IntPtr.Zero;
    }
    static bool SameFocus(IntPtr window,IntPtr control)
    {
        IntPtr active,focused;
        return Focus(out active,out focused) && window==active && control==focused;
    }
    // Only inspect editability and protection metadata. Never request a name, value, or text range.
    internal static bool PlainField(AutomationElement field,uint process)
    {
        if(field==null) return false;
        var type=field.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty,true);
        if(!Equals(type,ControlType.Edit) && !Equals(type,ControlType.Document)) return false;
        if(!Equals(field.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty,true),(int)process) ||
           !Equals(field.GetCurrentPropertyValue(AutomationElement.HasKeyboardFocusProperty,true),true) ||
           !Equals(field.GetCurrentPropertyValue(AutomationElement.IsEnabledProperty,true),true) ||
           !Equals(field.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty,true),false)) return false;
        return Equals(field.GetCurrentPropertyValue(ValuePattern.IsReadOnlyProperty,true),false);
    }
    static bool CanDisplay(IntPtr window,IntPtr control,out int[] identity)
    {
        identity=null;
        try
        {
            if(!SameFocus(window,control)) return false;
            var kind=new StringBuilder(100);
            if(GetClassName(control,kind,kind.Capacity)==0) return false;
            string name=kind.ToString();
            if(name.Equals("Edit",StringComparison.OrdinalIgnoreCase) ||
                name.Equals("RichEdit",StringComparison.OrdinalIgnoreCase) ||
                name.Equals("RichEdit20A",StringComparison.OrdinalIgnoreCase) ||
                name.Equals("RichEdit20W",StringComparison.OrdinalIgnoreCase) ||
                name.Equals("RichEdit50W",StringComparison.OrdinalIgnoreCase) ||
                name.Equals("RichEditD2DPT",StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase))
            {
                const int password=0x20,readOnly=0x800,disabled=0x08000000;
                int style=GetWindowLong(control,-16);
                if(style==0 || (style&(password|readOnly|disabled))!=0) return false;
                IntPtr mask;
                // EM_GETPASSWORDCHAR also handles masking set after the window was created.
                if(SendMessageTimeout(control,0x00D2,IntPtr.Zero,IntPtr.Zero,2,32,out mask)==IntPtr.Zero || mask!=IntPtr.Zero) return false;
                identity=nativeField;
                return SameFocus(window,control);
            }
            uint owner;
            if(GetWindowThreadProcessId(control,out owner)==0 || owner==0) return false;
            var element=AutomationElement.FromHandle(control);
            if(!PlainField(element,owner)) return false;
            identity=element.GetRuntimeId();
            return identity!=null && identity.Length>0 && SameFocus(window,control);
        }
        catch(Exception) { return false; }
    }
    static bool SameField(int[] a,int[] b)
    {
        if(a==b) return true;
        if(a==null || b==null || a.Length!=b.Length) return false;
        for(int i=0;i<a.Length;i++) if(a[i]!=b[i]) return false;
        return true;
    }
    void RhythmOnly()
    {
        bool tap=pending.Count>0;
        Forget();
        if(tap) beat(-1,null);
    }
    internal void CheckFocus()
    {
        if(!display || !enabled || stopped || lastWindow==IntPtr.Zero) return;
        long now=Stopwatch.GetTimestamp();
        if(!SameFocus(lastWindow,lastFocus)) {Forget();return;}
        if(busy && now-started>=deadline) {RhythmOnly();return;}
        if(busy || pending.Count>0 || fieldId==null) return;
        // Web views and WPF can change fields without changing their Win32 handle.
        if(now<watchUntil && now-checkedAt>=Stopwatch.Frequency/10) Validate();
        if(now>=watchUntil) {lastWindow=lastFocus=IntPtr.Zero;fieldId=null;}
    }
    void Validate()
    {
        if(busy || stopped || !enabled || !display || lastWindow==IntPtr.Zero) return;
        int generation=epoch, count=pending.Count;
        IntPtr window=lastWindow,control=lastFocus;
        busy=true;started=Stopwatch.GetTimestamp();
        var dispatcher=source.Dispatcher;
        ThreadPool.QueueUserWorkItem(delegate
        {
            int[] identity;
            bool allowed=CanDisplay(window,control,out identity);
            if(dispatcher.HasShutdownStarted) return;
            dispatcher.BeginInvoke(new Action(delegate
            {
                busy=false;
                if(stopped || !enabled || !display) return;
                if(generation!=epoch)
                {
                    if(pending.Count>0) Validate();
                    return;
                }
                long now=Stopwatch.GetTimestamp();
                checkedAt=now;
                if(!allowed || now-started>=deadline || !SameFocus(window,control) ||
                   (pending.Count>0 && now-pending.Peek().Time>=deadline))
                {
                    RhythmOnly();
                    return;
                }
                if(fieldId!=null && !SameField(fieldId,identity))
                {
                    RhythmOnly();
                    return;
                }
                fieldId=identity;
                // A check only covers keys already present at its start.
                for(int i=0;i<count;i++)
                {
                    var key=pending.Dequeue();
                    string glyph=Legend(key.Raw,key.Code,key.Shift,key.Upper);
                    if(glyph!=null) beat(key.Code,glyph);
                    else beat(-1,null);
                    watchUntil=now+Stopwatch.Frequency*3/2;
                }
                if(pending.Count>0) Validate();
            }));
        });
    }
    void Input(int raw,int scan,int flags)
    {
        if(!enabled || stopped || !display) return;
        bool down=(flags&1)==0;
        int code=Normalize(raw,scan,flags);
        if(code==160 || code==161)
        {
            int bit=code==160?1:2;
            if(down) shiftBits|=bit; else shiftBits&=~bit;
        }
        if(code==20)
        {
            if(down && !capsDown) caps=!caps;
            capsDown=down;
        }
        if(!down || raw==255) return;
        IntPtr window,control;
        if(!Focus(out window,out control) || window==source.Handle)
        {
            if(lastWindow!=IntPtr.Zero) Forget();
            beat(-1,null);
            return;
        }
        if(window!=lastWindow || control!=lastFocus)
        {
            if(lastWindow!=IntPtr.Zero) Forget();
            lastWindow=window;lastFocus=control;
        }
        long now=Stopwatch.GetTimestamp();
        if(!Scene.HasKey(code))
        {
            if(!busy && fieldId==null) Forget();
            beat(-1,null);
            return;
        }
        if(pending.Count>=8 || (busy && now-started>=deadline))
        {
            Forget();beat(-1,null);return;
        }
        pending.Enqueue(new Pending {Raw=raw,Code=code,Shift=shiftBits!=0,Upper=caps,Time=now});
        Validate();
    }
    internal static bool Check()
    {
        return !Press(0,0) && !Press(1,1) && !Press(1,3) && Press(1,0) && Press(1,2) && Press(1,4);
    }
    IntPtr Handle(IntPtr hwnd,int message,IntPtr w,IntPtr data,ref bool handled)
    {
        if(message==WM_MOUSEACTIVATE) { handled=true; return (IntPtr)MA_NOACTIVATE; }
        if(message==showMessage && message!=0) { home(); handled=true; return IntPtr.Zero; }
        if(message==0x007e) screen();
        if(message==WM_INPUT && enabled)
        {
            uint length=headerSize+16;
            // No key history is written or forwarded to another process.
            Packet packet;
            uint count=GetRawInputData(data,RidInput,out packet,ref length,headerSize);
            if(count==headerSize+16 && packet.kind==Keyboard)
            {
                bool wide=IntPtr.Size==8;
                ushort flags=wide ? packet.flags64:packet.flags32;
                if(!display) {if(Press(packet.kind,flags)) beat(-1,null);}
                else Input(wide?packet.key64:packet.key32,wide?packet.scan64:packet.scan32,flags);
            }
        }
        return IntPtr.Zero;
    }
    public void Dispose()
    {
        stopped=true;
        if(!Listen(false)) Reset();
        if(!source.IsDisposed) source.RemoveHook(Handle);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Device { public ushort page,usage; public uint flags; public IntPtr handle; }
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Packet {
        [FieldOffset(0)] public uint kind;
        [FieldOffset(16)] public ushort scan32;
        [FieldOffset(18)] public ushort flags32;
        [FieldOffset(22)] public ushort key32;
        [FieldOffset(24)] public ushort scan64;
        [FieldOffset(26)] public ushort flags64;
        [FieldOffset(30)] public ushort key64;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices([In] Device[] devices,uint count,uint size);
    [DllImport("user32.dll",SetLastError=true)] static extern uint GetRawInputData(IntPtr raw,uint command,out Packet data,ref uint size,uint headerSize);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
}
