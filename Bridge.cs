using System;
using System.Linq.Expressions;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Linq;
using System.IO;
using System.IO.Compression;

using System.Diagnostics;
using System.Text;

[assembly: AssemblyTitle("Turki Control")]
[assembly: AssemblyProduct("Turki Control")]
[assembly: AssemblyVersion("0.2.5.0")]
struct Pad {
 public ushort buttons;
 public byte lt,rt;
 public short lx,ly,rx,ry;
 static short Axis(int n,bool flip){
  int v=n-128;
  if(Math.Abs(v)<=5)return 0;
  return (short)Math.Round((flip?-1:1)*Math.Sign(v)*(Math.Abs(v)-5)*32767.0/(v<0?123:122));
 }
 static readonly int[] hat={1,9,8,10,2,6,4,5,0};
 public static bool Parse(byte[] b,int i,int size,bool bt,out Pad p){
  p=new Pad();
  if(size<10||i<0||size>b.Length-i)return false;
  bool full=b[i]==49;
  if(!full&&b[i]!=1)return false;
  bool basic=!full&&(bt||size!=64);
  int a=i+(full?2:1), k=a+(basic?4:7),t=a+(basic?7:4);
  if(k+2>=i+size||t+1>=i+size)return false;
  int f=b[k],s=b[k+1],h=f&15;
  if(h>8)return false;
  p.lx=Axis(b[a],false);p.ly=Axis(b[a+1],true);
  p.rx=Axis(b[a+2],false);p.ry=Axis(b[a+3],true);
  p.lt=b[t];p.rt=b[t+1];
  p.buttons=(ushort)(hat[h]|((f&16)<<10)|((f&96)<<7)|((f&128)<<8)|
    ((s&3)<<8)|(s&192)|((s&16)<<1)|((s&32)>>1)|((b[k+2]&1)<<10));
  return true;
 }
}
class Xbox:IDisposable {
 IDisposable client;
 object target;
 MethodInfo axis,slider,buttons,submit,disconnect;
 object[] axes,sliders;
 static object Key(MethodInfo m,string key){
  Type t=m.GetParameters()[0].ParameterType;
  return t.InvokeMember(key,BindingFlags.Public|BindingFlags.Static|BindingFlags.GetField|BindingFlags.GetProperty,null,null,null);
 }
 Action<Pad> transmit;
 Action<Pad> CompileSend(){
  var p=Expression.Parameter(typeof(Pad),"pad");
  Func<MethodInfo,Expression[],Expression> call=(m,a)=>Expression.Call(Expression.Constant(target,m.DeclaringType),m,a);
  var steps=new System.Collections.Generic.List<Expression>();
  steps.Add(call(buttons,new Expression[]{Expression.Field(p,"buttons")}));
  string[] names={"lx","ly","rx","ry","lt","rt"};
  for(int i=0;i<6;i++){
   MethodInfo method=i<4?axis:slider;
   steps.Add(call(method,new Expression[]{Expression.Constant(i<4?axes[i]:sliders[i-4],method.GetParameters()[0].ParameterType),Expression.Field(p,names[i])}));
  }
  steps.Add(call(submit,new Expression[0]));
  return Expression.Lambda<Action<Pad>>(Expression.Block(steps),p).Compile();
 }
 public Xbox(string path){
  try{
   using(var sha=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","")!="4458301000B732D115521E99F9936F4EDB70D6CEB3036EF158715E0E6B8902E0")throw new InvalidDataException("Unexpected ViGEm library");
   Type c=Assembly.LoadFrom(path).GetType("Nefarius.ViGEm.Client.ViGEmClient",true);
   client=(IDisposable)Activator.CreateInstance(c);
   var create=c.GetMethods().First(m=>m.Name=="CreateXbox360Controller"&&m.GetParameters().All(x=>x.IsOptional));
   target=create.Invoke(client,create.GetParameters().Select(x=>Type.Missing as object).ToArray());
   Type type=target.GetType();
   Func<string,MethodInfo> find=name=>type.GetInterfaces().SelectMany(x=>x.GetMethods()).First(m=>m.Name==name && (name!="SetAxisValue" && name!="SetSliderValue" || m.GetParameters()[0].ParameterType!=typeof(int)));
   axis=find("SetAxisValue");slider=find("SetSliderValue");buttons=find("SetButtonsFull");
   submit=find("SubmitReport");disconnect=find("Disconnect");
   axes=new[]{"LeftThumbX","LeftThumbY","RightThumbX","RightThumbY"}.Select(x=>Key(axis,x)).ToArray();
   sliders=new[]{"LeftTrigger","RightTrigger"}.Select(x=>Key(slider,x)).ToArray();
   find("set_AutoSubmitReport").Invoke(target,new object[]{false});
   transmit=CompileSend();find("Connect").Invoke(target,null);
  }catch{Dispose();throw;}
 }
 public void Send(Pad p){transmit(p);}
 public void Dispose(){
  try{if(disconnect!=null)disconnect.Invoke(target,null);}catch{}
  if(client!=null)client.Dispose();
 }
}
class Receiver:Control {
 [StructLayout(LayoutKind.Sequential)]struct Device{public ushort page,usage;public uint flags;public IntPtr hwnd;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterRawInputDevices(Device[] d,uint n,int size);
 [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr raw,uint cmd,byte[] data,ref uint size,uint header);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint GetRawInputDeviceInfo(IntPtr h,uint cmd,StringBuilder name,ref uint len);
 IntPtr source;
 bool bt;
 Xbox xbox;
 Pad last;

 readonly object gate=new object();
 readonly byte[] buffer=new byte[65536];
 readonly long[] samples=new long[2048];
 int cursor,total;
 string mode="",problem="";
 public void Snapshot(out Pad p,out string connected,out string error,out bool running){
  lock(gate){p=last;connected=mode;error=problem;running=xbox!=null;}
 }
 public string Timing(){
  long[] copy;
  lock(gate){if(total==0)return "USB / Bluetooth    •    5 ms target";copy=new long[total];Array.Copy(samples,copy,total);}
  Array.Sort(copy);
  double factor=1000.0/Stopwatch.Frequency;
  return string.Format("Processing   P95  {0:F3} ms    /    Max  {1:F3} ms    /    >5 ms  {2}",copy[(copy.Length-1)*95/100]*factor,copy[copy.Length-1]*factor,copy.Count(x=>x*factor>5));
 }
 public void StartPad(string dll){
  if(source==IntPtr.Zero)throw new InvalidOperationException();
  var x=new Xbox(dll);
  try{x.Send(last);}catch{x.Dispose();throw;}
  lock(gate){xbox=x;problem="";cursor=total=0;}
 }
 public void Halt(){
  Xbox previous;
  lock(gate){previous=xbox;xbox=null;problem="";}
  if(previous!=null)previous.Dispose();
 }
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);
  if(!RegisterRawInputDevices(new[]{new Device{page=1,usage=5,flags=0x2100,hwnd=Handle}},1,Marshal.SizeOf(typeof(Device))))throw new System.ComponentModel.Win32Exception();
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0xfe&&m.WParam.ToInt32()==2&&m.LParam==source&&source!=IntPtr.Zero){
   Halt();source=IntPtr.Zero;lock(gate){mode="";last=new Pad();}
  }
  if(m.Msg==0xff)Read(m.LParam);
  base.WndProc(ref m);
 }
 void Read(IntPtr raw){
  long begin=Stopwatch.GetTimestamp();uint n=0;const int h=24;
  GetRawInputData(raw,0x10000003,null,ref n,h);
  if(n<33||n>65536)return;
  byte[] b=buffer;
  if(GetRawInputData(raw,0x10000003,b,ref n,h)!=n||BitConverter.ToInt32(b,0)!=2)return;
  IntPtr dev=new IntPtr(BitConverter.ToInt64(b,8));
  if(source!=IntPtr.Zero&&source!=dev)return;
  if(source==IntPtr.Zero){
   uint len=1024;var name=new StringBuilder(1024);
   GetRawInputDeviceInfo(dev,0x20000007,name,ref len);
   string id=name.ToString().ToUpperInvariant();
   if(!id.Contains("054C")||!(id.Contains("PID_0CE6")||id.Contains("PID&0CE6")||id.Contains("PID_0DF2")||id.Contains("PID&0DF2")))return;
   bt=id.Contains("BTH")||id.Contains("VID&")||id.Contains("00001124");
  }
  int size=BitConverter.ToInt32(b,h),count=BitConverter.ToInt32(b,h+4);
  if(size<10||count<1||count>(n-32)/size)return;
  for(int j=0;j<count;j++){
   Pad p;if(!Pad.Parse(b,32+j*size,size,bt,out p))continue;
   source=dev;
   lock(gate){last=p;if(mode=="")mode=bt||size!=64?"Bluetooth":"USB";}
   if(xbox!=null){
    
    try{
     xbox.Send(p);
     long elapsed=Stopwatch.GetTimestamp()-begin;
     lock(gate){samples[cursor]=elapsed;cursor=(cursor+1)%samples.Length;if(total<samples.Length)total++;}
    }catch{Halt();lock(gate)problem="تعذر إرسال الأزرار";}
   }
  }
 }

}
class Bridge:Form {
 Receiver receiver;
 bool running;
 string connected="";
 int ticks;
 System.Threading.Thread thread;
 void Boot(){
  Exception failure=null;
  using(var ready=new System.Threading.ManualResetEvent(false)){
   thread=new System.Threading.Thread(new System.Threading.ThreadStart(delegate{
    try{receiver=new Receiver();var handle=receiver.Handle;}catch(Exception ex){failure=ex;ready.Set();return;}
    ready.Set();
    try{Application.Run();}finally{receiver.Halt();receiver.Dispose();}
   }));
   thread.IsBackground=true;thread.SetApartmentState(System.Threading.ApartmentState.STA);thread.Start();ready.WaitOne();
  }
  if(failure!=null)throw failure;
 }

 Label input,output,values,pressed;
 Button start;
 string dll=Bundle.Client;
 Color mint=Color.FromArgb(97,238,199);
 Label Line(string text,int y,int size,Color color){
  var l=new Label{Text=text,Bounds=new Rectangle(24,y,492,36),TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",size,FontStyle.Bold),ForeColor=color};
  Controls.Add(l);return l;
 }
 Button Btn(string text,int x,int y,int w,Color bg){
  var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,44),FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=Color.FromArgb(18,25,36),Font=new Font("Segoe UI",11,FontStyle.Bold)};
  b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
 }
 static bool HasDriver(){using(var k=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus"))return k!=null;}
 static void Launch(string target,string args){
  try{Process.Start(target,args);}catch{MessageBox.Show("افتح يدويًا من ويندوز"+Environment.NewLine+(args==""?target:args),"Turki Control");}
 }
 public Bridge(){
  Text="Turki Control   /   0.2.5";ClientSize=new Size(540,540);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Color.FromArgb(17,23,35);
  Line("TURKI CONTROL",18,21,mint);Line("DualSense    →    Xbox 360",55,11,Color.Silver);
  input=Line("وصّل اليد بالسلك أو البلوتوث واضغط أي زر",105,14,Color.White);
  pressed=Line("×  A      ○  B      □  X      △  Y",149,14,mint);
  values=Line("LT   0       RT   0",190,10,Color.Silver);
  output=Line("وضع اختبار الأزرار",237,12,Color.White);
  start=Btn("تشغيل محاكاة إكس بوكس",24,285,492,mint);
  var timing=Line("جارٍ فحص التعريف",394,10,mint);
  Line("تعمل محليًا • بدون حساب أو إنترنت",435,10,Color.Silver);
  bool launchOnce=true;
  start.Click+=delegate{
   launchOnce=false;
   if(running){Stop();return;}
   if(connected==""){output.Text="وصّل اليد واضغط زر أولًا";return;}
   if(!HasDriver()){Bundle.Setup();if(!HasDriver())return;}
   start.Enabled=false;
   try{
    if(connected==""||IsDisposed)return;
    receiver.Invoke(new Action(()=>receiver.StartPad(dll)));running=true;start.Text="إيقاف المحاكاة";output.Text="المحاكاة تعمل • افتح اللعبة الآن";
   }catch(Exception ex){Stop();output.Text="تعذّر تشغيل المحاكاة • افحص التعريف ثم أعد المحاولة";MessageBox.Show("تعذّر الاتصال بيد Xbox الافتراضية. تأكد من اكتمال تثبيت التعريف وأغلق برامج المحاكاة الأخرى ثم أعد المحاولة.\n"+ex.GetBaseException().Message,"Turki Control");}
   finally{start.Enabled=true;}
  };
  Btn("التعريف والتراخيص",24,345,236,Color.LightSteelBlue).Click+=delegate{if(!HasDriver())Bundle.Setup();else Bundle.Notices();};
  Btn("اختبار ويندوز",280,345,236,Color.LightSteelBlue).Click+=delegate{Launch(Path.Combine(Environment.SystemDirectory,"control.exe"),"joy.cpl");};
  var contact=Btn("Instagram  @ql1ik",280,480,236,mint);
  contact.AccessibleDescription="الدعم والاقتراحات عبر إنستغرام";
  contact.Click+=delegate{
   if(MessageBox.Show("فتح حساب @ql1ik على إنستغرام للدعم والاقتراحات؟\nلن يرسل البرنامج تقرير جهازك أو أي رسالة.","Turki Control",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
    Launch("https://www.instagram.com/ql1ik/","");
  };
  Btn("تقرير الدعم المحلي",24,480,236,Color.LightSteelBlue).Click+=delegate{
   string build=Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","?"));
   bool driver=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus")!=null;
   string report="Turki Control 0.2.5 | Windows x64 build "+build+"\nDualSense: "+(connected==""?"—":connected)+"\nViGEmBus: "+(driver?"Detected":"Not detected")+"\nClient DLL: "+(File.Exists(dll)?"Yes":"No")+"\n"+receiver.Timing();
   if(MessageBox.Show(report+"\n\nهل تريد نسخ التقرير؟ لن يتم إرساله تلقائيًا.","Turki Control",MessageBoxButtons.YesNo)==DialogResult.Yes)Clipboard.SetText(report);
  };
  Boot();
  var timer=new Timer{Interval=80};
  timer.Tick+=delegate{
   
   Pad last;string problem;bool previous=running;
   receiver.Snapshot(out last,out connected,out problem,out running);
   if(ticks++%12==0)timing.Text=running?receiver.Timing():HasDriver()?"تعريف ViGEmBus موجود":"ثبّت تعريف ViGEmBus لتشغيل المحاكاة";
   if(previous&&!running){start.Text="تشغيل محاكاة إكس بوكس";output.Text=problem==""?"وضع اختبار الأزرار":problem;}
   if(connected==""){launchOnce=true;input.Text="وصّل اليد واضغط أي زر";pressed.Text=values.Text="";return;}
   input.Text="DualSense   •   "+connected;
   if(launchOnce && !running && start.Enabled && File.Exists(dll) && (ticks==1 || ticks%6==0) && HasDriver()){launchOnce=false;start.PerformClick();}
   string[] keys={"↑","↓","←","→","Menu","View","L3","R3","LB","RB","Guide","","A","B","X","Y"};
   pressed.Text=last.buttons==0?"×  A      ○  B      □  X      △  Y":string.Join("  ",keys.Where((v,i)=>(last.buttons&(1<<i))!=0));
   values.Text=string.Format("L  {0}, {1}      R  {2}, {3}      LT  {4}     RT  {5}",last.lx,last.ly,last.rx,last.ry,last.lt,last.rt);
  };timer.Start();
  FormClosed+=delegate{timer.Dispose();receiver.BeginInvoke(new Action(()=>Application.ExitThread()));thread.Join(1500);};
 }
 void Stop(){if(IsDisposed)return;receiver.Invoke(new Action(receiver.Halt));running=false;start.Text="تشغيل محاكاة إكس بوكس";output.Text="وضع اختبار الأزرار";}
 [STAThread] static int Main(string[] args){
  if(args.Length>0&&args[0]=="test"){
   Bundle.Test(); int tests=0;
   foreach(int size in new[]{64,78,10}){
    byte[] b=new byte[size];b[0]=(byte)(size==78?49:1);
    int a=size==78?2:1,k=a+(size==10?4:7),t=a+(size==10?7:4);
    b[a]=255;b[a+1]=0;b[a+2]=128;b[a+3]=128;b[t]=123;b[t+1]=255;
    for(int i=0;i<4;i++){
     b[k]=(byte)(8|(16<<i));Pad p;
     if(!Pad.Parse(b,0,size,size!=64,out p)||p.buttons!=new[]{16384,4096,8192,32768}[i]||p.lt!=123||p.rt!=255||p.lx!=32767||p.ly!=32767||p.rx!=0||p.ry!=0)return 1;
     tests++;
    }
   }
   using(var receiver=new Receiver()){Console.WriteLine("Raw input: "+receiver.Handle);}
   var bench=new byte[64];bench[0]=1;bench[8]=40;Pad sample;
   long sum=0;
   var clock=Stopwatch.StartNew();
   for(int q=0;q<1000000;q++){bench[1]=(byte)q;Pad.Parse(bench,0,64,false,out sample);sum+=sample.lx;}
   Console.WriteLine("Parser only, mean ms: "+(clock.Elapsed.TotalMilliseconds/1000000).ToString("F7")+" checksum "+sum); Console.WriteLine(tests+" passed");return 0;
  }
  bool first;
  using(var singleton=new System.Threading.Mutex(true,@"Local\TurkiControlOffline024",out first)){
  if(!first){MessageBox.Show("البرنامج يعمل بالفعل. افتح نافذته من شريط المهام.","Turki Control");return 0;}
  Application.EnableVisualStyles();

  try{Bundle.Prepare();if(!HasDriver())Bundle.Setup();}catch(Exception ex){MessageBox.Show(ex.Message,"Turki Control");return 2;}
  using(var bridge=new Bridge()){
   if(args.Length==1&&args[0]=="smoke"){bridge.Shown+=delegate{bridge.Close();};}
   Application.Run(bridge);
  }return 0;
  }
 }
}
