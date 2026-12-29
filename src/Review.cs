using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Reflection;
using System.Diagnostics;
using Forms=System.Windows.Forms;

internal static partial class Review
{
    static object Value(object source,string name)
    {
        return source.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public|BindingFlags.Static).GetValue(source);
    }
    static Matrix Mat(Scene s,string name) {return (Matrix)Value(s,name);}
    static void Save(string name,BitmapSource img)
    {
        var enc=new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(img));
        using(var file=File.Create(name)) enc.Save(file);
    }
    static void DefaultShots()
    {
        var s=new Scene();
        s.Step(0);
        var testArt=new DrawingVisual();
        using(var dc=testArt.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(3,0,0,3,-3*636,-3*348));
            dc.DrawDrawing((DrawingGroup)Value(s,"companion"));
            for(int x=640;x<=910;x+=20)
            {
                var lab=new FormattedText(x.ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Consolas"),6,Brushes.Teal,1);
                dc.DrawText(lab,new Point(x,350));
                dc.DrawLine(new Pen(Brushes.Teal,.15),new Point(x,358),new Point(x,520));
            }
            for(int y=360;y<=520;y+=20)
            {
                var lab=new FormattedText(y.ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Consolas"),6,Brushes.Teal,1);
                dc.DrawText(lab,new Point(638,y));
                dc.DrawLine(new Pen(Brushes.Teal,.15),new Point(648,y),new Point(910,y));
            }
            dc.Pop();
        }
        var layer=new RenderTargetBitmap(822,516,96,96,PixelFormats.Pbgra32);layer.Render(testArt);
        Save("shoulders.png",layer);
        var face=new DrawingVisual();
        using(var dc=face.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(4,0,0,4,-4*660,-4*210));
            dc.DrawDrawing((DrawingGroup)Value(s,"companion"));
            for(int x=670;x<=865;x+=10)
            {
                var lab=new FormattedText(x.ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Consolas"),5,Brushes.Teal,1);
                dc.DrawText(lab,new Point(x,211));
                dc.DrawLine(new Pen(Brushes.Teal,.12),new Point(x,218),new Point(x,330));
            }
            for(int y=220;y<=330;y+=10)
            {
                var lab=new FormattedText(y.ToString(),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Consolas"),5,Brushes.Teal,1);
                dc.DrawText(lab,new Point(660,y));
                dc.DrawLine(new Pen(Brushes.Teal,.12),new Point(670,y),new Point(866,y));
            }
            dc.Pop();
        }
        var faceMap=new RenderTargetBitmap(840,480,96,96,PixelFormats.Pbgra32);faceMap.Render(face);
        Save("face.png",faceMap);
        Save("full.png",Frames.Draw(s,1000,"#F2F1F9"));
        s.Step(1);
        s.React(Hit.Cup);
        for(int i=0;i<7;i++)
        {
            s.Step(1+i*.19);Save("cup"+i+".png",Frames.Draw(s,600,"#ECF0F7"));
        }
        s.Step(5);
        s.Stretch();s.Step(5.98);Save("stretch.png",Frames.Draw(s,680,"#E4ECF6"));
        s.Step(8.5);s.React(Hit.Horn);s.Step(9.1);
        Save("wink.png",Frames.Draw(s,520,"#E4ECF6"));
        s.Step(12);s.SelectTheme(1);s.Step(12.6);s.Pointer(12.6,.71,-.52,true,true,false);
        s.Step(12.95);
        Save("mouse.png",Frames.Draw(s,600,"#F2EDF5"));
        s.Step(16);s.SelectTheme(2);s.Step(16.5);
        Save("sea.png",Frames.Draw(s,550,"#E5F0F7"));
        s.Step(19);s.StartGame();s.Step(19.65);
        Save("game.png",Frames.Draw(s,520,"#E4ECF6"));
        s.Step(23);s.StartGame();s.Step(23.3);s.Quiet=true;
        var keys=Mat(s,"keyboardMatrix");
        s.Step(24);
        Frames.Draw(s,800,null);
        for(int i=0;i<4;i++) {
            double t=24+i*.51;
            s.Step(t);
            s.KeyPress(keys.Transform(new Point(11.5+23*(i%2==0?0:5),16+32*i))-new Vector(360,-44));
            s.KeyPress(keys.Transform(new Point(11.5+23*(i%2==0?6:11),16+32*i))-new Vector(360,-44));
            s.Step(t+.134);Save("reach"+i+".png",Frames.Draw(s,800,"#EBEDF6"));
        }
    }
    [STAThread] static int Main(string[] args)
    {
        if(args.Length==0) DefaultShots();
        else if(args[0]=="checks") Checks();
        else if(args[0]=="movie") Movie();
        else if(args[0]=="window") CheckWindow();
        else if(args[0]=="focus") CheckInput();
        return issues;
    }
    static int issues=0;
    static void Check(string label,bool ok)
    {
        Console.WriteLine((ok?"PASS  ":"FAIL  ")+label);
        if(!ok) issues++;
    }
}

internal static partial class Review
{

    static T Prop<T>(object target,string name)
    {
        return (T)target.GetType().GetProperty(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).GetValue(target,null);
    }
    static Point AtSize(Point world,double width) {return new Point((world.X-360)*width/800,(world.Y+44)*width/800);}
    static Point Target(Scene s,int id)
    {
        return Scene.KeyPoint(id);
    }
    static Point Tip(object hand,double now)
    {
        return (Point)hand.GetType().GetMethod("Tip").Invoke(hand,new object[]{now,false});
    }
    static void Checks()
    {
        Scene s=new Scene();
        var rh=Value(s,"right");var lh=Value(s,"left");
        var path=new HashSet<int>();
        double now=0;
        Check("orientation",Scene.KeyCenter(32).Y<Scene.KeyCenter(90).Y && Scene.KeyCenter(90).Y<Scene.KeyCenter(65).Y && Scene.KeyCenter(65).Y<Scene.KeyCenter(87).Y && Scene.KeyCenter(87).Y<Scene.KeyCenter(49).Y && Scene.KeyCenter(81).X>Scene.KeyCenter(87).X);
        foreach(int w in new[]{206,266,336,420,525,650})
        {
            s.Measure(new Size(w,.9*w));
            s.Arrange(new Rect(0,0,w,.9*w));s.UpdateLayout();
            bool hit=true,sync=true;
            foreach(var cap in Scene.Caps)
            {
                int id=cap.Code;
                var dest=Target(s,id);
                var p=AtSize(dest,w);
                now+=.42;
                s.Step(now);
                if(s.Spot(p)!=Hit.Keys) {hit=false; Console.WriteLine("miss "+w+" "+id+" "+s.Spot(p));}
                s.KeyPress(p);
                object hand=Prop<double>(lh,"Contact")>Prop<double>(rh,"Contact")?lh:rh;
                double contact=Prop<double>(hand,"Contact");
                Point point=Tip(hand,contact);
                path.Add(Prop<int>(hand,"Key"));
                if((point-dest).Length>.001 || Prop<int>(hand,"Key")!=id || contact<=now) {sync=false; Console.WriteLine("miss contact "+id+" "+point);}
                foreach(double x in new[]{-.46,0,.46})
                {
                    var near=cap.Center + new Vector(x*cap.Width,0);
                    if(Scene.KeyAt(near)!=id) sync=false;
                }
            }
            Check("all clickable at "+w,hit);
            Check("contact and both edges "+w,sync);
        }
        Check(path.Count+" unique clickable keys",path.Count==86);
        Check("letter and case",Pulse.Legend(87,87,false,false)=="w" && Pulse.Legend(87,87,true,false)=="W" && Pulse.Legend(87,87,false,true)=="W" && Pulse.Legend(87,87,true,true)=="w");
        Check("shifted symbols",Pulse.Legend(49,49,true,false)=="!" && Pulse.Legend(191,191,true,false)=="?" && Pulse.Legend(222,222,true,false)=="\"" && Pulse.Legend(186,186,false,false)==";");
        Check("modifiers and keypad",Pulse.Normalize(16,54,0)==161 && Pulse.Normalize(17,0,2)==163 && Pulse.Normalize(98,0,0)==50 && Pulse.Legend(106,56,false,false)=="*");
        var emitter=new Scene();
        emitter.Step(0);
        emitter.PlayKey(0,87,"w");emitter.Step(.35);
        Check("one visible glyph",emitter.PopCount==1);
        Save("pop-w.png",Frames.Draw(emitter,640,"#E6E9F5"));
        foreach(var c in "asd") {
            double t=emitter.Time+.113;emitter.Step(t);emitter.PlayKey(t,(int)char.ToUpperInvariant(c),c.ToString());
        }
        emitter.Step(.844);Save("pop-wasd.png",Frames.Draw(emitter,640,"#E6E9F5"));
        Check("four letters overlap in time",emitter.PopCount==4);
        emitter.Step(1.96);Check("animation expires",emitter.PopCount==0);
        Check("hands release previous key codes",Prop<int>(Value(emitter,"left"),"Key")==-1 && Prop<int>(Value(emitter,"right"),"Key")==-1);
        for(int i=0;i<100;i++){emitter.Step(2+i*.027);emitter.PlayKey(emitter.Time,87,"w");}
        Check("bounded pop count",emitter.PopCount<=8 && emitter.PopCount>0);
        Check("repeated input does not drift",(double)Value(emitter,"nextPop")-emitter.Time<.21);
        emitter.ShowKeys=false;
        Check("disable clears",emitter.PopCount==0);
        emitter.PlayKey(5,87,"w");Check("disabled pop",emitter.PopCount==0);
        emitter.ShowKeys=true;
        emitter.PlayKey(5.1,87,"w");emitter.Pause(true);
        Check("pause clears",emitter.PopCount==0);
        bool paired=true,ordered=true;
        var fast=new Scene();
        for(int i=0;i<7;i++)
        {
            int code=new int[]{160,87,65,83,68,78,13}[i];
            fast.PlayKey(0,code,Pulse.Legend(code,code,i==1,false));
        }
        double before=-1;
        foreach(var pending in (System.Collections.IEnumerable)Value(fast,"pops"))
        {
            double time=(double)Value(pending,"At");
            int id=(int)Value(pending,"Code");
            fast.Step(time);
            var h=Value(fast,Target(fast,id).X>=748?"right":"left");
            paired&=Prop<int>(h,"Key")==id && (Tip(h,time)-Target(fast,id)).Length<.001;
            ordered&=time>before;
            before=time;
        }
        Check("seven simultaneous inputs land at the intended keys",paired);
        Check("chronological pop and contact times",ordered && before<.5);
        var normal=new Scene();
        bool labels=true;
        foreach(var cap in Scene.Caps)
        {
            string glyph=Pulse.Legend(cap.Code,cap.Code,false,false);
            if(String.IsNullOrEmpty(glyph)) {labels=false;continue;}
            normal.Step(normal.Time+.5);normal.PlayKey(normal.Time,cap.Code,glyph);
        }
        Check("legend for every key",labels);
        path.Clear();int lastL=-1,lastR=-1;bool repeat=false;
        for(int i=0;i<600;i++)
        {
            now+=.116;
            s.Tap(now);s.Step(now);
            bool isRight=Prop<double>(lh,"Contact")<Prop<double>(rh,"Contact");
            var h=isRight?rh:lh;
            int key=Prop<int>(h,"Key");
            path.Add(key);
            if(key==(isRight?lastR:lastL)) repeat=true;
            if(isRight) lastR=key;else lastL=key;
        }
        Check("variety in 600 keyboard beats: "+path.Count+" unique",path.Count>=31 && !repeat);
        s.Step(now+=2.4);
        s.Pointer(now,.5,-.2,true,true,false);
        s.Step(now+=.3);
        Check("mouse approach",(double)Value(s,"mouseMix")>.9);
        s.Tap(now);s.Step(now+=.39);
        Check("typing takes priority",s.Typing && (double)Value(s,"mouseMix")<.07);
        s.Step(now+=2);s.FollowMouse=false;
        s.Pointer(now,.9,.8,true,true,true);s.Step(now+=.2);
        Check("mouse follow off", (double)Value(s,"mouseMix")==0);
        s.FollowMouse=true;
        s.Hold(Hit.Head);s.Step(now+=.8);
        Check("head hold", (Gesture)Value(s,"gesture")==Gesture.Cuddle);
        s.Hold(Hit.Wing);s.Step(now+=.8);
        Check("wing hold",(Gesture)Value(s,"gesture")==Gesture.Flutter);
        s.Hold(Hit.Screen);
        var screen=Mat(s,"screenMatrix");
        bool game=s.Playing;
        for(int i=0;i<5;i++) {
            s.Step(now+=.55);
            var star=s.Spot(AtSize(screen.Transform(s.StarPosition()),650));
            game&=star==Hit.Star;s.React(star); game&=s.Score==i+1;
        }
        Check("five stars + finish",game&&!s.Playing);
        s.StartGame();s.Tap(now);s.Step(now+=.1);
        Check("typing exits game",!s.Playing && s.Typing);
        s.Pause(true);s.Pointer(now,1,1,true,true,true);s.Tap(now);s.Step(now+=2);
        Check("pause ignores keyboard and pointer",s.Paused && s.Asleep && !s.Typing && (double)Value(s,"mouseMix")==0);
        s.Pause(false); var acts=new HashSet<Gesture>();
        for(int i=1;i<=86;i++) {s.Step(now+=1);acts.Add((Gesture)Value(s,"gesture"));}
        Check("idle gesture variety including rest "+acts.Count,acts.Count>=8);
        Check("idle sleep",s.Asleep);
        s.Tap(now);s.Step(now+=.2);Check("keyboard wakes",!s.Asleep);
        bool visual=true;
        foreach(var region in new[]{Hit.Head,Hit.Wing,Hit.Cup,Hit.Mouse,Hit.Cloud,Hit.Screen,Hit.Horn,Hit.Keys,Hit.Body}) {
            s.React(region);
            for(int i=0;i<8;i++)
            {
                s.Step(now+=.36);
                var frame=Frames.Draw(s,420,null);
                byte[] bytes=new byte[4*frame.PixelWidth*frame.PixelHeight];frame.CopyPixels(bytes,frame.PixelWidth*4,0);
                visual&=bytes[3]==0&&bytes[bytes.Length-1]==0;
            }
        }
        Check("interactive states render with transparent corners",visual);
        foreach(int state in new[]{0,1,2})
        {
            var actor=new Scene();
            actor.Measure(new Size(800,720)); actor.Arrange(new Rect(0,0,800,720));
            actor.Step(0);
            if(state==0) actor.React(Hit.Cup);
            if(state==1) actor.Stretch();
            if(state==2) actor.Pointer(.65,.8,.2,true,false,false);
            actor.Step(1);
            actor.KeyPress(AtSize(Target(actor,87),800));
            var hand=Value(actor,"right");
            double contact=Prop<double>(hand,"Contact");
            var light=hand.GetType().GetMethod("Light");
            double early=(double)light.Invoke(hand,new object[]{1.06});
            actor.Step(contact);
            var at=Tip(hand,contact);
            bool good=(at-Target(actor,87)).Length<.001 && early==0 && (double)Value(actor,"mouseMix")<.01;
            if(state<2) good&=contact>=1.26 && !Prop<bool>(actor,"Acting");
            else good&=contact<1.14;
            Check("transition "+new[]{"cup","stretch","mouse"}[state]+" contact at "+contact,good);
            actor.Tap(contact+.15);
            actor.Step(contact+.32);
            Check("ordinary typing cadence restored "+state,Prop<double>(Value(actor,"left"),"Contact")<contact+.29);
        }
        var sw=Stopwatch.StartNew();
        for(int i=0;i<120;i++) {
            s.Step(now+=.02); if(i%6==0)s.Tap(now);
            Frames.Draw(s,336,null);
        }
        Console.WriteLine("120 software-rendered frames at standard size: "+sw.ElapsedMilliseconds+"ms");
    }
    const int Side=480;
    const string Background="#E3EBF4";
    static readonly int[] cache=new int[1<<21];
    static readonly int[] noise={-3,1,-2,3,2,-1,1,-2,-2,2,-3,2,3,-1,2,0};
    static byte[] previous;
    static readonly List<byte[]> expected=new List<byte[]>();
    static BitmapSource Indexed(BitmapSource source,BitmapPalette pal)
    {
        int w=source.PixelWidth,h=source.PixelHeight;
        var pixels=new byte[w*h*4];
        var index=new byte[w*h];
        source.CopyPixels(pixels,w*4,0);
        var colors=pal.Colors;
        for(int i=0;i<index.Length;i++)
        {
            int r=pixels[4*i+2],g=pixels[4*i+1],b=pixels[4*i];
            if(r!=227 || g!=235 || b!=244)
            {
                int m=noise[(i%4)+4*((i/w)%4)];
                r=Math.Max(0,Math.Min(255,r+m));
                g=Math.Max(0,Math.Min(255,g+m));
                b=Math.Max(0,Math.Min(255,b+m));
            }
            int key=(r>>1)*16384+(g>>1)*128+(b>>1);
            int best=cache[key]-1;
            if(best<0)
            {
                int dist=int.MaxValue;
                for(int j=0;j<colors.Count-1;j++)
                {
                    int dr=colors[j].R-r,dg=colors[j].G-g,db=colors[j].B-b;
                    int test=dr*dr*3+dg*dg*4+db*db*2;
                    if(test<dist) {dist=test;best=j;}
                }
                cache[key]=best+1;
            }
            index[i]=(byte)best;
        }
        var original=(byte[])index.Clone();
        expected.Add(original);
        if(previous!=null)
            for(int i=0;i<index.Length;i++) if(previous[i]==index[i]) index[i]=(byte)(colors.Count-1);
        previous=original;
        return BitmapSource.Create(w,h,96,96,PixelFormats.Indexed8,pal,index,w);
    }
    static BitmapFrame Frame(BitmapSource src,int delay,BitmapPalette palette)
    {
        var data=new BitmapMetadata("gif");
        data.SetQuery("/grctlext/Delay",(ushort)delay);
        data.SetQuery("/grctlext/Disposal",(byte)1);
        data.SetQuery("/grctlext/TransparencyFlag",true);
        data.SetQuery("/grctlext/TransparentColorIndex",(byte)(palette.Colors.Count-1));
        var compressed=Indexed(src,palette);
        return BitmapFrame.Create(compressed,null,data,null);
    }
    static void Movie()
    {
        var actor=new Scene();
        var output=new GifBitmapEncoder();
        var first=Frames.Draw(actor,Side,Background);
        var choices=new System.Collections.Generic.List<Color>(new BitmapPalette(first,230).Colors);
        foreach(string hex in new[]{"#E3EBF4","#FF91B3","#FFE087","#93E9FF","#E7B9FF","#FECAC1","#FFEBDD","#553867","#FDE7DC","#FFFFFF","#BEACC5","#C1AFC8","#C3B2CA","#C6B4CD","#C9B7D0","#CCBAD3","#CFBDD6","#D2C0D9","#D5C3DC","#D8C6DF","#DBC9E2","#DECCE5","#FBE0D4","#FFDECE","#F7CAD0"})
            choices.Add((Color)ColorConverter.ConvertFromString(hex));
        choices.Add(Colors.Transparent);
        var palette=new BitmapPalette(choices);

        actor.Quiet=true;
        int[] when={5,31,32,57,60,63,66,88,91,94,97,100,104,128,131,134,137,138,143,166,169,172,175};
        int[] code={87,160,87,87,65,83,68,78,73,72,65,79,32,49,50,51,160,49,13,37,38,40,39};
        for(int i=0;i<233;i++)
        {
            double t=i*.05;
            int index=Array.IndexOf(when,i);
            if(index>=0) {
                int k=code[index];
                actor.PlayKey(t,k,Pulse.Legend(k,k,i==32 || i==138,false));
            }
            if(i>=198 && i<=212) actor.Pointer(t,.93*Math.Sin((i-197)*.26),.75*Math.Cos((i-197)*.25),true,i==204,i==209);
            actor.Step(t);
            var shot=Frames.Draw(actor,Side,Background);
            output.Frames.Add(Frame(shot,5,palette));
        }
        using(var buffer=new MemoryStream())
        {
            output.Save(buffer);
            var raw=buffer.ToArray();
            var offset=(raw[10]&128)!=0 ? 13+3*(2<<(raw[10]&7)):13;
            byte[] loop={33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0};
            using(var stream=File.Create(@"compact.gif"))
            {
                stream.Write(raw,0,offset); stream.Write(loop,0,loop.Length); stream.Write(raw,offset,raw.Length-offset);
            }
        }
        using(var stream=File.OpenRead(@"compact.gif"))
        {
            var gif=new GifBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnDemand);
            Console.WriteLine("GIF frames: "+gif.Frames.Count+" bytes: "+stream.Length);
            bool same=true;
            var buffer=new byte[Side*Side*9/10*4];
            var current=new byte[buffer.Length];
            for(int f=0;f<gif.Frames.Count;f++)
            {
                var frame=gif.Frames[f];
                var one=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
                one.CopyPixels(current,Side*4,0);
                for(int i=0;i<current.Length;i+=4)
                {
                    if(current[i+3]!=0) Buffer.BlockCopy(current,i,buffer,i,4);
                    Color c=choices[expected[f][i/4]];
                    same&=c.B==buffer[i] && c.G==buffer[i+1] && c.R==buffer[i+2] && buffer[i+3]==255;
                }
                if(f==37 || f==69 || f==104 || f==146 || f==201 || f==230)
                    Save("check"+f+".png",BitmapSource.Create(Side,Side*9/10,96,96,PixelFormats.Bgra32,null,buffer,Side*4));
            }
            Check("decoded pixels equal reference for every frame",same);
        }
    }


    static void Set(object obj,string name,object val)
    {
        obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(obj,val);
    }
    static void Call(object obj,string name,params object[] args)
    {
        obj.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,args);
    }
    static bool WaitFor(Func<bool> condition,int ms)
    {
        var watch=Stopwatch.StartNew();
        do
        {
            Forms.Application.DoEvents();
            if(condition()) return true;
            System.Threading.Thread.Sleep(2);
        } while(watch.ElapsedMilliseconds<ms);
        return condition();
    }
    internal static IntPtr TestWindow,TestControl;
    static void CheckInput()
    {
        using(var form=new Forms.Form{ShowInTaskbar=false,FormBorderStyle=Forms.FormBorderStyle.None,Opacity=0,Width=200,Height=120})
        using(var source=new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Test"){Width=1,Height=1,WindowStyle=0}))
        {
            var edit=new Forms.TextBox();
            var password=new Forms.TextBox{Top=28,UseSystemPasswordChar=true};
            var button=new Forms.Button{Top=56};
            var other=new Forms.TextBox{Top=84};
            form.Controls.AddRange(new Forms.Control[]{edit,password,button,other});
            TestWindow=form.Handle;
            Action<Forms.Control> focus=delegate(Forms.Control c){TestControl=c.Handle;};
            focus(edit);
            int shown=0,rhythm=0,clears=0;
            bool upper=false,lower=false,bang=false,shift=false;
            using(var input=new Pulse(source.Handle,delegate(int code,string symbol){
                if(code<0) rhythm++;
                else
                {
                    shown++;
                    upper|=code==87 && symbol=="W";
                    lower|=code==87 && symbol=="w";
                    bang|=code==49 && symbol=="!";
                    shift|=code==160 && symbol=="Shift";
                }
            },delegate{},delegate{},delegate{clears++;}))
            {
                // No input registration or OS keystrokes. Invoke only with fixed test inputs.
                Set(input,"enabled",true);Set(input,"caps",false);
                Action<int,int,int> press=delegate(int key,int scan,int flags){Call(input,"Input",key,scan,flags);};
                Func<bool> idle=delegate{return !(bool)Value(input,"busy");};
                press(87,17,0);
                Check("native editable field shows lowercase",WaitFor(idle,700) && shown==1 && lower);
                press(16,42,0);press(87,17,0);press(49,2,0);press(16,42,1);press(87,17,0);
                Check("fast Shift + W, symbol and release keep order",WaitFor(idle,700) && shown==5 && upper && shift && bang);
                int before=clears;
                edit.PasswordChar='*';
                Set(input,"checkedAt",Stopwatch.GetTimestamp()-Stopwatch.Frequency);
                input.CheckFocus();
                Check("mask on same control clears without typing",WaitFor(idle,700) && clears>before);
                edit.PasswordChar='\0';focus(edit);press(87,17,0);
                WaitFor(idle,700);before=clears;
                focus(other);input.CheckFocus();
                Check("changing focus clears",clears>before);
                int n=shown;
                focus(password);press(87,17,0);
                Check("native password only animates",WaitFor(idle,700) && shown==n && rhythm>0);
                edit.PasswordChar='*';focus(edit);press(87,17,0);
                Check("dynamic masking denied",WaitFor(idle,700) && shown==n);
                edit.PasswordChar='\0';edit.ReadOnly=true;focus(edit);press(87,17,0);
                Check("read only denied",WaitFor(idle,700) && shown==n);
                focus(button);press(87,17,0);
                Check("non-editable control denied",WaitFor(idle,2200) && shown==n);
                focus(other);press(87,17,0);focus(password);input.CheckFocus();
                Check("change while pending drops pending animation",WaitFor(idle,700) && shown==n);
                focus(other);press(87,17,0);input.Display=false;input.Display=true;
                Check("turning off discards pending animation",WaitFor(idle,700) && shown==n);
                focus(other);press(87,17,0);
                Set(input,"started",Stopwatch.GetTimestamp()-Stopwatch.Frequency);input.CheckFocus();
                Check("timeout suppresses pending animation",WaitFor(idle,700) && shown==n);
                Set(input,"caps",false);press(87,17,0);
                Check("valid input recovers",WaitFor(idle,700) && shown==n+1);
                Set(input,"enabled",false);
                TestWindow=TestControl=IntPtr.Zero;
            }
            form.Close();
        }
    }
    static void CheckWindow()
    {
        var app=new Application();
        var w=new Pet {Left=-4400,Top=-5000,Opacity=0};
        bool tested=false;
        w.ContentRendered+=delegate
        {
            if(tested) return;
            tested=true;
            try
            {
                var a=w.View;
                var mouse=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left);
                mouse.RoutedEvent=UIElement.MouseLeftButtonUpEvent;
                var page=w.BuildMenu();
                var labels=new List<string>();
                foreach(var entry in page.Items)
                {
                    var item=entry as System.Windows.Controls.MenuItem;
                    if(item!=null) labels.Add(item.Header.ToString());
                }
                Check("menu actions",labels.Contains("一起玩")&&labels.Contains("摘星星")&&labels.Contains("跟随鼠标")&&labels.Contains("显示器贴纸"));
                Call(w,"ToggleFollow"); Call(w,"Frame");
                Check("follow opt-out",!a.FollowMouse && !(bool)Value(w,"pointerReady"));
                Call(w,"ToggleFollow");Call(w,"Frame");Check("resume mouse",a.FollowMouse && (bool)Value(w,"pointerReady"));
                Set(w,"pressed",true);Set(w,"pressedAt",-1.0);Set(w,"pressRegion",Hit.Head);
                Call(w,"Frame");
                double start=(double)Value(a,"start");
                Check("hold fires",(Gesture)Value(a,"gesture")==Gesture.Cuddle && (bool)Value(w,"held"));
                Call(w,"Frame"); Call(w,"EndPress",w,mouse);
                Check("hold release is not a second click",start==(double)Value(a,"start") && !(bool)Value(w,"pressed"));
                Set(w,"pressed",true);Set(w,"dragging",true);Set(w,"pressRegion",Hit.Screen);
                Call(w,"Frame");Call(w,"EndPress",w,mouse);
                Check("drag does not select or start game",!a.Playing && a.Theme==0);
                Set(w,"pressed",true);Set(w,"pressRegion",Hit.Screen);Set(w,"pressedAt",a.Time);
                Call(w,"EndPress",w,mouse);Check("simple click changes decal",a.Theme==1);
                Set(w,"pressed",true);Set(w,"pressRegion",Hit.Screen);Set(w,"pressedAt",-1.0);
                Call(w,"Frame");Call(w,"EndPress",w,mouse);Check("hold starts game",a.Playing);
                Set(w,"pressed",true);Set(w,"pressRegion",Hit.Keys);Set(w,"pressedAt",a.Time);
                Set(w,"pressPosition",AtSize(Target(a,87),a.ActualWidth));
                Call(w,"EndPress",w,mouse);Check("manual key press has exact target",Prop<int>(Value(a,"right"),"Key")==87 && a.Typing && !a.Playing);
                Check("click echoes",a.PopCount==1);w.ToggleKeys();Check("tray and window off",!a.ShowKeys && !w.Sensor.Display && a.PopCount==0);w.ToggleKeys();
                w.TogglePause();Call(w,"Frame");Call(w,"Beat",87,"w");
                Check("pause disables pointer and keys",a.Paused && !a.Typing && !(bool)Value(w,"pointerReady"));
                w.TogglePause();w.ToggleVisible();
                Check("hidden window stops animation",!((System.Windows.Threading.DispatcherTimer)Value(w,"frames")).IsEnabled && !w.Sensor.Connected);
                w.ToggleVisible();Check("unhide restarts clock",((System.Windows.Threading.DispatcherTimer)Value(w,"frames")).IsEnabled && w.Sensor.Connected);
            }
            catch(Exception e){Console.WriteLine(e.ToString());issues++;}
            finally { w.Close(); }
        };
        app.Run(w);
    }
}
