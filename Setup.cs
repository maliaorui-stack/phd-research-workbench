using System;
using System.IO;
using System.Text;
using System.Linq;
using System.IO.Compression;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Collections.Generic;
class Setup {
 const string app=@"博士科研\11_科研助手配置\工作台2.0";
 static bool Allowed(string key){
   return key=="研究课题.md"||Regex.IsMatch(key,@"^博士科研/(0[0-9]|10)_[^/]+/")||Regex.IsMatch(key,@"^博士科研/[^/]+\.md$")||Regex.IsMatch(key,@"^机械研究进展/[^/]+\.(docx|pdf|md)$");
 }
 static void Extract(ZipArchive z,string folder,bool data){
   if(data&&(z.GetEntry("LabBackup2.txt")==null||z.GetEntry("研究课题.md")==null||z.GetEntry("博士科研/00_科研总控/当前科研进度.md")==null))throw new IOException("请选择工作台 2.0 导出的数据 ZIP。");
   foreach(var f in z.Entries){
    string key=f.FullName.Replace('\\','/');
    if(key.EndsWith("/")||key=="LabBackup2.txt")continue;
    if(key.Contains(":")||key.Split('/').Any(x=>x==".."||x=="."||x==""||x.EndsWith(".")||x.EndsWith(" ")))throw new IOException("无效相对路径 "+key);
    if(data&&!Allowed(key))throw new IOException("备份包含不支持的位置 "+key);
    string dest=Path.GetFullPath(Path.Combine(folder,key));
    if(!dest.StartsWith(folder+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("请检查目录路径");
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    f.ExtractToFile(dest,false);
   }
 }
 static string Install(string dest,string zip,bool link){
   var folder=Path.GetFullPath(dest).TrimEnd('\\');
   if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("为保护原资料，请换一个尚不存在的目录名。");
   if(!string.IsNullOrEmpty(zip)&&!File.Exists(zip))throw new IOException("找不到数据包。");
   string temp=folder+"-安装中-"+Guid.NewGuid().ToString("N").Substring(0,6);
   Directory.CreateDirectory(temp);
   var asm=Assembly.GetExecutingAssembly();
   using(var payload=new ZipArchive(asm.GetManifestResourceStream("app.zip"),ZipArchiveMode.Read))Extract(payload,temp,false);
   if(!string.IsNullOrEmpty(zip)){
     using(var data=ZipFile.OpenRead(zip))Extract(data,temp,true);
   }
   using(var seed=new ZipArchive(asm.GetManifestResourceStream("seed.zip"),ZipArchiveMode.Read)){
    foreach(var f in seed.Entries){
     string target=Path.Combine(temp,f.FullName);
     if(f.FullName.EndsWith("/"))Directory.CreateDirectory(target);
     else if(!File.Exists(target)){Directory.CreateDirectory(Path.GetDirectoryName(target));f.ExtractToFile(target);}
    }
   }
   string docs=Path.Combine(temp,"博士科研");
   foreach(string d in new[]{"00_科研总控","01_理论知识库","02_论文与文献库","03_数学建模与推导","04_科研程序与算法","05_仿真实验","06_宇树G1机器人","07_创新想法与查新","08_论文写作","09_科研日志","10_科研图表"})Directory.CreateDirectory(Path.Combine(docs,d));
   Directory.Move(temp,folder);
   string bin=Path.Combine(folder,app),exe=Path.Combine(bin,"Research.exe");
   if(link){
    string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    string title="博士科研工作台 2.0";int k=1;
    string file=Path.Combine(desktop,title+".lnk");
    while(File.Exists(file))file=Path.Combine(desktop,title+" ("+(++k)+").lnk");
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    dynamic shortcut=shell.CreateShortcut(file);shortcut.TargetPath=exe;shortcut.WorkingDirectory=bin;shortcut.IconLocation=exe+",0";shortcut.Save();
   }
   return exe;
 }
 [STAThread] static int Main(string[] args){
  if(args.Length>=2&&args[0]=="--verify"){
    try{Install(args[1],args.Length>2?args[2]:"",false);return 0;}catch(Exception e){File.WriteAllText(Path.Combine(Path.GetTempPath(),"Research2-verify-"+Process.GetCurrentProcess().Id+".txt"),e.ToString());return 1;}
  }
  Application.EnableVisualStyles();var win=new Form{Text="博士科研工作台 2.0   /   安装与迁移",ClientSize=new Size(660,396),StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,Font=new Font("Microsoft YaHei UI",10),BackColor=Color.FromArgb(243,247,246),ForeColor=Color.FromArgb(23,55,57),Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)};
  Action<string,int> label=(s,y)=>win.Controls.Add(new Label{Text=s,Left=28,Top=y,Width=610,Height=30});
  win.Controls.Add(new Label{Text="博士科研工作台   2.0",Left=26,Top=22,Width=610,Height=45,Font=new Font("Microsoft YaHei UI",17,FontStyle.Bold)});
  label("本地安装，无需账号。换机时先选择你自己导出的 ZIP，留空则新建工作区。",75);
  label("迁移包（可选，只选择可信的个人备份）",113);
  var zip=new TextBox{Left=30,Top=142,Width=490};
  var open=new Button{Text="选择 ZIP",Left=532,Top=139,Width=96,Height=33};
  open.Click+=(s,e)=>{using(var sel=new OpenFileDialog{Filter="科研数据 ZIP|*.zip"})if(sel.ShowDialog()==DialogResult.OK)zip.Text=sel.FileName;};
  label("新工作区（指定尚未存在的文件夹，将建立桌面快捷方式）",191);
  var dir=new TextBox{Left=30,Top=221,Width=490,Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"博士科研工作区2.0")};
  var pick=new Button{Text="选择位置",Left=532,Top=218,Width=96,Height=33};
  pick.Click+=(s,e)=>{using(var sel=new FolderBrowserDialog())if(sel.ShowDialog()==DialogResult.OK)dir.Text=Path.Combine(sel.SelectedPath,"博士科研工作区2.0");};
  label("已有资料保留原样。安装后可在「助手与建立命令」中单独配置模型。",274);
  var ok=new Button{Left=436,Top=320,Width=192,Height=49,Text="安装并启动",BackColor=Color.FromArgb(8,120,101),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
  ok.Click+=(s,e)=>{try{ok.Enabled=false;win.UseWaitCursor=true;ok.Text="安装中…";win.Refresh();var path=Install(dir.Text.Trim(),zip.Text.Trim(),true);Process.Start(path);win.Close();}catch(Exception ex){MessageBox.Show(ex.Message,"安装提示");}finally{win.UseWaitCursor=false;ok.Enabled=true;ok.Text="安装并启动";}};
  win.Controls.AddRange(new Control[]{zip,open,dir,pick,ok});Application.Run(win);return 0;
 }
}
