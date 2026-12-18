using System.Windows.Input;
using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Runtime.InteropServices;
using System.IO.Compression;
using Microsoft.Win32;

partial class Research {
 static string dbPath=control+"科研统计.sqlite";
 [DllImport("winsqlite3.dll",CharSet=CharSet.Unicode,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open16(string name,out IntPtr db);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int bytes,out IntPtr stmt,IntPtr tail);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr stmt);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr stmt);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_errmsg16(IntPtr db);
 static List<string> Sql(string query){
  var rows=new List<string>(); IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
  try{
   if(sqlite3_open16(dbPath,out db)!=0)throw new IOException("统计库无法打开");
   if(sqlite3_prepare16_v2(db,query,-1,out stmt,IntPtr.Zero)!=0)throw new Exception(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
   int state;while((state=sqlite3_step(stmt))==100)rows.Add(Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0)));
   if(state!=101)throw new Exception(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
   return rows;
  }finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);if(db!=IntPtr.Zero)sqlite3_close(db);}
 }
 static string Q(string s){return "'"+s.Replace("'","''")+"'";}
 static Stopwatch sw=new Stopwatch(); static string tracked; static int saved=0; 
 static string Elapsed(int sec){return (sec/60).ToString("00")+":"+(sec%60).ToString("00");}
 static int Total(){return int.Parse(Sql("SELECT IFNULL(sum(sec),0) FROM focus WHERE stamp="+Q(DateTime.Today.ToString("yyyy-MM-dd"))).First());}
 static void RecordTime(string id,int n){
   Sql("INSERT INTO focus VALUES("+Q(DateTime.Now.ToString("yyyy-MM-dd"))+","+Q(id)+","+n+")");
 }
 static void Flush(){
   int now=(int)sw.Elapsed.TotalSeconds;
   if(now>saved){RecordTime(tracked,now-saved);saved=now;}
 }
 static void Pause(){
   sw.Stop();Flush();sw.Reset();saved=0;B("Clock").Content="开始计时";DisplayTime();
 }
 static int before;
 static void DisplayTime(){before=Total();T("Focus").Text="今天已专注  "+Elapsed(before);}
 static void Recommend(){
   var tasks=day.items.Where(a=>a.Groups[1].Value==" ").Select(a=>a.Groups[2].Value.Trim()).ToList();
   int time=int.Parse(minutes);
   string suggestion;
   if(tasks.Count==0)suggestion="当天已完成，可做一次复盘或切换学习日。";
   else if(time>=180)suggestion="先看导读与论文，再动手验证，预留 15 分写日志。";
   else {
    var work=tasks.FirstOrDefault(s=>s.Contains("P0")&&!s.Contains("实耗")&&!s.Contains("顺延"));
    var read=tasks.FirstOrDefault(s=>s.Contains("P1"));
    var t=time<=45?(read??work):(work??read);
    suggestion=t==null?tasks.Last():(time==15?"只核一个数或读一张图，写下结论  ·  ":time==30?"摘一条证据并记录出处  ·  ":time==45?"推导并手算一个例子  ·  ":"先完成最小可运行步骤  ·  ")+t;
   }
   T("Suggest").Text=minutes+" 分钟建议    "+suggestion;
 }
 static Button Btn(string title,Action action){
    var b=new Button{Content=title,Margin=new Thickness(0,3,8,4),Padding=new Thickness(11,7,11,7)};
    b.Click+=(s,e)=>{try{action();}catch(Exception ex){MessageBox.Show(ex.Message,"操作提示");}};return b;
 }
 static Window Dialog(string title,UIElement content){
   var tempWindow=new Window{Title=title,Owner=w,Width=Math.Min(930,SystemParameters.WorkArea.Width-30),Height=Math.Min(710,SystemParameters.WorkArea.Height-35),Background=Color("#F3F6F6"),Foreground=Color("#173739"),WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily,FontSize=14,Content=content}; if(w.Left < -4000){tempWindow.WindowStartupLocation=WindowStartupLocation.Manual;tempWindow.Left=w.Left;tempWindow.ShowInTaskbar=false;}return tempWindow;
 }
 static TextBlock Label(string s){return new TextBlock{Text=s,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,8),Foreground=Color("#31575A")};}
 static TextBox Input(string s){return new TextBox{Text=s,Padding=new Thickness(10,7,10,7),VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,6)};}
 static void Top(DockPanel p,UIElement a){DockPanel.SetDock(a,Dock.Top);p.Children.Add(a);}
 static void Report(string name,string s){
  var t=Input(s);t.AcceptsReturn=true;t.IsReadOnly=true;t.VerticalContentAlignment=VerticalAlignment.Top;t.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;t.TextWrapping=TextWrapping.Wrap;TextBlock.SetLineHeight(t,26);
  var p=new DockPanel{Margin=new Thickness(22)};Top(p,Btn("保存到科研日志",()=>{string dest=log+name+"_"+Unique()+".md";File.WriteAllText(dest,t.Text);Open(dest);}));p.Children.Add(t);Dialog(name,p).ShowDialog();
 }
 static string Unique(){return DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,4);}
 static string Review(){
    var counts=Sql("SELECT stamp||'    '||task||'    '||sum(sec)||' 秒' FROM focus GROUP BY stamp,task ORDER BY stamp DESC LIMIT 50");
    string week=DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd");
    return "# 进度快照    "+DateTime.Today.ToString("yyyy-MM-dd")+"\r\n最近 7 天专注时长（分:秒）  "+Elapsed(int.Parse(Sql("SELECT IFNULL(sum(sec),0) FROM focus WHERE stamp>="+Q(week)).First()))+"\r\nG1 本地打卡  "+Sql("SELECT COUNT(*) FROM course").First()+" / 42 天\r\n待复习笔记  "+Sql("SELECT COUNT(*) FROM cards WHERE due<="+Q(DateTime.Today.ToString("yyyy-MM-dd"))).First()+" 条已安排到期\r\n\r\n"+
    string.Join("\r\n",days.Select((y,j)=>new{d=y,w=j/7+1}).GroupBy(y=>y.w).Select(g=>"第 "+g.Key+" 周    已完成 "+g.Sum(y=>y.d.done)+" / "+g.Sum(y=>y.d.items.Count)+" 项"))+
    "\r\n\r\n待办优先项\r\n"+string.Join("\r\n",days.Where(y=>y.left!="").Take(3).Select(y=>y.id+"  "+y.left))+
    "\r\n\r\n专注明细（最近 50 组）\r\n"+string.Join("\r\n",counts)+"\r\n\r\n最近断点\r\n"+Tail();
 }
 static string[] forms={
 "本次目标|可用时间|最小可完成动作|判断依据|下次第一步",
 "知识点与前置概念|受力图和单位|物理意义|手算与自测|复习时最易错处",
 "题名、DOI 与版本|阅读页码、图号|假设与研究对象|方法、基线和指标|原文证据|我的解释及局限",
 "状态、坐标与假设|变量及量纲|公式与推导|极限情形|数值反例|仿真输入输出",
 "实验编号与假设|模型、版本与命令|组别、参数和种子|期望与实际结果|数据路径|失败原因或未知项",
 "课程日与资料|SIM 或实测、权限|版本、关节映射与单位|采集条件|结果、异常与下一步",
 "假设与相近工作|证据差距|反例|最小对照|撤回条件",
 "拟写章节与主张|引用与原始数据|图注与单位|局限|正文草稿"};
 static string Template(int i){return "# "+day.id+" · "+roles[i][0]+"   "+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"\r\n\r\n"+string.Join("\r\n\r\n",forms[i].Split('|').Select(x=>"## "+x+"\r\n"))+"\r\n";}
 static string RoleText(int i){
   return File.ReadAllText(Directory.GetFiles(app+"助手包","0"+(i+1)+" *.md").Single());
 }
 static void Notebook(int i){
   string dir=home+roles[i][4];
   var root=new DockPanel{Margin=new Thickness(20)};
   var window=Dialog(roles[i][0]+"    /    "+day.id,root);
   var controls=new WrapPanel(); Top(root,controls);
   var title=Input(day.id+"_"+roles[i][0]);title.Width=205;title.Margin=new Thickness(0,2,10,4);controls.Children.Add(title);
   var info=Label("新建一份记录，或者在下方选取已有记录。保存时会生成新版本。");
   var text=Input(Template(i));text.AcceptsReturn=true;text.AcceptsTab=true;text.VerticalContentAlignment=VerticalAlignment.Top;text.TextWrapping=TextWrapping.Wrap;text.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;TextBlock.SetLineHeight(text,24);
   bool dirty=false;text.TextChanged+=(o,e)=>dirty=true;
   Func<bool> can=()=>!dirty||MessageBox.Show("放弃此次尚未保存的编辑？","切换记录",MessageBoxButton.YesNo)==MessageBoxResult.Yes;
   var search=Input("");search.Width=190;var list=new ListBox{Width=218,HorizontalContentAlignment=HorizontalAlignment.Stretch};
   var filter=Label("按文件名或正文搜索");
   Action reload=()=>{list.ItemsSource=Directory.GetFiles(dir,"*.md").OrderByDescending(File.GetLastWriteTime).Where(f=>Path.GetFileName(f).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0||File.ReadAllText(f).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).Select(Path.GetFileName).ToList();};
   search.TextChanged+=(s,e)=>Safe(reload);reload();
   list.MouseDoubleClick+=(s,e)=>{if(list.SelectedItem==null||!can())return;Safe(()=>{string file=(string)list.SelectedItem;title.Text=Path.GetFileNameWithoutExtension(file).Split(new[]{"__"},StringSplitOptions.None)[0];text.Text=File.ReadAllText(Path.Combine(dir,file));dirty=false;info.Text="已打开 "+file;});};
   controls.Children.Add(Btn("保存新版本",()=>{
     string name=string.Join("_",title.Text.Trim().Split(Path.GetInvalidFileNameChars())).Trim('.',' ');if(name.Length==0||name.Length>70)throw new Exception("文件标题应为 1–70 个字符。");
     var filename=name+"__"+Unique()+".md";using(var f=new StreamWriter(new FileStream(Path.Combine(dir,filename),FileMode.CreateNew)))f.Write(text.Text);
     dirty=false;reload();info.Text="已保存  "+filename;
   }));
   controls.Children.Add(Btn("新建",()=>{if(can()){title.Text=day.id+"_"+roles[i][0];text.Text=Template(i);dirty=false;}}));
   controls.Children.Add(Btn("打开目录",()=>Open(dir)));
   if(i==0){controls.Children.Add(Btn("查看统计",()=>Report("研究周报",Review())));controls.Children.Add(Btn("续排七天",Extend));}
   if(i==1){controls.Children.Add(Btn("打开导读",()=>{if(File.Exists(links[1]))Open(links[1]);else Guide(7);}));controls.Children.Add(Btn("自测复习",Cards));}
   if(i==2){controls.Children.Add(Btn("导入 PDF",()=>{var f=new OpenFileDialog{Filter="PDF|*.pdf"};if(f.ShowDialog()!=true)return;string dest=Path.Combine(dir,Path.GetFileName(f.FileName));if(!File.Exists(dest))File.Copy(f.FileName,dest);else if(!string.Equals(dest,f.FileName,StringComparison.OrdinalIgnoreCase))throw new Exception("库里有同名文件，请核对后改名。");text.AppendText("\r\n本地原文  ["+Path.GetFileName(dest)+"]("+Uri.EscapeDataString(Path.GetFileName(dest))+")\r\n");Open(dest);}));controls.Children.Add(Btn("论文清单",()=>Guide(6)));}
   if(i==3||i==4)controls.Children.Add(Btn("力矩计算",Calc));
   if(i==4){controls.Children.Add(Btn("运行脚本",PythonRun));controls.Children.Add(Btn("实验对比",Compare));}
   if(i==5){controls.Children.Add(Btn("本地打卡",CourseCheck));controls.Children.Add(Btn("可迁移课表",()=>Open(home+@"06_宇树G1机器人\G1实操计划42天.html")));controls.Children.Add(Btn("42 天课程",()=>Open(links[2])));controls.Children.Add(Btn("关联资料",Course));}
   if(i==6)controls.Children.Add(Btn("对照协议",()=>Guide(13)));
   if(i==7)controls.Children.Add(Btn("图表库",()=>Open(home+"10_科研图表")));
   Top(root,info);var left=new DockPanel{Margin=new Thickness(0,0,12,0)};Top(left,filter);Top(left,search);Top(left,Label("双击记录打开"));left.Children.Add(list);root.Children.Add(left);root.Children.Add(text);
   window.Closing+=(s,e)=>{if(!can())e.Cancel=true;};window.ShowDialog();
 }

 static void Extend(){
   if(File.ReadAllText(plan)!=source)throw new Exception("请刷新后再试。");
   var a=days.Last();int n=int.Parse(a.id.Substring(1));DateTime date=DateTime.ParseExact(a.date,"yyyy-MM-dd",CultureInfo.InvariantCulture);
   var p=new DockPanel{Margin=new Thickness(18)};var win=Dialog("续排七天",p);
   Top(p,Label("从 "+date.AddDays(1).ToString("yyyy-MM-dd")+" 起追加。每行是一天的核心任务，可在此改写。"));
   var tasks=new List<TextBox>();
   for(int k=1;k<=7;k++){int week=(n+k-1)/7+1;var match=Regex.Match(source,@"(?m)^\|W"+week+@" [^|]+\|([^|]+)\|([^|]+)\|");
    var box=Input((n+k)%7==0?"本周复盘与补缺":(match.Success?match.Groups[(n+k)%7<=2?1:2].Value:"按月目标安排一项可验证的任务"));Top(p,Label("D"+(n+k).ToString("00")+"   "+date.AddDays(k).ToString("MM-dd")));Top(p,box);tasks.Add(box);}
   Top(p,Btn("确认追加并备份",()=>{
    var build=new StringBuilder();int k=0;
    foreach(var box in tasks){k++; if(string.IsNullOrWhiteSpace(box.Text))throw new Exception("请补全任务。");build.AppendLine("### D"+(n+k).ToString("00")+" · "+date.AddDays(k).ToString("yyyy-MM-dd")).AppendLine("- [ ] P0 "+box.Text.Trim()).AppendLine("- [ ] P0 记录证据路径和下次第一步").AppendLine();}
    int index=source.IndexOf("\n## 12 ",StringComparison.Ordinal);if(index<0)throw new Exception("请保留 §12 标题。");
    Commit(source.Insert(index+1,build.ToString()));Load("D"+(n+1).ToString("00"));win.Close();
   }));win.ShowDialog();
 }
 static string RunDir(){string dir=home+"05_仿真实验\\"+day.id+"_"+Unique();Directory.CreateDirectory(dir);return dir;}
 static double Num(string t){double n;if(!double.TryParse(t,NumberStyles.Float,CultureInfo.InvariantCulture,out n)||double.IsInfinity(n)||double.IsNaN(n)||n<0||n>1e7)throw new Exception("请输入有效的非负数，使用小数点。");return n;}
 static string N(double x){return x.ToString("0.######",CultureInfo.InvariantCulture);}
 static string Series(string m,string l,string tau,string a){
  double load=Num(m)*Num(l)*9.81;string s="alpha,mass_kg,arm_m,max_Nm,demand_Nm,margin_Nm\r\n";
  foreach(var t in a.Split(new[]{',','，',' '},StringSplitOptions.RemoveEmptyEntries)){double x=Num(t);if(x>1)throw new Exception("比例不能大于 1。");s+=N(x)+","+N(Num(m))+","+N(Num(l))+","+N(Num(tau))+","+N(load)+","+N(Num(tau)*x-load)+"\r\n";}
  return s;
 }
 static void Calc(){
   var panel=new DockPanel{Margin=new Thickness(22)};var win=Dialog("单杆静态力矩   /   教学模型",panel);
   Top(panel,Label("裕度 = 可用比例 × 额定力矩 − 质量 × 9.81 × 水平力臂。数值为教学参数，不能代替 G1 规格。"));
   var line=new WrapPanel();Top(panel,line);var boxes=new List<TextBox>();int j=0;
   foreach(string title in new[]{"质量 kg","力臂 m","额定 N·m","比例（逗号分隔）"}){var cell=new StackPanel();line.Children.Add(cell);cell.Children.Add(Label(title));var b=Input(new[]{"8","0.3","30","1,0.8,0.6"}[j++]);b.Width=j==4?280:128;b.Margin=new Thickness(0,2,12,7);cell.Children.Add(b);boxes.Add(b);}
   var chart=new StackPanel();var buttons=new WrapPanel();Top(panel,buttons);var output=Label("");Top(panel,output);panel.Children.Add(new ScrollViewer{Content=chart});
   Func<string> plot=()=>{
    string csv=Series(boxes[0].Text,boxes[1].Text,boxes[2].Text,boxes[3].Text);
    var rows=csv.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(x=>x.Trim().Split(',')).ToArray();if(rows.Length<1)throw new Exception("请填写比例。");chart.Children.Clear();
    double scale=Math.Max(0.001,rows.Max(r=>Math.Abs(double.Parse(r[5],CultureInfo.InvariantCulture))));
    foreach(var r in rows){double value=double.Parse(r[5],CultureInfo.InvariantCulture);chart.Children.Add(Label("α = "+r[0]+"       需求 "+r[4]+" N·m       裕度 "+r[5]+" N·m       "+(value<0?"超出上限":"静态可行")));
      var g=new Grid{Width=520,Height=19,HorizontalAlignment=HorizontalAlignment.Left,Background=Color("#E2ECEA")};
      g.Children.Add(new Border{Width=1,Background=Brushes.Gray});var bar=new Border{Background=Color(value<0?"#C45433":"#008372"),Width=255*Math.Abs(value)/scale,HorizontalAlignment=value<0?HorizontalAlignment.Right:HorizontalAlignment.Left,Margin=value<0?new Thickness(0,0,260,0):new Thickness(260,0,0,0)};g.Children.Add(bar);chart.Children.Add(g);}
    output.Text="以零为中线，负值在左，正值在右。";return csv;};
   buttons.Children.Add(Btn("重新计算",()=>plot()));
   buttons.Children.Add(Btn("保存 CSV 与图",()=>{string data=plot(),dir=RunDir();File.WriteAllText(dir+"\\margin.csv",data);chart.UpdateLayout();
      var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Max(chart.ActualWidth,540),(int)Math.Max(chart.ActualHeight,20),96,96,PixelFormats.Pbgra32);bitmap.Render(chart);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using(var f=File.Create(dir+"\\margin.png"))png.Save(f);output.Text=dir;Open(dir);}));
   plot();win.ShowDialog();
 }
 static void Compare(){
   var dlg=new OpenFileDialog{Title="选择本地 margin.csv，可多选不同批次",InitialDirectory=home+"05_仿真实验",Filter="单杆结果|*.csv",Multiselect=true};if(dlg.ShowDialog()!=true)return;
   string report="文件 / 最小裕度 / 超限点数 / 样本数\r\n";
   foreach(var name in dlg.FileNames){var lines=File.ReadAllLines(name);if(!lines[0].EndsWith(",margin_Nm"))throw new Exception("请使用力矩计算模块生成的 CSV。");var a=lines.Skip(1).Where(s=>s.Trim().Length>0).Select(s=>double.Parse(s.Split(',').Last(),CultureInfo.InvariantCulture)).ToArray();report+=Path.GetFileName(Path.GetDirectoryName(name))+"    "+N(a.Min())+" N·m    "+a.Count(v=>v<0)+" / "+a.Length+"\r\n";}
   Report("实验对比",report);
 }
 static void PythonRun(){
   var py=new OpenFileDialog{Title="选择已安装的 Python 解释器",Filter="Python|python.exe"};
   string pathFile=app+"本机Python.txt";
   string exe=File.Exists(pathFile)?File.ReadAllText(pathFile).Trim():"";
   if(!File.Exists(exe)||Keyboard.Modifiers==ModifierKeys.Shift){if(py.ShowDialog()!=true)return;exe=py.FileName;File.WriteAllText(pathFile,exe);}
   var f=new OpenFileDialog{Title="选择你信任的无交互脚本",Filter="Python|*.py",InitialDirectory=home+"04_科研程序与算法"};if(f.ShowDialog()!=true)return;
   if(MessageBox.Show("以当前用户权限运行本地脚本？仅运行本人确认过的程序。\n"+exe+"\n"+f.FileName,"运行到独立实验目录",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   string dir=RunDir(); File.Copy(f.FileName,dir+"\\source.py");File.WriteAllText(dir+"\\命令.txt",exe+" \""+f.FileName+"\"");
   var start=new ProcessStartInfo(exe,"-X utf8 \""+f.FileName+"\""){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   start.EnvironmentVariables["MPLBACKEND"]="Agg";var proc=Process.Start(start);
   var a=proc.StandardOutput.ReadToEndAsync();var b=proc.StandardError.ReadToEndAsync();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};timer.Tick+=(s,e)=>{if(!proc.HasExited||!a.IsCompleted||!b.IsCompleted)return;timer.Stop();Safe(()=>{File.WriteAllText(dir+"\\run.log","exit="+proc.ExitCode+"\r\n"+a.Result+"\r\n"+b.Result);MessageBox.Show("退出码 "+proc.ExitCode+"，结果见 "+dir);proc.Dispose();});};timer.Start();Open(dir);
 }
 static void Course(){
  using(var choose=new System.Windows.Forms.FolderBrowserDialog{Description="请选择课程根目录，直接包含 人形机器人视频课程 等目录"}){
   if(choose.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
   string original=home+@"06_宇树G1机器人\G1实操计划42天.html";
   string dst=app+"本机课程.html";int count=0;
   string html=Regex.Replace(File.ReadAllText(original),@"file:///E:/BaiduNetdiskDownload/[^/]+/([^""]+)",m=>{
     string path=Path.Combine(choose.SelectedPath,Uri.UnescapeDataString(m.Groups[1].Value));if(File.Exists(path))count++;return new Uri(path).AbsoluteUri;});
   if(count==0)throw new Exception("该目录没有匹配文件，原入口已保留。");
   File.WriteAllText(dst,html);links[2]=dst;MessageBox.Show("已匹配 "+count+" 个链接，原表保留。");Open(dst);
  }
 }

 static void Backup(string dest){
    string prefix=Path.GetFullPath(home);
    if(Path.GetFullPath(dest).StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new Exception("请选择博士科研目录以外的存放位置。");
    string tmp=dest+"."+Unique()+".tmp";
    using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
      Action<string> add=f=>{zip.CreateEntryFromFile(f,f.Substring(parent.Length+1).Replace('\\','/'),CompressionLevel.Fastest);};
      add(plan);
      Action<string> tree=null;
      tree=p=>{
       foreach(string path in Directory.GetFileSystemEntries(p)){
        var a=File.GetAttributes(path);if(a.HasFlag(FileAttributes.ReparsePoint))continue;
        if(a.HasFlag(FileAttributes.Directory)){if(!new[]{".venv","__pycache__",".git","node_modules"}.Contains(Path.GetFileName(path)))tree(path);}
        else if(!Regex.IsMatch(Path.GetFileName(path),@"(?i)^\.env($|\.)|^~\$|\.(tmp|pyc|key|pfx|pem)$"))add(path);
       }
      };
      foreach(var d in Directory.GetDirectories(home))if(Regex.IsMatch(Path.GetFileName(d),@"^(0\d|10)_")&&!File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint))tree(d);
      foreach(var f in Directory.GetFiles(home,"*.md"))if(Path.GetFileName(f)!="工作台使用说明.md")add(f);
      var refs=Regex.Matches(File.ReadAllText(plan),@"\(机械研究进展/([^/\\\r\n]+?\.(?:docx|md|pdf))\)").Cast<Match>().Select(m=>m.Groups[1].Value).Distinct();
      foreach(string name in refs){string f=Path.Combine(parent,"机械研究进展",name);if(File.Exists(f))add(f);}
      var meta=zip.CreateEntry("LabBackup2.txt");using(var s=new StreamWriter(meta.Open()))s.Write("Research 2.0 "+DateTime.Now);
    }
    File.Move(tmp,dest);
 }
 static void Export(){
   if(memo.Text.Trim().Length!=0){Say("请先保存断点，再导出。");return;}
   var dlg=new SaveFileDialog{Filter="工作台迁移包|*.zip",FileName="科研数据_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".zip",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.Desktop)};
   if(dlg.ShowDialog()!=true)return;
   if(File.Exists(dlg.FileName))throw new Exception("请换一个文件名，保留旧备份。");
   if(sw.IsRunning)Pause();
   w.IsEnabled=false;Say("正在备份，请保持文件不变…");
   var job=new System.ComponentModel.BackgroundWorker();job.DoWork+=(s,e)=>Backup(dlg.FileName);
   job.RunWorkerCompleted+=(s,e)=>{w.IsEnabled=true;Say(e.Error==null?"已导出  "+dlg.FileName+"   ·   在新电脑安装时选择此 ZIP。":"导出失败："+e.Error.Message);};job.RunWorkerAsync();
 }

 static void CourseCheck(){
   var entries=Regex.Matches(File.ReadAllText(home+@"06_宇树G1机器人\G1实操计划42天.html"),@"input type=checkbox>\s*([^<]+)</label>");
   var root=new DockPanel{Margin=new Thickness(24)};Top(root,Label("独立于浏览器的本地打卡，存入换机备份。按实际完成情况勾选。"));
   var summary=Label("");Top(root,summary);var items=new StackPanel();
   Action show=()=>summary.Text="已完成 "+Sql("SELECT COUNT(*) FROM course").First()+" / "+entries.Count+" 天";
   var checks=Sql("SELECT k FROM course");
   for(int j=0;j<entries.Count;j++){
     string k=(j+1).ToString();var box=new CheckBox{IsChecked=checks.Contains(k),Content=entries[j].Groups[1].Value.Trim(),Margin=new Thickness(0,7,0,7)};
     box.Click+=(s,e)=>Safe(()=>{Sql(box.IsChecked==true?"INSERT OR IGNORE INTO course VALUES("+Q(k)+")":"DELETE FROM course WHERE k="+Q(k));show();});items.Children.Add(box);
   }
   show();root.Children.Add(new ScrollViewer{Content=items});Dialog("G1 课程进度",root).ShowDialog();
 }
 static void Cards(){
   var p=new DockPanel{Margin=new Thickness(24)};Top(p,Label("左栏选一个笔记，先自测，再按记忆程度安排下一次复习。新记录默认今天复习。"));
   var list=new ListBox{Width=270,Margin=new Thickness(0,0,12,0)};var row=new WrapPanel();Top(p,row);p.Children.Add(list);
   var body=Input("");body.AcceptsReturn=true;body.VerticalContentAlignment=VerticalAlignment.Top;body.TextWrapping=TextWrapping.Wrap;body.IsReadOnly=true;body.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;p.Children.Add(body);
   var lookup=new Dictionary<string,string>();string dir=home+roles[1][4];
   Action reload=()=>{lookup.Clear();list.Items.Clear();
     foreach(string fn in Directory.GetFiles(dir,"*.md")){
       var key=Path.GetFileName(fn);
       var due=Sql("SELECT due FROM cards WHERE k="+Q(key)).FirstOrDefault()??DateTime.Today.ToString("yyyy-MM-dd");lookup[due+"   "+key]=fn;
     }
     foreach(var val in lookup.Keys.OrderBy(x=>x))list.Items.Add(val);
     body.Text=list.Items.Count==0?"请先在理论学习模块保存一条笔记。":"请选择左侧笔记，日期为下次复习日。";
   };reload();
   list.SelectionChanged+=(s,e)=>{if(list.SelectedItem!=null)body.Text="尝试复述核心概念和物理意义，再点击「显示笔记」。";};
   row.Children.Add(Btn("显示笔记",()=>{if(list.SelectedItem!=null)body.Text=File.ReadAllText(lookup[(string)list.SelectedItem]);}));
   foreach(int n in new[]{1,3,7,14})row.Children.Add(Btn(n+" 天后复习",()=>{if(list.SelectedItem==null)return;var key=Path.GetFileName(lookup[(string)list.SelectedItem]);Sql("INSERT OR REPLACE INTO cards VALUES("+Q(key)+","+Q(DateTime.Today.AddDays(n).ToString("yyyy-MM-dd"))+")");reload();}));
   Dialog("理论自测与复习",p).ShowDialog();
 }
 static void Local(){
   Sql("CREATE TABLE IF NOT EXISTS course(k TEXT PRIMARY KEY)");Sql("CREATE TABLE IF NOT EXISTS cards(k TEXT PRIMARY KEY,due TEXT)");
   Sql("CREATE TABLE IF NOT EXISTS focus (stamp TEXT,task TEXT,sec INTEGER)");DisplayTime();Recommend();
   var tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
   tick.Tick+=(s,e)=>{if(!sw.IsRunning)return;Safe(()=>{int sec=(int)sw.Elapsed.TotalSeconds;
     if(sec-saved>=30)Flush();B("Clock").Content="暂停  "+Elapsed(sec);T("Focus").Text="今天已专注  "+Elapsed(before+sec);
     if(sec>=int.Parse(minutes)*60){Pause();Say("本段计时结束，请记录成果与下一步。");}
   });};tick.Start();
   On("Clock",()=>{if(sw.IsRunning)Pause();else{DisplayTime();tracked=day.id;sw.Restart();B("Clock").Content="暂停  00:00";}});
   On("Weekly",()=>{Flush();Report("研究周报",Review());});
   On("Export",Export);On("Pack",()=>Open(app+"助手包"));On("Append",Extend);
   w.Closed+=(s,e)=>Safe(Pause);
   w.Closing+=(s,e)=>{if(!w.IsEnabled&&w.OwnedWindows.Count==0)e.Cancel=true;};
 }
 static void Extras(){
   if(!Series("8","0.3","30","1,0.8,0.6").Contains("-5.544"))throw new Exception("calc");
   var start=Total();RecordTime(day.id,62);if(Total()!=start+62)throw new Exception("DB");
   for(int j=0;j<8;j++){if(!RoleText(j).Contains("工作区")||!Directory.Exists(home+roles[j][4]))throw new Exception("助手与目录");}
   if(!Review().Contains("专注明细"))throw new Exception("统计");
   Backup(parent+"\\example.zip");
   var scenes=new Action[]{()=>Notebook(0),()=>Notebook(1),()=>Notebook(2),()=>Notebook(3),()=>Notebook(4),()=>Notebook(5),()=>Notebook(6),()=>Notebook(7),Calc,Extend,CourseCheck,Cards};
   foreach(var action in scenes){
      w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{foreach(Window child in w.OwnedWindows.Cast<Window>().ToArray())child.Close();}));
      action();
   }
 }
}
