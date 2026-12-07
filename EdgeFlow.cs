using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace EdgeFlow {
    internal static class Program {
        [STAThread] static void Main(string[] args) {
            if(Array.IndexOf(args,"--self-test")>=0){Environment.ExitCode=SelfTest.Run();return;}
            bool first;
            using (Mutex mutex = new Mutex(true, "Local\\EdgeFlow.TouchGesture.V1", out first)) {
                if (!first) { MessageBox.Show("EdgeFlow is already running. Look for its icon in the system tray.", "EdgeFlow"); return; }
                Native.EnableDpi();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                try {using (App app = new App(Array.IndexOf(args,"--settings")>=0)) { Application.Run(app); }}
                catch(Exception ex){try{string dir=Path.GetDirectoryName(Config.PathName);Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"last-error.txt"),DateTime.Now.ToString("s")+"  "+ex.GetType().FullName);}catch{} MessageBox.Show("EdgeFlow stopped safely after an unexpected error. Restart EdgeFlow. Error type: "+ex.GetType().Name,"EdgeFlow");}
            }
        }
    }
    internal static class Native {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p,uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint x,out uint y);
        internal static double MonitorScale(Rectangle b){try{uint x,y;IntPtr m=MonitorFromPoint(new Point(b.Left+b.Width/2,b.Top+b.Height/2),2);if(GetDpiForMonitor(m,0,out x,out y)==0&&x>=48&&x<=480)return x/96.0;}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}return 1;}
        internal static void EnableDpi() { try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (EntryPointNotFoundException) {} SetProcessDPIAware(); }
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll")] internal static extern int GetSystemMetrics(int index);
        internal static string TouchStatus(){int d=GetSystemMetrics(94);return (d&0x80)!=0&&(d&3)!=0?"Windows reports a ready touchscreen.":"Windows has not reported a ready touchscreen (detection is advisory).";}
        internal static bool PointerCancelled(uint id){POINTER_INFO info;return GetPointerInfo(id,out info)&&(info.flags&0x8000)!=0;}
        [DllImport("user32.dll")] internal static extern bool GetPointerType(uint id, out uint type);
        [StructLayout(LayoutKind.Sequential)] internal struct POINTER_INFO {public uint type,id,frame,flags;public IntPtr source,target;public Point pixel,himetric,pixelRaw,himetricRaw;public uint time,history;public int input;public uint key;public ulong performance;public uint button;}
        [DllImport("user32.dll")] internal static extern bool GetPointerInfo(uint id,out POINTER_INFO info);
        internal static bool ContactDown(uint id){POINTER_INFO info;return GetPointerInfo(id,out info)&&(info.flags&4)!=0&&(info.flags&0x8000)==0;}
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(IntPtr hwnd, int command);
        [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int Left, Top, Right, Bottom; }
        internal static bool ModifiersHeld() { foreach(int key in new int[]{0x10,0x11,0x12,0x5B,0x5C}) if ((GetAsyncKeyState(key)&0x8000)!=0) return true; return false; }
        internal static string WindowClass(IntPtr hwnd) { StringBuilder b=new StringBuilder(256);GetClassName(hwnd,b,b.Capacity);return b.ToString(); }
        internal static string ProcessName(IntPtr hwnd) { uint pid;GetWindowThreadProcessId(hwnd,out pid);try { using(Process p=Process.GetProcessById((int)pid)) return p.ProcessName.ToLowerInvariant(); } catch { return ""; } }
        static readonly uint OwnPid=(uint)Process.GetCurrentProcess().Id;
        internal static bool SafeTarget(IntPtr hwnd) {
            if(hwnd==IntPtr.Zero || !IsWindow(hwnd) || IsIconic(hwnd) || hwnd!=GetForegroundWindow() || hwnd==GetShellWindow() || hwnd==GetDesktopWindow())return false;
            uint pid;GetWindowThreadProcessId(hwnd,out pid);if(pid==0 || pid==OwnPid)return false;
            string cls=WindowClass(hwnd);return cls!="Shell_TrayWnd" && cls!="Shell_SecondaryTrayWnd" && cls!="Progman" && cls!="WorkerW";
        }
        internal static bool Minimize(IntPtr hwnd) { return SafeTarget(hwnd) && !ModifiersHeld() && WindowClass(hwnd)!="#32770" && (GetWindowLong(hwnd,-16)&0x00020000)!=0 && ShowWindowAsync(hwnd,6); }
        [DllImport("user32.dll", SetLastError=true)] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll", SetLastError=true)] static extern uint SendInput(uint count, INPUT[] inputs, int size);
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }
        [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
        [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public UIntPtr extra; }
        static INPUT Key(ushort vk, uint flags) { INPUT i = new INPUT(); i.type=1; i.u.ki.vk=vk; i.u.ki.flags=flags; return i; }
        static INPUT[] Chord(params ushort[] vk) {
            INPUT[] keys=new INPUT[vk.Length*2];
            for(int i=0;i<vk.Length;i++) {uint ext=(vk[i]>=0x25&&vk[i]<=0x28)||vk[i]==0x5B||vk[i]==0xA6||vk[i]==0xA7?1u:0u;keys[i]=Key(vk[i],ext);keys[keys.Length-1-i]=Key(vk[i],ext|2);}
            return keys;
        }
        internal static bool Send(string action) {
            if(ModifiersHeld())return false;
            INPUT[] keys;
            switch(action) {
                case "Go back":keys=Chord(0x12,0x25);break;
                case "Go forward":keys=Chord(0x12,0x27);break;
                case "Browser Back":keys=Chord(0xA6);break;
                case "Browser Forward":keys=Chord(0xA7);break;
                case "Show desktop":keys=Chord(0x5B,0x44);break;
                case "Task view":keys=Chord(0x5B,0x09);break;
                case "Switch app":keys=Chord(0x12,0x09);break;
                case "Quick settings":keys=Chord(0x5B,0x41);break;
                case "Notifications":keys=Chord(0x5B,0x4E);break;
                case "Screenshot":keys=Chord(0x5B,0x10,0x53);break;
                case "Clipboard history":keys=Chord(0x5B,0x56);break;
                case "File Explorer":keys=Chord(0x5B,0x45);break;
                case "Lock computer":keys=Chord(0x5B,0x4C);break;
                case "Close window":keys=Chord(0x12,0x73);break;
                default:return false;
            }
            uint sent=SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(INPUT)));
            if(sent>0&&sent<keys.Length){int n=keys.Length/2;for(int i=n;i<keys.Length;i++)SendInput(1,new INPUT[]{keys[i]},Marshal.SizeOf(typeof(INPUT)));}
            return sent==keys.Length;
        }
        internal static bool ResizeWindow(IntPtr hwnd,bool maximize) {return SafeTarget(hwnd)&&!ModifiersHeld()&&(!maximize||(GetWindowLong(hwnd,-16)&0x00010000)!=0)&&ShowWindowAsync(hwnd,maximize?3:9);}

    }
    // UI Automation is deliberately queried on a worker thread. No navigation
    // result is inferred from SendInput's return value (it only reports injection).
    internal static class GestureGate {
        static int generation;
        static readonly Stopwatch clock=Stopwatch.StartNew();
        static long last=-1000;
        internal static int NewContact(){return Interlocked.Increment(ref generation);}
        internal static bool Current(int token){return Interlocked.CompareExchange(ref generation,0,0)==token;}
        internal static bool Accept(int token){return AcceptAt(token,clock.ElapsedMilliseconds);}
        internal static bool AcceptAt(int token,long now){if(!Current(token)||now-last<220)return false;last=now;return true;}
    }
    internal static class SmartBack {
        static int busy;
        static readonly string[] Names={"Back","Go back","Go Back","Navigate back","Navigate Back","Back (Alt+Left)","Back (Alt+Left Arrow)","Go back (Alt+Left)","Go back (Alt+Left Arrow)","Go back one page","Go back one page (Alt+Left Arrow)","Back button"};
        static readonly string[] Ids={"BackButton","backButton","Back","back","back_button","BrowserBackButton","NavigationBackButton","PART_BackButton","NavigationViewBackButton"};
        sealed class Result { internal AutomationElement Button; internal bool Disabled, Reliable; }
        static bool NavigationApp(string proc,string cls) {
            return proc=="chrome"||proc=="msedge"||proc=="firefox"||proc=="brave"||proc=="opera"||proc=="vivaldi"||proc=="waterfox"||proc=="librewolf"||proc=="arc"||proc=="floorp"||proc=="zen"||cls=="CabinetWClass"||cls=="ExploreWClass";
        }
        static bool InsideContent(AutomationElement e) {
            // Reject web page and file-list controls rather than mistaking them for the app's Back button.
            TreeWalker walker=TreeWalker.ControlViewWalker;
            for(int i=0;i<18;i++) {
                e=walker.GetParent(e);if(e==null)return false;
                ControlType type=e.Current.ControlType;
                if(type==ControlType.Document || type==ControlType.List || type==ControlType.DataGrid || type==ControlType.Tree || type==ControlType.Edit || type==ControlType.Table)return true;
                if(type==ControlType.Window)return false;
            }
            return true;
        }
        static Result Inspect(IntPtr target) {
            Result r=new Result();Native.RECT bounds;
            if(!Native.GetWindowRect(target,out bounds))return r;
            AutomationElement root=AutomationElement.FromHandle(target);if(root==null)return r;
            List<Condition> matches=new List<Condition>();
            foreach(string name in Names)matches.Add(new PropertyCondition(AutomationElement.NameProperty,name,PropertyConditionFlags.IgnoreCase));
            foreach(string id in Ids)matches.Add(new PropertyCondition(AutomationElement.AutomationIdProperty,id,PropertyConditionFlags.IgnoreCase));
            Condition filter=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new OrCondition(matches.ToArray()));
            AutomationElementCollection found=root.FindAll(TreeScope.Descendants,filter);
            r.Reliable=true;
            for(int i=0;i<found.Count;i++) {
                AutomationElement e=found[i];
                try {
                    AutomationElement.AutomationElementInformation info=e.Current;
                    if(info.IsOffscreen)continue;
                    System.Windows.Rect box=info.BoundingRectangle;
                    // Navigation controls are normally in the upper-left app chrome.
                    if(box.IsEmpty || box.Width<=0 || box.Height<=0 || box.Left<bounds.Left-12 || box.Top<bounds.Top-12 || box.Top>bounds.Top+Math.Min(220,Math.Max(100,(bounds.Bottom-bounds.Top)*0.30)) || box.Left>bounds.Left+Math.Min(450,Math.Max(120,(bounds.Right-bounds.Left)*0.50)))continue;
                    if(InsideContent(e))continue;
                    if(info.IsEnabled){r.Button=e;return r;}r.Disabled=true;
                } catch(ElementNotAvailableException){r.Reliable=false;}
            }
            return r;
        }
        internal static void Begin(IntPtr target, Control owner, Action<string> report, int token) {
            if(!Native.SafeTarget(target) || Native.ModifiersHeld()){report("Smart Back: ignored unsafe or changed target.");return;}
            if(Interlocked.CompareExchange(ref busy,1,0)!=0){report("Smart Back: previous check still running.");return;}
            Stopwatch elapsed=Stopwatch.StartNew();
            Func<bool> valid=delegate{return elapsed.ElapsedMilliseconds<=1800 && !owner.IsDisposed && GestureGate.Current(token) && Native.SafeTarget(target) && !Native.ModifiersHeld();};
            ThreadPool.QueueUserWorkItem(delegate {
                string message="Smart Back: no action.";
                try {
                    string proc=Native.ProcessName(target);string cls=Native.WindowClass(target);
                    bool browser=NavigationApp(proc,cls);Result result=new Result();
                    try { result=Inspect(target); } catch(Exception) { result.Reliable=false; }
                    // A slow accessibility provider must not cause a delayed action in another window.
                    if(!valid())message="Smart Back: check timed out or focus changed; try again.";
                    else if(result.Button!=null) {
                        if(browser)message=valid() && Native.Send("Go back")?"Smart Back: Back shortcut sent.":"Smart Back: could not send Back.";
                        else {
                            object pattern;
                            if(result.Button.TryGetCurrentPattern(InvokePattern.Pattern,out pattern) && valid()) {
                                ((InvokePattern)pattern).Invoke();message="Smart Back: invoked Back button.";
                            } else if(valid())message=Native.Send("Go back")?"Smart Back: Back shortcut sent.":"Smart Back: could not send Back.";
                        }
                    } else if(browser && !result.Disabled) {
                        // Browser accessibility can hide its toolbar, so absence is not proof of no history.
                        message=valid() && Native.Send("Go back")?"Smart Back: Back sent (history unknown).":"Smart Back: could not send Back.";
                    } else if(result.Disabled || result.Reliable) {
                        message=valid() && Native.Minimize(target)?"Smart Back: minimize requested (no available Back button).":"Smart Back: window cannot be minimized safely.";
                    } else message="Smart Back: navigation state unavailable; no action taken.";
                } catch(Exception ex) { message="Smart Back: "+ex.GetType().Name+"; no further action."; }
                finally {
                    Interlocked.Exchange(ref busy,0);
                    try { if(!owner.IsDisposed)owner.BeginInvoke((MethodInvoker)delegate{if(!owner.IsDisposed && GestureGate.Current(token))report(message);}); } catch(InvalidOperationException){} 
                }
            });
        }
    }
    internal sealed class Config {
        internal bool Enabled=true, Visible=false, AllScreens=false, Feedback=true;
        internal int Width=12, Distance=70;
        internal int VisualHeight=240, VisualWidth=70, VisualOpacity=85;
        internal string VisualStyle="Elastic Wave";
        internal int VisualColor=Color.FromArgb(37,99,210).ToArgb();
        internal bool ActionIcons=true;
        internal static readonly string[] Styles={"Elastic Wave","Edge Glow","Rounded Panel"};
        internal string Right="Smart Back", Left="Disabled", RightHold="Show desktop", LeftHold="Disabled";
        internal int HoldMs=500;
        internal static readonly string[] Actions={"Disabled","Smart Back","Go back","Go forward","Browser Back","Browser Forward","Minimize window","Show desktop","Task view","Switch app","Maximize window","Restore window","Quick settings","Notifications","Screenshot","Clipboard history","File Explorer","Lock computer","Close window"};
        internal static string PathName { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EdgeFlow","settings.txt"); } }
        static int Limit(string s,int min,int max,int fallback) { int n; return int.TryParse(s,out n)?Math.Max(min,Math.Min(max,n)):fallback; }
        static string[] ReadSettings(){
            foreach(string path in new string[]{PathName,PathName+".bak"}){
                try {string[] lines=File.ReadAllLines(path);bool enabled=false,width=false,distance=false,right=false,left=false;
                    foreach(string line in lines){if(line=="Enabled=True"||line=="Enabled=False")enabled=true;int n;
                        if(line.StartsWith("Width=")&&int.TryParse(line.Substring(6),out n))width=true;
                        if(line.StartsWith("Distance=")&&int.TryParse(line.Substring(9),out n))distance=true;
                        if(line.StartsWith("Right=")&&Array.IndexOf(Actions,line.Substring(6))>=0)right=true;
                        if(line.StartsWith("Left=")&&Array.IndexOf(Actions,line.Substring(5))>=0)left=true;}
                    if(enabled&&width&&distance&&right&&left)return lines;
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }return new string[0];
        }
        internal static Config Load() { Config c=new Config(); try { foreach(string line in ReadSettings()) { int eq=line.IndexOf('='); if(eq<0)continue; string k=line.Substring(0,eq),v=line.Substring(eq+1); switch(k) { case "Enabled": c.Enabled=v=="True";break; case "Visible": c.Visible=v=="True";break; case "Feedback":c.Feedback=v=="True";break; case "AllScreens":c.AllScreens=v=="True";break; case "VisualHeight":c.VisualHeight=Limit(v,60,420,240);break;case "VisualWidth":c.VisualWidth=Limit(v,30,130,70);break;case "VisualOpacity":c.VisualOpacity=Limit(v,20,100,85);break;case "VisualStyle":if(Array.IndexOf(Styles,v)>=0)c.VisualStyle=v;break;case "VisualColor":int rgb;if(int.TryParse(v,out rgb))c.VisualColor=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255).ToArgb();break;case "ActionIcons":c.ActionIcons=v=="True";break;case "Width":c.Width=Limit(v,5,40,12);break; case "Distance":c.Distance=Limit(v,25,200,70);break; case "RightHold":if(Array.IndexOf(Actions,v)>=0)c.RightHold=v;break;case "LeftHold":if(Array.IndexOf(Actions,v)>=0)c.LeftHold=v;break;case "HoldMs":c.HoldMs=Limit(v,300,1000,500);break;case "Right":if(Array.IndexOf(Actions,v)>=0)c.Right=v;break; case "Left":if(Array.IndexOf(Actions,v)>=0)c.Left=v;break; } } } catch(IOException){} catch(UnauthorizedAccessException){} return c; }
        internal void Save() { Directory.CreateDirectory(Path.GetDirectoryName(PathName)); string temp=PathName+".tmp"; File.WriteAllLines(temp,new string[]{"Enabled="+Enabled,"Visible="+Visible,"Feedback="+Feedback,"AllScreens="+AllScreens,"Width="+Width,"Distance="+Distance,"Right="+Right,"Left="+Left,"RightHold="+RightHold,"LeftHold="+LeftHold,"HoldMs="+HoldMs,"VisualHeight="+VisualHeight,"VisualWidth="+VisualWidth,"VisualOpacity="+VisualOpacity,"VisualStyle="+VisualStyle,"VisualColor="+VisualColor,"ActionIcons="+ActionIcons}); if(File.Exists(PathName))File.Replace(temp,PathName,PathName+".bak");else File.Move(temp,PathName); }
    }
    internal static class VisualShape {
        internal static GraphicsPath Path(float w,float h,bool right,string style) {
            GraphicsPath p=new GraphicsPath();
            if(style=="Rounded Panel") {
                float r=Math.Min(w*.85f,h*.22f);
                p.AddLine(w,0,r,0);p.AddBezier(r,0,0,0,0,r,0,r);
                p.AddLine(0,r,0,h-r);p.AddBezier(0,h-r,0,h,r,h,r,h);p.AddLine(r,h,w,h);
            } else if(style=="Edge Glow") {
                p.AddBezier(w,0,w,h*.16f,0,h*.28f,0,h*.5f);
                p.AddBezier(0,h*.5f,0,h*.72f,w,h*.84f,w,h);
            } else {
                // Smooth tangency at edge and tip, like an elastic sheet.
                p.AddBezier(w,0,w,h*.24f,0,h*.31f,0,h*.5f);
                p.AddBezier(0,h*.5f,0,h*.69f,w,h*.76f,w,h);
            }
            p.CloseFigure();if(!right){using(Matrix m=new Matrix(-1,0,0,1,w,0))p.Transform(m);}return p;
        }
        internal static double Stretch(double t){return 1-Math.Exp(-2.2*Math.Max(0,t));}
        internal static void Icon(Graphics g,float x,float y,float scale,string action,bool specific,Color ink){
            System.Drawing.Drawing2D.GraphicsState st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            using(Pen pen=new Pen(ink,2.8f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                if(specific&&action=="Show desktop"){g.DrawRectangle(pen,-9,-7,18,13);g.DrawLine(pen,0,6,0,10);g.DrawLine(pen,-5,10,5,10);}
                else if(specific&&(action=="Task view"||action=="Switch app")){g.DrawRectangle(pen,-8,-4,14,12);g.DrawLines(pen,new PointF[]{new PointF(-4,-8),new PointF(10,-8),new PointF(10,4)});}
                else if(specific&&action=="Maximize window"){g.DrawRectangle(pen,-8,-8,16,16);g.DrawLine(pen,-3,3,5,-5);g.DrawLines(pen,new PointF[]{new PointF(0,-5),new PointF(5,-5),new PointF(5,0)});}
                else if(specific&&action=="Close window"){g.DrawLine(pen,-7,-7,7,7);g.DrawLine(pen,-7,7,7,-7);}
                else if(specific&&action=="Screenshot"){g.DrawRectangle(pen,-9,-6,18,13);g.DrawEllipse(pen,-4,-4,8,8);g.DrawLine(pen,-4,-9,4,-9);}
                else if(specific&&action=="Lock computer"){g.DrawRectangle(pen,-7,-1,14,11);g.DrawArc(pen,-5,-9,10,12,180,180);}
                else if(specific&&action=="Minimize window"){g.DrawLine(pen,0,-8,0,6);g.DrawLines(pen,new PointF[]{new PointF(-6,0),new PointF(0,6),new PointF(6,0)});}
                else {float sign=specific&&(action=="Go forward"||action=="Browser Forward")?1:-1;g.DrawLine(pen,-sign*8,0,sign*8,0);g.DrawLines(pen,new PointF[]{new PointF(sign, -7),new PointF(sign*8,0),new PointF(sign,7)});}
            }g.Restore(st);
        }
        internal static Color Ink(Color bg){return (bg.R*299+bg.G*587+bg.B*114)>150000?Color.FromArgb(25,30,40):Color.White;}
    }
    // Independent, non-activating, click-through indicator. No input handling here.
    internal sealed class SwipeIndicator:Form {
        readonly Rectangle screen; readonly bool right; readonly string action; readonly Config config; readonly double dpiScale;
        readonly System.Windows.Forms.Timer frames;
        readonly Stopwatch clock=new Stopwatch();
        double progress,goalProgress,center,goalCenter,alpha,goalAlpha,colorMix,goalColor;
        double exitProgress,exitAlpha; bool exiting,held; string shownAction; long lastTick,exitAt;
        int regionWidth=-1,regionHeight=-1;
        const int FrameMs=15,ExitMs=240;
        internal SwipeIndicator(Rectangle bounds,bool isRight,string selected,Config settings) {
            screen=bounds;right=isRight;action=shownAction=selected;config=settings;dpiScale=Native.MonitorScale(bounds);
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;Opacity=0;
            AutoScaleMode=AutoScaleMode.None;BackColor=Color.FromArgb(43,49,60);
            frames=new System.Windows.Forms.Timer();frames.Interval=FrameMs;
            frames.Tick+=delegate{Frame();};clock.Start();
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {get{CreateParams p=base.CreateParams;p.ExStyle|=0x08000000|0x00000080|0x00000020;return p;}}
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0084){m.Result=new IntPtr(-1);return;}
            if(m.Msg==0x024B||m.Msg==0x0021){m.Result=new IntPtr(3);return;}
            base.WndProc(ref m);
        }
        static double Clamp(double v){return Math.Max(0,Math.Min(1,v));}
        static double Approach(double value,double goal,double dt,double tau){return goal+(value-goal)*Math.Exp(-dt/tau);}
        static Color Blend(Color a,Color b,double t){t=Clamp(t);return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*t),(int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));}
        void StartFrames(){if(!frames.Enabled){lastTick=clock.ElapsedMilliseconds;frames.Start();}}
        internal void ResetGesture(){frames.Stop();exiting=false;progress=goalProgress=alpha=goalAlpha=colorMix=goalColor=0;Hide();Opacity=0;}
        internal void Track(Point p,int inward,int threshold,bool ready,bool holdReady,string selected) {
            if(exiting)ResetGesture();
            bool contentChanged=held!=holdReady||shownAction!=selected;
            double oldCenter=goalCenter,oldProgress=goalProgress,oldAlpha=goalAlpha,oldColor=goalColor;
            held=holdReady;shownAction=selected;goalCenter=p.Y;
            goalProgress=Clamp((double)inward/Math.Max(1,threshold));
            goalAlpha=inward<6?0:(config.VisualOpacity/100.0)*Clamp((double)inward/18);
            goalColor=ready?1:0;
            // Disarm immediately on retreat; smoothing must not imply a cancelled gesture is ready.
            if(!ready && colorMix>0){colorMix=0;Invalidate();}
            if(!Visible){if(inward<6)return;center=goalCenter;progress=0;alpha=0;Opacity=0;RenderFrame();Show();StartFrames();return;}
            if(contentChanged)Invalidate();
            if(oldCenter!=goalCenter||oldProgress!=goalProgress||oldAlpha!=goalAlpha||oldColor!=goalColor)StartFrames();
        }
        internal void Dismiss(){
            if(!Visible){ResetGesture();return;}
            if(exiting)return;
            exiting=true;exitAt=clock.ElapsedMilliseconds;exitProgress=progress;exitAlpha=alpha;
            StartFrames();
        }
        void Frame(){
            long now=clock.ElapsedMilliseconds;double dt=Math.Max(1,Math.Min(80,now-lastTick));lastTick=now;
            if(exiting){
                double t=Clamp((now-exitAt)/(double)ExitMs);double remaining=(1+6*t)*Math.Exp(-6*t)*(1-t);
                progress=exitProgress*remaining;alpha=exitAlpha*remaining;
                if(t>=1){ResetGesture();return;}
            } else {
                progress=Approach(progress,goalProgress,dt,32);center=Approach(center,goalCenter,dt,28);
                alpha=Approach(alpha,goalAlpha,dt,35);colorMix=Approach(colorMix,goalColor,dt,35);
                bool settled=Math.Abs(progress-goalProgress)<0.003 && Math.Abs(center-goalCenter)<0.35 && Math.Abs(alpha-goalAlpha)<0.008 && Math.Abs(colorMix-goalColor)<0.008;
                if(settled){progress=goalProgress;center=goalCenter;alpha=goalAlpha;colorMix=goalColor;frames.Stop();if(alpha<=0){Hide();return;}}
            }
            RenderFrame();
        }
        void RenderFrame(){
            double stretch=VisualShape.Stretch(progress)/VisualShape.Stretch(1);
            int maxW=(int)Math.Round(config.VisualWidth*dpiScale*(config.VisualStyle=="Edge Glow" ? .42:1));
            int w=Math.Min(screen.Width,Math.Max(2,(int)Math.Round(maxW*(.12+.88*stretch))));
            int h=Math.Min(screen.Height,Math.Max(4,(int)Math.Round(config.VisualHeight*dpiScale*(.40+.60*stretch))));
            int y=Math.Max(screen.Top,Math.Min(screen.Bottom-h,(int)Math.Round(center)-h/2));
            int x=right?screen.Right-w:screen.Left;
            if(Bounds!=new Rectangle(x,y,w,h))SetBounds(x,y,w,h);
            if(regionWidth!=w||regionHeight!=h){
                using(GraphicsPath path=VisualShape.Path(w,h,right,config.VisualStyle))Region=new Region(path);
                regionWidth=w;regionHeight=h;
            }
            double nextOpacity=Math.Round(Clamp(alpha)*100)/100;
            if(Math.Abs(Opacity-nextOpacity)>0.005)Opacity=nextOpacity;
            Invalidate();
        }
        protected override void Dispose(bool disposing){if(disposing&&frames!=null)frames.Dispose();base.Dispose(disposing);}
        protected override void OnPaint(PaintEventArgs e) {
            Color background=Blend(Color.FromArgb(43,49,60),held?Color.FromArgb(120,83,201):Color.FromArgb(config.VisualColor),colorMix);
            e.Graphics.Clear(background);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            float x=Width/2f,y=Height/2f;
            VisualShape.Icon(e.Graphics,x,y,(float)Math.Min(dpiScale,Width/36.0),shownAction,config.ActionIcons,VisualShape.Ink(background));
        }
    }
    internal sealed class HoldState {
        long since=-1; Point anchor; internal bool Armed {get;private set;}
        internal void Reset(){since=-1;Armed=false;}
        internal void Update(bool ready,Point p,long ms,int threshold,bool enabled){
            if(!enabled||!ready){Reset();return;}
            if(since<0||Math.Abs(p.X-anchor.X)>18||Math.Abs(p.Y-anchor.Y)>18){since=ms;anchor=p;Armed=false;}
            if(ms-since>=threshold)Armed=true;
        }
    }
    // Pure scheduling policy; no background input injection or simulated gestures.
    internal static class RecoveryPolicy {
        internal const int CheckMs=3000, IdleRefreshMs=90000, QuietMs=2500;
        internal static bool Allowed(bool enabled,bool inactive,bool suspended,bool exiting){return enabled&&!inactive&&!suspended&&!exiting;}
        internal static long RetryDelay(int failures){return Math.Min(30000,3000L*(1L<<Math.Min(4,Math.Max(0,failures-1))));}
        internal static bool CanRefresh(long now,long lastBuild,long lastTouch){return now-lastBuild>=IdleRefreshMs&&now-lastTouch>=IdleRefreshMs;}
    }
    internal static class SelfTest {
        static void Check(bool result,string name,List<string> log){log.Add((result?"PASS  ":"FAIL  ")+name);if(!result)throw new InvalidOperationException(name);}
        internal static int Run(){List<string> log=new List<string>();int result=0;try{
            HoldState h=new HoldState();Point p=new Point(80,100);
            h.Update(true,p,0,500,true);h.Update(true,p,499,500,true);Check(!h.Armed,"Hold not armed early",log);
            h.Update(true,p,500,500,true);Check(h.Armed,"Hold armed at threshold",log);
            h.Update(true,new Point(100,100),510,500,true);Check(!h.Armed,"Movement disarms hold",log);
            h.Update(true,new Point(100,100),1010,500,true);Check(h.Armed,"Hold can re-arm",log);
            h.Update(false,p,1020,500,true);Check(!h.Armed,"Retreat cancels hold",log);
            h.Update(true,p,1100,500,false);h.Update(true,p,1800,500,false);Check(!h.Armed,"Disabled hold never arms",log);
            h.Reset();Check(!h.Armed,"Reset clears hold",log);
            int a=GestureGate.NewContact(),b=GestureGate.NewContact();Check(!GestureGate.Current(a)&&GestureGate.Current(b),"New contact invalidates old token",log);
            Check(GestureGate.AcceptAt(b,1000)&&!GestureGate.AcceptAt(b,1001)&&GestureGate.AcceptAt(b,1220),"Cooldown prevents duplicate dispatch",log);
            Config c=new Config();Check(c.Right=="Smart Back"&&c.RightHold=="Show desktop","New install defaults",log);
            Check(RecoveryPolicy.Allowed(true,false,false,false),"Watchdog runs when enabled",log);
            Check(!RecoveryPolicy.Allowed(false,false,false,false),"Intentional pause prevents recovery",log);
            Check(!RecoveryPolicy.Allowed(true,true,false,false)&&!RecoveryPolicy.Allowed(true,false,true,false)&&!RecoveryPolicy.Allowed(true,false,false,true),"Lock, sleep and exit prevent recovery",log);
            Check(RecoveryPolicy.RetryDelay(1)==3000&&RecoveryPolicy.RetryDelay(2)==6000&&RecoveryPolicy.RetryDelay(100)==30000,"Retry is bounded",log);
            Check(!RecoveryPolicy.CanRefresh(90000,0,89999)&&!RecoveryPolicy.CanRefresh(89999,0,0),"Idle refresh does not interrupt recent activity",log);
            Check(RecoveryPolicy.CanRefresh(90000,0,0),"Quiet overlays receive preventative refresh",log);
            log.Add("All logic checks passed. No touchscreen or Windows action was tested.");
        }catch(Exception ex){result=1;log.Add("Stopped: "+ex.Message);}try{File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test-results.txt"),log.ToArray());}catch{return 2;}return result;}
    }
    internal sealed class EdgeWindow:Form {
        readonly bool right; readonly int distance,holdMs; readonly string action,holdAction; readonly Action<string> report;
        readonly HoldState hold=new HoldState(); Point lastPoint;
        readonly HashSet<uint> contacts=new HashSet<uint>();
        readonly SwipeIndicator indicator; readonly System.Windows.Forms.Timer watchdog;
        const int MaxGestureMs=2500;
        uint active; int token; Point origin; IntPtr target; bool cancelled; readonly Stopwatch elapsed=new Stopwatch();
        int maxVertical, maxOutward; readonly Rectangle strip;
        readonly Stopwatch activityClock=Stopwatch.StartNew(); long lastInput;
        internal long QuietFor {get{return activityClock.ElapsedMilliseconds-lastInput;}}
        internal bool Busy {get{return active!=0 || QuietFor<RecoveryPolicy.QuietMs;}}
        internal Rectangle StripBounds {get{return strip;}}
        internal bool Healthy {
            get {
                if(IsDisposed||!IsHandleCreated||!Native.IsWindow(Handle)||!Native.IsWindowVisible(Handle))return false;
                Native.RECT r;
                return Native.GetWindowRect(Handle,out r)&&r.Left==strip.Left&&r.Top==strip.Top&&r.Right==strip.Right&&r.Bottom==strip.Bottom;
            }
        }
        // Reassert only when the normal foreground app is active and multiple
        // sampled points are obscured. Never activate the strip or send input.
        internal bool NeedsRaise(){
            if((Native.GetWindowLong(Handle,-20)&8)==0)return true;
            int misses=0;foreach(int fraction in new int[]{1,2,3}){
                Point p=new Point(strip.Left+strip.Width/2,strip.Top+strip.Height*fraction/4);
                if(Native.WindowFromPoint(p)!=Handle)misses++;
            }return misses>=2;
        }
        internal bool RaiseStrip(){return Native.SetWindowPos(Handle,new IntPtr(-1),strip.X,strip.Y,strip.Width,strip.Height,0x0010|0x0040);}
        internal EdgeWindow(Rectangle bounds,bool isRight,Config config, string selected,Action<string> log) {
            right=isRight;distance=config.Distance;action=selected;holdAction=right?config.RightHold:config.LeftHold;holdMs=config.HoldMs;report=log;
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;
            BackColor=Color.FromArgb(54,130,246);Opacity=config.Visible?0.40:0.025;
            strip=new Rectangle(right?bounds.Right-config.Width:bounds.Left,bounds.Top,config.Width,bounds.Height);Bounds=strip;
            if(config.Feedback)indicator=new SwipeIndicator(bounds,right,action,config);
            watchdog=new System.Windows.Forms.Timer();watchdog.Interval=40;
            watchdog.Tick+=delegate{
                if(active==0){watchdog.Stop();return;}
                if(elapsed.ElapsedMilliseconds>MaxGestureMs || target!=Native.GetForegroundWindow() || !GestureGate.Current(token))Abort("Gesture cancelled: timeout, another contact or foreground changed.");
                else UpdateHold(lastPoint);
            };
        }
        internal void ShowStrip() { Show(); if(!RaiseStrip())throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()); }
        protected override bool ShowWithoutActivation { get {return true;} }
        protected override CreateParams CreateParams { get { CreateParams p=base.CreateParams; p.ExStyle|=0x08000000|0x00000080; return p; } }
        static Point Pos(IntPtr l) { long v=l.ToInt64();return new Point(unchecked((short)(v&0xffff)),unchecked((short)((v>>16)&0xffff))); }
        int Inward(Point p) { return right?origin.X-p.X:p.X-origin.X; }
        void Observe(Point p) { maxVertical=Math.Max(maxVertical,Math.Abs(p.Y-origin.Y));maxOutward=Math.Max(maxOutward,-Inward(p)); }
        bool Ready(int dx) {return !cancelled && GestureGate.Current(token) && dx>=distance && maxVertical<=Math.Max(25,dx*2/3) && maxOutward<=15 && elapsed.ElapsedMilliseconds<=MaxGestureMs && target==Native.GetForegroundWindow();}
        void UpdateHold(Point p){int dx=Inward(p);bool ready=Ready(dx);hold.Update(ready,p,elapsed.ElapsedMilliseconds,holdMs,holdAction!="Disabled");if(indicator!=null)indicator.Track(p,dx,distance,ready,hold.Armed,hold.Armed?holdAction:action);}
        void HideFeedback(){if(indicator!=null && !indicator.IsDisposed)indicator.Dismiss();}
        void Finish(){active=0;elapsed.Stop();watchdog.Stop();HideFeedback();}
        void Abort(string why){cancelled=true;Finish();hold.Reset();report(why);}
        protected override void Dispose(bool disposing){if(disposing){if(watchdog!=null)watchdog.Dispose();if(indicator!=null)indicator.Dispose();}base.Dispose(disposing);}
        protected override void WndProc(ref Message m) {
            const int DOWN=0x0246,UPDATE=0x0245,UP=0x0247,CAPTURE=0x024C,ACTIVATE=0x024B;
            if(m.Msg==ACTIVATE || m.Msg==0x0021) {m.Result=new IntPtr(3);return;}
            if(m.Msg==DOWN||m.Msg==UPDATE||m.Msg==UP||m.Msg==CAPTURE) {
                uint id=(uint)(m.WParam.ToInt64()&0xffff);uint kind;
                if(m.Msg==CAPTURE) { if(contacts.Remove(id)){lastInput=activityClock.ElapsedMilliseconds;if(id==active)Abort("Touch capture lost.");}m.Result=IntPtr.Zero;return; }
                if((Native.GetPointerType(id,out kind)&&kind==2) || contacts.Contains(id)) {
                    lastInput=activityClock.ElapsedMilliseconds;Point p=Pos(m.LParam);
                    if(m.Msg==DOWN) {
                        contacts.RemoveWhere(delegate(uint old){return old==id||!Native.ContactDown(old);});
                        token=GestureGate.NewContact();contacts.Add(id);
                        if(contacts.Count==1 && !Native.PointerCancelled(id)) {if(indicator!=null)indicator.ResetGesture();active=id;origin=lastPoint=p;hold.Reset();target=Native.GetForegroundWindow();cancelled=false;maxVertical=0;maxOutward=0;elapsed.Restart();watchdog.Start();}
                        else if(active!=0)Abort("Gesture cancelled: multiple edge contacts.");
                    } else if(m.Msg==UPDATE && id==active) {
                        Observe(p);lastPoint=p;int dx=Inward(p);
                        if(Native.PointerCancelled(id) || (m.WParam.ToInt64()&0x80000000L)!=0 || target!=Native.GetForegroundWindow() || maxOutward>15 || elapsed.ElapsedMilliseconds>MaxGestureMs)Abort("Gesture cancelled.");
                        else UpdateHold(p);
                    } else if(m.Msg==UP) {
                        if(id==active) {
                            Observe(p);int dx=Inward(p);long ms=elapsed.ElapsedMilliseconds;
                            hold.Update(Ready(dx),p,ms,holdMs,holdAction!="Disabled");
                            string chosen=hold.Armed?holdAction:action;
                            bool accepted=!Native.PointerCancelled(id) && (m.WParam.ToInt64()&0x80000000L)==0 && Ready(dx) && chosen!="Disabled";
                            Finish(); // Start visual exit without delaying the action; only release can trigger it.
                            if(accepted && Native.SafeTarget(target) && GestureGate.Accept(token)) {
                                if(chosen=="Smart Back") SmartBack.Begin(target,this,report,token);
                                else if(chosen=="Minimize window") report(Native.Minimize(target)?"Minimize requested.":"Could not minimize window safely.");
                                else if(chosen=="Maximize window"||chosen=="Restore window")report(Native.ResizeWindow(target,chosen=="Maximize window")?chosen+" requested.":"Could not resize window safely.");
                                else report((Native.Send(chosen)?"Sent: ":"Could not send: ")+chosen+" ("+dx+" px, "+ms+" ms)");
                            }
                            else if(accepted) report("Ignored: unsafe/changed foreground or gesture cooldown.");
                            else report("Cancelled: "+dx+" px inward, "+maxVertical+" px vertical, "+ms+" ms.");
                        }
                        contacts.Remove(id);
                    }
                    m.Result=IntPtr.Zero;return;
                }
            }
            base.WndProc(ref m);
        }
    }
    internal sealed class SafetyDispatcher:Control {
        internal const int PauseId=741;
        internal Action Pause;
        protected override void WndProc(ref Message m){if(m.Msg==0x0312&&m.WParam.ToInt32()==PauseId){if(Pause!=null)Pause();m.Result=IntPtr.Zero;return;}base.WndProc(ref m);}
    }
    internal sealed class App:ApplicationContext {
        readonly Config config=Config.Load();readonly List<EdgeWindow> edges=new List<EdgeWindow>();
        readonly NotifyIcon tray;readonly ContextMenuStrip menu;readonly ToolStripMenuItem toggle;readonly SafetyDispatcher dispatcher=new SafetyDispatcher();
        bool exiting,sessionInactive,suspended,hotkeyRegistered; readonly System.Windows.Forms.Timer rebuildTimer=new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer healthTimer=new System.Windows.Forms.Timer();
        readonly Stopwatch healthClock=Stopwatch.StartNew();
        long lastBuild,lastRaise=-10000,nextRetry; int failures,recoveries;
        string lastRecovery="None yet."; bool rebuilding;
        SettingsWindow settings; string last="No gestures received yet.";
        internal App(bool showSettings) {
            menu=new ContextMenuStrip();toggle=new ToolStripMenuItem("Pause",null,delegate{Toggle();});
            menu.Items.Add("Settings",null,delegate{OpenSettings();});menu.Items.Add(toggle);menu.Items.Add("Reset gesture engine",null,delegate{ResetEngine();});menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Exit",null,delegate{ExitThread();});
            tray=new NotifyIcon();tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;tray.Text="EdgeFlow";tray.ContextMenuStrip=menu;tray.Visible=true;tray.DoubleClick+=delegate{OpenSettings();};
            IntPtr dispatcherHandle=dispatcher.Handle;
            dispatcher.Pause=delegate{if(!exiting&&config.Enabled){Toggle();Report("Emergency pause requested. Resume from the tray when ready.");}};
            hotkeyRegistered=Native.RegisterHotKey(dispatcherHandle,SafetyDispatcher.PauseId,0x4007,0x79);
            rebuildTimer.Interval=600;rebuildTimer.Tick+=delegate{rebuildTimer.Stop();if(!exiting)Rebuild();};
            healthTimer.Interval=RecoveryPolicy.CheckMs;healthTimer.Tick+=delegate{CheckHealth();};healthTimer.Start();
            SystemEvents.DisplaySettingsChanged+=DisplayChanged;SystemEvents.PowerModeChanged+=PowerChanged;SystemEvents.SessionSwitch+=SessionChanged;
#if STORE_BUILD
            bool firstRun=!File.Exists(Config.PathName)&&!File.Exists(Config.PathName+".bak");
            if(firstRun)config.Enabled=false;
            Rebuild(); OpenSettings();
            if(firstRun)MessageBox.Show("Welcome to EdgeFlow!\n\n1. In Windows Settings, search for touchscreen edge gestures and disable the native gesture on each edge you want to customize.\n2. Try the safe preview in EdgeFlow.\n3. Enable gestures and choose Apply & hide.\n\nYou can pause or exit EdgeFlow from the system tray. Ctrl+Alt+Shift+F10 pauses it if that shortcut is available.","Welcome to EdgeFlow",MessageBoxButtons.OK,MessageBoxIcon.Information);
#else
            Rebuild(); if(showSettings||!File.Exists(Config.PathName)) OpenSettings();
#endif
        }
        void QueueRebuild(){try{if(!dispatcher.IsDisposed)dispatcher.BeginInvoke((MethodInvoker)delegate{if(!exiting){rebuildTimer.Stop();rebuildTimer.Start();}});}catch(InvalidOperationException){}}
        void DisplayChanged(object sender,EventArgs e){QueueRebuild();}
        void OnUi(Action work){try{if(!dispatcher.IsDisposed)dispatcher.BeginInvoke((MethodInvoker)delegate{if(!exiting)work();});}catch(InvalidOperationException){}}
        void PowerChanged(object sender,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Suspend)OnUi(delegate{suspended=true;rebuildTimer.Stop();ClearEdges();});else if(e.Mode==PowerModes.Resume)OnUi(delegate{suspended=false;QueueRebuild();});}
        void SessionChanged(object sender,SessionSwitchEventArgs e){
            SessionSwitchReason reason=e.Reason;
            if(reason==SessionSwitchReason.SessionLock||reason==SessionSwitchReason.SessionLogoff||reason==SessionSwitchReason.ConsoleDisconnect||reason==SessionSwitchReason.RemoteDisconnect)OnUi(delegate{sessionInactive=true;rebuildTimer.Stop();ClearEdges();});
            else if(reason==SessionSwitchReason.SessionUnlock||reason==SessionSwitchReason.SessionLogon||reason==SessionSwitchReason.ConsoleConnect||reason==SessionSwitchReason.RemoteConnect)OnUi(delegate{sessionInactive=false;QueueRebuild();});
        }
        bool CanMonitor{get{return RecoveryPolicy.Allowed(config.Enabled,sessionInactive,suspended,exiting);}}
        bool HasActions{get{return config.Right!="Disabled"||config.RightHold!="Disabled"||config.Left!="Disabled"||config.LeftHold!="Disabled";}}
        internal string Health{get{return Native.TouchStatus()+"\r\nEngine: "+(!config.Enabled?"Paused by user":sessionInactive||suspended?"Waiting for session":failures>0?"Recovering automatically":!HasActions?"No active actions":"Enabled")+".\r\nActive edge strips: "+edges.Count+".\r\nAutomatic repairs/refreshes: "+recoveries+".\r\nLast recovery: "+lastRecovery+"\r\nEmergency pause: "+(hotkeyRegistered?"Ctrl+Alt+Shift+F10":"shortcut unavailable; use tray Pause")+".";}}
        void ClearEdges(){GestureGate.NewContact();foreach(EdgeWindow w in edges)w.Dispose();edges.Clear();}
        void Report(string s) {last=DateTime.Now.ToString("HH:mm:ss")+"  "+s;if(settings!=null&&!settings.IsDisposed)settings.Status(last);}
        internal string Last {get{return last;}}
        internal void ResetEngine(){if(Rebuild())Report("Engine reset: "+edges.Count+" active edge strip(s). "+(config.Enabled?"Enabled.":"Paused."));}
        internal bool Apply() {bool applied=Rebuild();bool saved=true;try{config.Save();}catch(Exception e){saved=false;MessageBox.Show("Could not save settings: "+e.Message,"EdgeFlow");}if(!applied)MessageBox.Show("The gesture engine could not start yet. Automatic recovery will retry. See Diagnostics or use Pause if necessary.","EdgeFlow");return saved&&applied;}
        void Toggle() {config.Enabled=!config.Enabled;Apply();if(settings!=null&&!settings.IsDisposed)settings.SyncEnabled();}
        Screen[] Screens(){return config.AllScreens?Screen.AllScreens:new Screen[]{Screen.PrimaryScreen};}
        List<Rectangle> ExpectedStrips(){
            List<Rectangle> result=new List<Rectangle>();
            foreach(Screen screen in Screens()){
                if(screen==null)continue;Rectangle b=screen.Bounds;
                if(config.Right!="Disabled"||config.RightHold!="Disabled")result.Add(new Rectangle(b.Right-config.Width,b.Top,config.Width,b.Height));
                if(config.Left!="Disabled"||config.LeftHold!="Disabled")result.Add(new Rectangle(b.Left,b.Top,config.Width,b.Height));
            }return result;
        }
        void UpdateTray(){toggle.Text=config.Enabled?"Pause gestures":"Resume gestures";tray.Text=!config.Enabled?"EdgeFlow — paused":failures>0?"EdgeFlow — recovering":"EdgeFlow — enabled";}
        void RecordRecovery(string reason){recoveries++;lastRecovery=DateTime.Now.ToString("HH:mm:ss")+"  "+reason;}
        void Recover(string reason){if(Rebuild())RecordRecovery(reason);}
        internal string TestRecovery(){
            if(!CanMonitor||!HasActions||edges.Count==0)return "Enable gestures and apply first.";
            foreach(EdgeWindow w in edges)if(w.Busy)return "Wait until the current gesture finishes, then try again.";
            // Simulate a hidden overlay; do not change saved preferences or dispatch keys.
            foreach(EdgeWindow w in edges)w.Hide();
            nextRetry=0;return "Edge strips temporarily hidden. Wait a few seconds, then refresh status. The watchdog should restore them.";
        }
        void CheckHealth(){
            if(!CanMonitor||!HasActions||rebuilding||rebuildTimer.Enabled)return;
            long now=healthClock.ElapsedMilliseconds;
            if(now<nextRetry)return;
            // Avoid changing HWNDs or z-order during a contact or immediately after release.
            foreach(EdgeWindow w in edges)if(w.Busy)return;
            try{
                if(failures>0){Recover("Recovered after initialization failure.");return;}
                List<Rectangle> expected=ExpectedStrips();
                if(expected.Count==0||edges.Count!=expected.Count){Recover("Missing edge overlays or display changed.");return;}
                long quiet=long.MaxValue;
                for(int i=0;i<edges.Count;i++){
                    EdgeWindow w=edges[i];quiet=Math.Min(quiet,w.QuietFor);
                    if(w.StripBounds!=expected[i]||!w.Healthy){Recover("Restored missing, hidden or mispositioned edge overlay.");return;}
                }
                // Foreground and z-order can change without a display notification.
                // Avoid repeatedly competing with the shell or other topmost windows.
                if(now-lastRaise>=10000&&Native.SafeTarget(Native.GetForegroundWindow())){
                    bool raised=false;
                    foreach(EdgeWindow w in edges){if(w.NeedsRaise()){lastRaise=now;if(!w.RaiseStrip()){Recover("Rebuilt after z-order repair failed.");return;}raised=true;}}
                    if(raised){RecordRecovery("Reasserted edge overlay z-order.");return;}
                }
                // A valid HWND cannot prove touch delivery. A rare idle-only rebuild
                // duplicates the manual Apply recovery without touching saved settings.
                if(RecoveryPolicy.CanRefresh(now,lastBuild,now-quiet)){Recover("Preventative idle refresh.");return;}
            }catch(Exception ex){lastRecovery="Health check failed: "+ex.GetType().Name;Recover("Rebuilt after health check failure.");}
        }
        bool Rebuild() {
            if(rebuilding)return false;rebuilding=true;
            try{
                ClearEdges();lastBuild=healthClock.ElapsedMilliseconds;
                if(!CanMonitor||!HasActions){failures=0;nextRetry=0;UpdateTray();return true;}
                foreach(Screen screen in Screens()){if(screen==null)continue;Add(screen.Bounds,true,config.Right);Add(screen.Bounds,false,config.Left);}
                if(edges.Count==0)throw new InvalidOperationException("No active display.");
                failures=0;nextRetry=0;UpdateTray();return true;
            }catch(Exception ex){
                ClearEdges();failures=Math.Min(100,failures+1);nextRetry=healthClock.ElapsedMilliseconds+RecoveryPolicy.RetryDelay(failures);UpdateTray();
                lastRecovery=DateTime.Now.ToString("HH:mm:ss")+"  Retry scheduled: "+ex.GetType().Name;
                Report("Engine recovery scheduled: "+ex.GetType().Name+". Gestures remain enabled.");return false;
            }finally{rebuilding=false;}
        }
        void Add(Rectangle b,bool right,string action) { if(action=="Disabled"&&(right?config.RightHold:config.LeftHold)=="Disabled")return;EdgeWindow w=new EdgeWindow(b,right,config,action,Report);edges.Add(w);w.ShowStrip(); }
        void OpenSettings() { if(settings==null||settings.IsDisposed)settings=new SettingsWindow(this,config);settings.Show();settings.WindowState=FormWindowState.Normal;settings.Activate(); }
        protected override void ExitThreadCore() { if(exiting)return;exiting=true;SystemEvents.DisplaySettingsChanged-=DisplayChanged;SystemEvents.PowerModeChanged-=PowerChanged;SystemEvents.SessionSwitch-=SessionChanged;rebuildTimer.Stop();rebuildTimer.Dispose();healthTimer.Stop();healthTimer.Dispose();ClearEdges();if(settings!=null)settings.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();if(hotkeyRegistered)Native.UnregisterHotKey(dispatcher.Handle,SafetyDispatcher.PauseId);dispatcher.Dispose();base.ExitThreadCore(); }
    }
    // Settings-only preview: mouse/touch drag never dispatches any Windows action.
    internal sealed class GesturePreview:Control {
        internal string LeftAction="Disabled",RightAction="Smart Back",LeftHold="Disabled",RightHold="Show desktop";
        internal int HoldMs=500; readonly HoldState hold=new HoldState();readonly Stopwatch watch=new Stopwatch();readonly System.Windows.Forms.Timer holdTimer=new System.Windows.Forms.Timer();
        internal int Threshold=70,EdgeWidth=12;
        internal bool Feedback=true,Active=true,Sample=false,ActionIcons=true;
        internal int VisualHeight=240,VisualWidth=70,VisualOpacity=85;
        internal string VisualStyle="Elastic Wave";
        internal Color Accent=Color.FromArgb(37,99,210);
        bool dragging,right; Point origin,current; string result="Drag inward from either highlighted edge.";
        internal GesturePreview(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;Cursor=Cursors.Hand;AccessibleName="Gesture simulation preview";holdTimer.Interval=40;holdTimer.Tick+=delegate{if(dragging)UpdatePreview();};}
        Rectangle ScreenBox(){return new Rectangle(22,17,Math.Max(1,Width-44),Math.Max(1,Height-65));}
        int Strip(){return Math.Max(14,Math.Min(32,EdgeWidth+4));}
        int Travel(){return right?origin.X-current.X:current.X-origin.X;}
        int Target(){return Math.Max(15,Math.Min(Threshold,ScreenBox().Width/3));}
        bool Ready(){int dx=Travel();return dx>=Target()&&Math.Abs(current.Y-origin.Y)<=Math.Max(25,dx*2/3);}
        string HoldName(){return right?RightHold:LeftHold;}
        string ActionName(){return hold.Armed?HoldName():(right?RightAction:LeftAction);}
        void UpdatePreview(){hold.Update(Ready(),current,watch.ElapsedMilliseconds,HoldMs,HoldName()!="Disabled");result=Ready()?(hold.Armed?"Hold ready: release for "+ActionName()+".":HoldName()=="Disabled"?"Release for "+ActionName()+".":"Release for "+ActionName()+" or keep holding."):"Keep moving inward, or retreat to cancel.";Invalidate();}
        void StopPreview(){dragging=false;holdTimer.Stop();watch.Stop();Capture=false;}
        protected override void Dispose(bool disposing){if(disposing)holdTimer.Dispose();base.Dispose(disposing);}
        internal void RefreshSettings(){StopPreview();hold.Reset();result="Drag inward from either highlighted edge.";Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Rectangle s=ScreenBox();if(!s.Contains(e.Location))return;right=e.X>=s.Right-Strip();if(!right&&e.X>s.Left+Strip())return; hold.Reset();if(!Active||(ActionName()=="Disabled"&&HoldName()=="Disabled")){result="This edge is disabled in the current preview.";Invalidate();return;} dragging=true;origin=current=e.Location;watch.Restart();holdTimer.Start();Capture=true;result="Swipe inward, then release.";Invalidate();}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;current=e.Location;UpdatePreview();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(!dragging)return;current=e.Location;UpdatePreview();result=Ready()&&ActionName()!="Disabled"?"Simulated: "+ActionName()+" (no real action).":"Gesture cancelled.";StopPreview();Invalidate();}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(dragging&&!Capture){StopPreview();result="Gesture cancelled.";Invalidate();}}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;Rectangle s=ScreenBox();if(s.Width<20||s.Height<20)return;
            using(LinearGradientBrush b=new LinearGradientBrush(s,Color.FromArgb(22,34,57),Color.FromArgb(42,61,93),35f))g.FillRectangle(b,s);
            using(Pen p=new Pen(Color.FromArgb(72,91,125)))g.DrawRectangle(p,s);
            using(SolidBrush b=new SolidBrush(Color.FromArgb(56,73,103))){g.FillRectangle(b,s.Left+1,s.Top+1,s.Width-1,Math.Min(26,s.Height-1));for(int i=0;i<4;i++){int y=s.Top+45+i*19;if(y<s.Bottom-10)g.FillRectangle(b,s.Left+40,y,Math.Max(1,(int)((s.Width-80)*(i%2==0?0.75:0.50))),5);}}
            using(SolidBrush b=new SolidBrush(Color.FromArgb(153,176,211))){for(int i=0;i<3;i++)g.FillEllipse(b,s.Left+12+i*11,s.Top+10,5,5);}
            TextRenderer.DrawText(g,"GESTURE PREVIEW",Font,new Rectangle(s.Left+50,s.Top+2,Math.Max(1,s.Width-100),24),Color.FromArgb(190,206,230),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            for(int i=0;i<2;i++){bool r=i==1;bool on=Active&&((r?RightAction:LeftAction)!="Disabled"||(r?RightHold:LeftHold)!="Disabled");using(SolidBrush b=new SolidBrush(on?Color.FromArgb(88,133,209):Color.FromArgb(53,66,87)))g.FillRectangle(b,r?s.Right-Strip():s.Left+1,s.Top+25,Strip()-1,Math.Max(1,s.Height-26));}
            bool rightOn=RightAction!="Disabled"||RightHold!="Disabled",leftOn=LeftAction!="Disabled"||LeftHold!="Disabled";
            if((dragging||(Sample&&Active&&(rightOn||leftOn)))&&Feedback){bool r=dragging?right:rightOn;bool ready=dragging?Ready():true;
                float f=dragging?(float)Math.Max(0,Math.Min(1,Travel()/(double)Target())):1;
                float stretch=(float)(VisualShape.Stretch(f)/VisualShape.Stretch(1));
                float factor=Math.Min(.58f,(s.Height-4)/420f);
                float w=Math.Max(3,VisualWidth*factor*(VisualStyle=="Edge Glow" ? .42f:1)*(.12f+.88f*stretch));
                float h=Math.Max(4,VisualHeight*factor*(.40f+.60f*stretch));
                float cy=Math.Max(s.Top+h/2,Math.Min(s.Bottom-h/2,dragging?current.Y:s.Top+s.Height/2));
                float x=r?s.Right-w:s.Left;Color bg=ready?(dragging&&hold.Armed?Color.FromArgb(120,83,201):Accent):Color.FromArgb(43,49,60);
                GraphicsState st=g.Save();g.TranslateTransform(x,cy-h/2);
                using(GraphicsPath path=VisualShape.Path(w,h,r,VisualStyle))using(SolidBrush b=new SolidBrush(Color.FromArgb((int)(255*VisualOpacity/100f),bg)))g.FillPath(b,path);
                VisualShape.Icon(g,w/2,h/2,Math.Min(.8f,w/36),dragging?ActionName():(r?(RightAction!="Disabled"?RightAction:RightHold):(LeftAction!="Disabled"?LeftAction:LeftHold)),ActionIcons,VisualShape.Ink(bg));g.Restore(st);
            }
            TextRenderer.DrawText(g,result,Font,new Rectangle(12,s.Bottom+9,Math.Max(1,Width-24),Math.Max(1,Height-s.Bottom-10)),Color.FromArgb(71,85,105),TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
        }
    }
    internal sealed class SettingsWindow:Form {
        readonly App app;readonly Config config;readonly CheckBox enabled,visible,all,startup,feedback;readonly NumericUpDown width,distance;readonly ComboBox right,left,rightHold,leftHold;readonly NumericUpDown holdMs;readonly Label status,saveStatus,state;readonly GesturePreview preview,appearancePreview;
        readonly NumericUpDown visualHeight,visualWidth,visualOpacity;
        readonly ComboBox visualStyle;readonly CheckBox actionIcons;readonly Button colorButton;
        Color visualColor;
        static readonly Color Ink=Color.FromArgb(20,32,53),Muted=Color.FromArgb(77,93,116),Blue=Color.FromArgb(38,97,218),Canvas=Color.FromArgb(239,243,249),Line=Color.FromArgb(215,225,238);
        const string RunKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
        #if STORE_BUILD
        static bool StartupEnabled(){return false;}
        static void SetStartup(bool value){}
#else
        static bool StartupEnabled() {try{using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RunKey)){return key!=null && !String.IsNullOrEmpty(key.GetValue("EdgeFlow") as string);}}catch{return false;}}
        static void SetStartup(bool value) {using(RegistryKey key=Registry.CurrentUser.CreateSubKey(RunKey)){if(value)key.SetValue("EdgeFlow","\""+Application.ExecutablePath+"\"");else key.DeleteValue("EdgeFlow",false);}}
#endif
        internal SettingsWindow(App a,Config c) {
            app=a;config=c;Text="EdgeFlow | Touchscreen gestures";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(790,740);MinimumSize=new Size(540,440);AutoScaleMode=AutoScaleMode.Font;Font=new Font("Segoe UI",10);BackColor=Canvas;ForeColor=Ink;
            TableLayoutPanel root=Stack();root.Dock=DockStyle.Fill;root.AutoSize=false;root.RowCount=3;root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);
            TableLayoutPanel header=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,BackColor=Color.White,Padding=new Padding(20,13,20,12),ColumnCount=2,RowCount=2,Margin=Padding.Empty};header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Label brand=LabelText("EdgeFlow",23,Ink,true);header.RowStyles.Add(new RowStyle(SizeType.AutoSize));header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            FlowLayoutPanel identity=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=Padding.Empty,FlowDirection=FlowDirection.LeftToRight};
            PictureBox logo=new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Size=new Size(50,50),Margin=new Padding(0,2,12,0)};identity.Controls.Add(logo);
            TableLayoutPanel words=Stack();words.Dock=DockStyle.None;words.RowCount=2;words.RowStyles.Add(new RowStyle(SizeType.AutoSize));words.RowStyles.Add(new RowStyle(SizeType.AutoSize));words.Controls.Add(brand,0,0);words.Controls.Add(LabelText("Touch. Swipe. Go.  /  v1.1.2",9,Muted,false),0,1);identity.Controls.Add(words);header.Controls.Add(identity,0,0);header.SetRowSpan(identity,2);
            enabled=Check("Enable gestures",c.Enabled);enabled.Anchor=AnchorStyles.Right;header.Controls.Add(enabled,1,0);state=LabelText("",9,Muted,false);state.Anchor=AnchorStyles.Right;header.Controls.Add(state,1,1);root.Controls.Add(header,0,0);
            TabControl tabs=new TabControl{Dock=DockStyle.Fill,Margin=new Padding(16,10,16,10),Padding=new Point(16,9),DrawMode=TabDrawMode.OwnerDrawFixed,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(116,38)};
            tabs.DrawItem+=delegate(object sender,DrawItemEventArgs e){Rectangle b=tabs.GetTabRect(e.Index);bool selected=e.Index==tabs.SelectedIndex;using(SolidBrush fill=new SolidBrush(selected?Color.White:Canvas))e.Graphics.FillRectangle(fill,b);if(selected){using(SolidBrush line=new SolidBrush(Blue))e.Graphics.FillRectangle(line,b.Left+10,b.Bottom-3,Math.Max(1,b.Width-20),3);}TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,tabs.Font,b,selected?Blue:Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);};
            root.Controls.Add(tabs,0,1);
            TableLayoutPanel gesture=Page(tabs,"Gestures");
            right=Choices(c.Right);left=Choices(c.Left);rightHold=Choices(c.RightHold);leftHold=Choices(c.LeftHold);holdMs=Number(300,1000,c.HoldMs);holdMs.Increment=50;width=Number(5,40,c.Width);distance=Number(25,200,c.Distance);
            TableLayoutPanel demo=Section(gesture,"Your touchscreen","Try a swipe in the live preview. No real Windows action is sent.");
            preview=new GesturePreview{Height=185,Dock=DockStyle.Top,Sample=true,Margin=new Padding(0,4,0,0),Font=new Font("Segoe UI",9)};Wide(demo,preview);
            TableLayoutPanel legend=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=2,RowCount=1,Margin=Padding.Empty};legend.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));legend.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            legend.Controls.Add(Legend("Swipe & release", "Ready color / release", Blue),0,0);legend.Controls.Add(Legend("Swipe, hold & release", "Purple / hold ready",Color.FromArgb(120,83,201)),1,0);Wide(demo,legend);
            TableLayoutPanel actions=Section(gesture,"Edge actions","Customize the two side edges. Top and bottom edges are left untouched.");
            Wide(actions,EdgeHeading("Right edge",true));Row(actions,"Swipe & release",right);Row(actions,"Swipe & hold",rightHold);
            Wide(actions,EdgeHeading("Left edge",false));Row(actions,"Swipe & release",left);Row(actions,"Swipe & hold",leftHold);
            TableLayoutPanel tuning=Section(gesture,"Gesture sensitivity","Retreat below the threshold to cancel. A hold replaces the normal swipe action.");
            Row(tuning,"Hold duration (ms)",SliderPair(holdMs));Row(tuning,"Touch strip width (px)",SliderPair(width));Row(tuning,"Minimum swipe distance (px)",SliderPair(distance));
            TableLayoutPanel appearancePage=Page(tabs,"Appearance");
            TableLayoutPanel appearance=Section(appearancePage,"Animation style","Customize the indicator independently of touch sensitivity.");
            feedback=Check("Show animated swipe indicator",c.Feedback);Wide(appearance,feedback);
            visualStyle=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};visualStyle.Items.AddRange(Config.Styles);visualStyle.SelectedItem=c.VisualStyle;Row(appearance,"Style",visualStyle);
            visualHeight=Number(60,420,c.VisualHeight);visualWidth=Number(30,130,c.VisualWidth);visualOpacity=Number(20,100,c.VisualOpacity);
            Row(appearance,"Vertical height (DIP)",SliderPair(visualHeight));Row(appearance,"Maximum width (DIP)",SliderPair(visualWidth));Row(appearance,"Opacity (%)",SliderPair(visualOpacity));
            visualColor=Color.FromArgb(c.VisualColor);colorButton=MakeButton("Choose color",false);UpdateColorButton();
            colorButton.Click+=delegate{using(ColorDialog dialog=new ColorDialog{Color=visualColor,FullOpen=true}){if(dialog.ShowDialog(this)==DialogResult.OK){visualColor=dialog.Color;UpdateColorButton();Changed();}}};Row(appearance,"Ready color",colorButton);
            actionIcons=Check("Use action-specific icons",c.ActionIcons);Wide(appearance,actionIcons);Wide(appearance,LabelText("Smart Back keeps the back arrow because the fallback is determined after release.",9,Muted,false));
            Button reset=MakeButton("Reset appearance",false);reset.Click+=delegate{feedback.Checked=true;visualStyle.SelectedItem="Elastic Wave";visualHeight.Value=240;visualWidth.Value=70;visualOpacity.Value=85;visualColor=Color.FromArgb(37,99,210);actionIcons.Checked=true;UpdateColorButton();Changed();};Wide(appearance,reset);
            TableLayoutPanel visualDemo=Section(appearancePage,"Live preview","The sample updates as you adjust the controls. Drag from an enabled edge to simulate a swipe.");
            appearancePreview=new GesturePreview{Height=250,Dock=DockStyle.Top,Sample=true,Font=new Font("Segoe UI",9)};Wide(visualDemo,appearancePreview);
            TableLayoutPanel prefs=Page(tabs,"System");
            TableLayoutPanel system=Section(prefs,"System", "Choose where and when EdgeFlow runs.");startup=Check("Launch with Windows",StartupEnabled());
#if STORE_BUILD
            startup.Text="Automatic startup is unavailable in this Store build";startup.Enabled=false;
#endif
            all=Check("Enable on all displays (experimental)",c.AllScreens);Wide(system,startup);Wide(system,all);Wide(system,LabelText("Closing this window hides it in the system tray. Use the tray icon to pause or exit EdgeFlow.",9,Muted,false));
            TableLayoutPanel diag=Page(tabs,"Diagnostics");
            TableLayoutPanel health=Section(diag,"System health","Automatic recovery runs while gestures are enabled. Intentional pauses are respected.");Label healthText=LabelText(app.Health,10,Ink,false);Wide(health,healthText);Button refreshHealth=MakeButton("Refresh status",false);refreshHealth.Click+=delegate{healthText.Text=app.Health;};Wide(health,refreshHealth);Button copyHealth=MakeButton("Copy health report",false);copyHealth.Click+=delegate{try{healthText.Text=app.Health;Clipboard.SetText(app.Health+"\r\nLast gesture: "+app.Last);}catch(Exception ex){MessageBox.Show(ex.Message,"EdgeFlow");}};Wide(health,copyHealth);Button simulateRecovery=MakeButton("Test automatic recovery",false);simulateRecovery.Click+=delegate{MessageBox.Show(app.TestRecovery(),"EdgeFlow recovery test",MessageBoxButtons.OK,MessageBoxIcon.Information);healthText.Text=app.Health;};Wide(health,simulateRecovery);
            TableLayoutPanel test=Section(diag,"Touch detection","Temporarily highlight the active touch strips to see where gestures start.");visible=Check("Show blue edge strips (test mode)",c.Visible);Wide(test,visible);
            TableLayoutPanel log=Section(diag,"Last gesture","This updates when EdgeFlow receives or dispatches a gesture.");status=LabelText(app.Last,10,Blue,false);Wide(log,status);Button copy=MakeButton("Copy diagnostic",false);copy.Click+=delegate{try{Clipboard.SetText(status.Text);}catch(Exception ex){MessageBox.Show(ex.Message,"EdgeFlow");}};Wide(log,copy);Button resetEngine=MakeButton("Reset gesture engine",false);resetEngine.Click+=delegate{app.ResetEngine();};Wide(log,resetEngine);Wide(log,LabelText("If a crash occurs, EdgeFlow writes a local last-error.txt with only the time and exception type. No touch history is recorded.",9,Muted,false));
            TableLayoutPanel help=Section(diag,"Troubleshooting","Keep native Windows edge gestures disabled for any active EdgeFlow edge.");Wide(help,LabelText("Release at the ready color for a swipe. Hold still until purple and release for a hold action. Retreat toward the edge to cancel. Smart Back may not detect browser history. Taps within an active edge strip can be intercepted; reduce its width or pause gestures if necessary.",10,Muted,false));
            TableLayoutPanel footer=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2,RowCount=1,BackColor=Color.White,Padding=new Padding(16,10,16,10),Margin=Padding.Empty};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            saveStatus=LabelText("Changes apply when saved.",9,Muted,false);saveStatus.Anchor=AnchorStyles.Left;footer.Controls.Add(saveStatus,0,0);
            FlowLayoutPanel buttons=new FlowLayoutPanel{AutoSize=true,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Margin=Padding.Empty};Button save=MakeButton("Apply",false),hide=MakeButton("Apply & hide",true);save.Click+=delegate{Save();};hide.Click+=delegate{if(Save())Hide();};buttons.Controls.Add(save);buttons.Controls.Add(hide);footer.Controls.Add(buttons,1,0);root.Controls.Add(footer,0,2);
            enabled.CheckedChanged+=delegate{Changed();};right.SelectedIndexChanged+=delegate{Changed();};left.SelectedIndexChanged+=delegate{Changed();};rightHold.SelectedIndexChanged+=delegate{Changed();};leftHold.SelectedIndexChanged+=delegate{Changed();};holdMs.ValueChanged+=delegate{Changed();};width.ValueChanged+=delegate{Changed();};distance.ValueChanged+=delegate{Changed();};feedback.CheckedChanged+=delegate{Changed();};visible.CheckedChanged+=delegate{Changed();};all.CheckedChanged+=delegate{Changed();};startup.CheckedChanged+=delegate{Changed();};visualStyle.SelectedIndexChanged+=delegate{Changed();};visualHeight.ValueChanged+=delegate{Changed();};visualWidth.ValueChanged+=delegate{Changed();};visualOpacity.ValueChanged+=delegate{Changed();};actionIcons.CheckedChanged+=delegate{Changed();};
            RefreshPreview();FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
            Shown+=delegate{Rectangle area=Screen.FromControl(this).WorkingArea;if(Width>area.Width||Height>area.Height){Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);}};
        }
        void UpdateColorButton(){colorButton.BackColor=visualColor;colorButton.ForeColor=VisualShape.Ink(visualColor);}
        void RefreshPreview(){state.Text=enabled.Checked==config.Enabled?(config.Enabled?"Gestures active":"Gestures paused"):(enabled.Checked?"Enable on apply":"Pause on apply");state.ForeColor=enabled.Checked?Color.FromArgb(18,116,75):Muted;
            foreach(GesturePreview p in new GesturePreview[]{preview,appearancePreview}){p.Active=enabled.Checked;p.RightAction=(string)right.SelectedItem;p.LeftAction=(string)left.SelectedItem;p.RightHold=(string)rightHold.SelectedItem;p.LeftHold=(string)leftHold.SelectedItem;p.HoldMs=(int)holdMs.Value;p.Threshold=(int)distance.Value;p.EdgeWidth=(int)width.Value;p.Feedback=feedback.Checked;p.VisualHeight=(int)visualHeight.Value;p.VisualWidth=(int)visualWidth.Value;p.VisualOpacity=(int)visualOpacity.Value;p.VisualStyle=(string)visualStyle.SelectedItem;p.Accent=visualColor;p.ActionIcons=actionIcons.Checked;p.RefreshSettings();}}
        void Changed(){RefreshPreview();saveStatus.Text="Unsaved changes";saveStatus.ForeColor=Blue;}
        bool Save(){config.Enabled=enabled.Checked;config.Right=(string)right.SelectedItem;config.Left=(string)left.SelectedItem;config.RightHold=(string)rightHold.SelectedItem;config.LeftHold=(string)leftHold.SelectedItem;config.HoldMs=(int)holdMs.Value;config.Width=(int)width.Value;config.Distance=(int)distance.Value;config.Visible=visible.Checked;config.Feedback=feedback.Checked;config.AllScreens=all.Checked;config.VisualHeight=(int)visualHeight.Value;config.VisualWidth=(int)visualWidth.Value;config.VisualOpacity=(int)visualOpacity.Value;config.VisualStyle=(string)visualStyle.SelectedItem;config.VisualColor=visualColor.ToArgb();config.ActionIcons=actionIcons.Checked;bool ok=true;try{SetStartup(startup.Checked);}catch(Exception e){ok=false;MessageBox.Show("Startup setting could not be saved: "+e.Message,"EdgeFlow");}bool saved=app.Apply();RefreshPreview();saveStatus.Text=!saved?"Could not fully apply settings. See Diagnostics.":ok?"Settings applied.":"Startup setting not saved.";saveStatus.ForeColor=ok&&saved?Muted:Blue;return ok&&saved;}
        internal void Status(string s){status.Text=s;}
        internal void SyncEnabled(){enabled.Checked=config.Enabled;RefreshPreview();if((string)right.SelectedItem==config.Right&&(string)left.SelectedItem==config.Left&&(string)rightHold.SelectedItem==config.RightHold&&(string)leftHold.SelectedItem==config.LeftHold&&holdMs.Value==config.HoldMs&&width.Value==config.Width&&distance.Value==config.Distance&&visible.Checked==config.Visible&&feedback.Checked==config.Feedback&&all.Checked==config.AllScreens&&startup.Checked==StartupEnabled()&&visualHeight.Value==config.VisualHeight&&visualWidth.Value==config.VisualWidth&&visualOpacity.Value==config.VisualOpacity&&(string)visualStyle.SelectedItem==config.VisualStyle&&visualColor.ToArgb()==config.VisualColor&&actionIcons.Checked==config.ActionIcons){saveStatus.Text="Tray setting applied.";saveStatus.ForeColor=Muted;}}
        static Control Legend(string title,string subtitle,Color color){TableLayoutPanel p=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,BackColor=Color.FromArgb(244,247,252),ColumnCount=2,RowCount=2,Padding=new Padding(10,5,8,5),Margin=new Padding(3,4,3,4)};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,22));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Panel dot=new Panel{Size=new Size(12,12),BackColor=color,Margin=new Padding(2,8,0,0)};p.Controls.Add(dot,0,0);p.SetRowSpan(dot,2);p.Controls.Add(LabelText(title,10,Ink,true),1,0);p.Controls.Add(LabelText(subtitle,9,Muted,false),1,1);return p;}
        static Control EdgeHeading(string title,bool right){TableLayoutPanel p=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,BackColor=Color.FromArgb(235,242,253),ColumnCount=2,RowCount=1,Padding=new Padding(9,5,8,5),Margin=new Padding(0,8,0,3)};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,32));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Label arrow=LabelText(right?"←":"→",15,Blue,true);p.Controls.Add(arrow,0,0);Label l=LabelText(title,11,Ink,true);l.Anchor=AnchorStyles.Left;p.Controls.Add(l,1,0);return p;}
        static Label LabelText(string text,float size,Color color,bool bold){return new Label{Text=text,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,AutoSize=true,Margin=new Padding(0,3,0,4)};}
        static CheckBox Check(string label,bool value){return new CheckBox{Text=label,Checked=value,AutoSize=true,MinimumSize=new Size(0,30),Margin=new Padding(0,4,0,4)};}
        static ComboBox Choices(string value){ComboBox box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,Margin=new Padding(0,5,0,5),DropDownHeight=350,IntegralHeight=false};box.Items.AddRange(Config.Actions);box.SelectedItem=value;return box;}
        static NumericUpDown Number(int min,int max,int val){return new NumericUpDown{Minimum=min,Maximum=max,Value=val,Dock=DockStyle.Fill,Margin=new Padding(6,4,0,4),TextAlign=HorizontalAlignment.Right};}
        static Button MakeButton(string text,bool primary){Button b=new Button{Text=text,AutoSize=true,MinimumSize=new Size(88,36),Padding=new Padding(10,2,10,2),FlatStyle=FlatStyle.Flat,BackColor=primary?Blue:Color.White,ForeColor=primary?Color.White:Ink,Margin=new Padding(6,0,0,0)};b.FlatAppearance.BorderColor=primary?Blue:Line;b.UseVisualStyleBackColor=false;return b;}
        static Control SliderPair(NumericUpDown n){TableLayoutPanel p=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,ColumnCount=2,RowCount=1,Margin=Padding.Empty};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,70));TrackBar s=new TrackBar{Minimum=(int)n.Minimum,Maximum=(int)n.Maximum,Value=(int)n.Value,TickStyle=TickStyle.None,AutoSize=false,Height=30,Dock=DockStyle.Fill,Margin=Padding.Empty};s.ValueChanged+=delegate{if(n.Value!=s.Value)n.Value=s.Value;};n.ValueChanged+=delegate{if(s.Value!=(int)n.Value)s.Value=(int)n.Value;};p.Controls.Add(s,0,0);p.Controls.Add(n,1,0);return p;}
        static TableLayoutPanel Stack(){return new TableLayoutPanel{ColumnCount=1,RowCount=0,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,Margin=Padding.Empty,Padding=Padding.Empty};}
        static TableLayoutPanel Page(TabControl tabs,string name){TabPage tab=new TabPage(name){BackColor=Canvas,Padding=new Padding(12),AutoScroll=true};tabs.TabPages.Add(tab);TableLayoutPanel p=Stack();tab.Controls.Add(p);return p;}
        static void WrapLabel(TableLayoutPanel p,Label label){p.SizeChanged+=delegate{int w=Math.Max(100,p.ClientSize.Width-p.Padding.Horizontal-6);if(label.MaximumSize.Width!=w)label.MaximumSize=new Size(w,0);};label.MaximumSize=new Size(480,0);}
        static TableLayoutPanel Section(TableLayoutPanel parent,string title,string description){TableLayoutPanel p=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,ColumnCount=2,RowCount=0,BackColor=Color.White,Padding=new Padding(16,11,16,13),Margin=new Padding(0,0,0,10)};p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53));Wide(p,LabelText(title,13,Ink,true));Wide(p,LabelText(description,9,Muted,false));int row=parent.RowCount++;parent.RowStyles.Add(new RowStyle(SizeType.AutoSize));parent.Controls.Add(p,0,row);return p;}
        static void Wide(TableLayoutPanel t,Control c){int r=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));t.Controls.Add(c,0,r);t.SetColumnSpan(c,2);Label l=c as Label;if(l!=null)WrapLabel(t,l);}
        static void Row(TableLayoutPanel t,string name,Control c){int r=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));Label l=LabelText(name,10,Ink,false);l.Anchor=AnchorStyles.Left;l.Margin=new Padding(0,5,8,5);t.SizeChanged+=delegate{int w=Math.Max(80,(int)((t.ClientSize.Width-t.Padding.Horizontal)*0.47)-12);if(l.MaximumSize.Width!=w)l.MaximumSize=new Size(w,0);};t.Controls.Add(l,0,r);t.Controls.Add(c,1,r);}
    }
}
