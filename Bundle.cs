using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Security.Cryptography;
static class Bundle {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TurkiControl","Runtime024");
 public static string Client=Path.Combine(root,"Nefarius.ViGEm.Client.dll");
 static string setup=Path.Combine(root,"ViGEmBus_1.22.0.exe");
 static string notice=Path.Combine(root,"NOTICE.txt");
 static string Digest(Stream stream){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");}
 static void Extract(string name,string path,string hash){
  using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
   if(hash==null)hash=Digest(src);
   if(File.Exists(path)){using(var f=File.OpenRead(path))if(Digest(f)==hash)return;throw new InvalidDataException("Unexpected file: "+path);}
   src.Position=0;
   using(var dest=File.Open(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
    src.CopyTo(dest);dest.Position=0;
    if(Digest(dest)!=hash)throw new InvalidDataException(name);
   }
  }
 }
 const string driverHash="89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A";
 public static void Test(){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Driver"))if(Digest(s)!=driverHash)throw new InvalidDataException();
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Client"))if(Digest(s)!="4458301000B732D115521E99F9936F4EDB70D6CEB3036EF158715E0E6B8902E0")throw new InvalidDataException();
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Notices"))if(s.Length<2000)throw new InvalidDataException();
 }
 public static void Prepare(){
  Directory.CreateDirectory(root);
  Extract("Notices",notice,null);
  Extract("Client",Client,"4458301000B732D115521E99F9936F4EDB70D6CEB3036EF158715E0E6B8902E0");
 }
 public static void Setup(){
  if(MessageBox.Show("تحتاج محاكاة Xbox إلى تعريف ViGEmBus 1.22.0 المرفق من Nefarius. توقف تطوير التعريف. قد يطلب ويندوز صلاحية مسؤول. هل تريد فتح المثبّت الآن؟","Turki Control",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;
  try{
   Extract("Driver",setup,driverHash);
   using(var file=File.Open(setup,FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(Digest(file)!=driverHash)throw new InvalidDataException();
    using(var p=Process.Start(new ProcessStartInfo(setup){UseShellExecute=true,WorkingDirectory=root})){p.WaitForExit();}
   }
  }catch(Exception ex){MessageBox.Show(ex.Message,"ViGEmBus");}
 }
 public static void Notices(){MessageBox.Show(File.ReadAllText(notice),"Third-party licenses");}
}
