using System.Windows.Controls.Primitives;
using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.Windows.Input;
using System.Globalization;

partial class Research {
 static string app=AppDomain.CurrentDomain.BaseDirectory;
 static string home=Path.GetFullPath(Path.Combine(app,@"..\..\"));
 static string parent=Path.GetDirectoryName(home.TrimEnd('\\'));
 static string plan=parent+@"\研究课题.md";
 static string control=home+@"00_科研总控\";
 static string progress=control+"当前科研进度.md";
 static string log=home+@"09_科研日志\";
 static string[] links={plan,parent+@"\机械研究进展\人形机器人动态运动能力建模与自适应控制研究综述_博士课题导读.docx",home+@"06_宇树G1机器人\G1实操计划42天.html",home,home+"02_论文与文献库",home+"04_科研程序与算法",home+"05_仿真实验",log,control,home+"工作台使用说明.md"};
 static Window w;
 static T Get<T>(string name) where T:class {return w.FindName(name) as T;}
 static Button B(string name){return Get<Button>(name);}
 static TextBlock T(string name){return Get<TextBlock>(name);}
 static Brush Color(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static void Say(string s){T("Status").Text=s;}
 static void Safe(Action a){try{a();}catch(Exception e){Say("操作未完成  ·  "+e.Message);}}
 static void On(string btn, Action a){ B(btn).Click+=(s,e)=>Safe(a);}
 static void Open(string p){
   if(p.EndsWith(".md",StringComparison.OrdinalIgnoreCase))Process.Start("notepad.exe","\""+p+"\"");
   else Process.Start(new ProcessStartInfo(p){UseShellExecute=true});
 }
 class Day{
   public string id,date;
   public List<Match> items=new List<Match>();
   public override string ToString(){return id+"   "+date;}
   public int done{get{return items.Count(i=>i.Groups[1].Value!=" ");}}
   public string left{get{return string.Join("；",items.Where(i=>i.Groups[1].Value==" ").Select(i=>i.Groups[2].Value.Trim()));}}
 }
 static string source,article,minutes="60";
 static List<Day> days;
 static Day day;
 static bool loading;
 static string[][] roles;
 static string[] glyphs={"E823","E82D","E721","E8EF","E943","E950","E9D5","E70F"};
 static TextBox memo;
 static ComboBox pick;
 static string draftId;
 static void Load(string wanted){
   string next=File.ReadAllText(plan,new UTF8Encoding(false,true));
   var list=new List<Day>(); Day d;
   var heads=Regex.Matches(next,@"(?m)^### (D\d+) *· *(\d{4}-\d\d-\d\d)|^## (.+)");

   for(int j=0;j<heads.Count;j++){
     if(!heads[j].Groups[1].Success)continue;
     d=new Day{id=heads[j].Groups[1].Value,date=heads[j].Groups[2].Value};list.Add(d);int end=j+1<heads.Count?heads[j+1].Index:next.Length;
     var re=new Regex(@"(?m)^- \[([ xX])\] ([^\r\n]+)");
     for(Match m=re.Match(next,heads[j].Index);m.Success&&m.Index<end;m=m.NextMatch())d.items.Add(m);
   }
   list.RemoveAll(y=>y.items.Count==0);
   if(list.Count==0)throw new Exception("计划中没有可识别的学习日，请检查 §11。");
   days=list;source=next;loading=true;
   pick.ItemsSource=days;
   pick.SelectedItem=days.Find(y=>y.id==wanted)??days.Find(y=>y.left!="")??days.Last();
   loading=false;Render();
 }
 static string Tail(){
   return File.ReadLines(progress).Reverse().FirstOrDefault(s=>s.Trim()!=""&&!s.StartsWith("#"))??"暂无记录";
 }
 static void Render(){
   if(sw.IsRunning&&day.id!=((Day)pick.SelectedItem).id)Pause();day=(Day)pick.SelectedItem;Recommend();
   int done=days.Sum(y=>y.done),total=days.Sum(y=>y.items.Count);
   T("Count").Text=done+" / "+total+" 项";
   Get<ProgressBar>("Bar").Value=100.0*done/total;
   T("Date").Text=DateTime.Now.ToString("yyyy 年 M 月 d 日   dddd",CultureInfo.GetCultureInfo("zh-CN"))+"     ·     "+days.Count(y=>y.left=="")+" / "+days.Count+" 个学习日已完成";
   B("Guide").Content=days.IndexOf(day)<7?"首周实操":"周计划";
   T("Summary").Text=day.id+"    /    已完成 "+day.done+" 项，共 "+day.items.Count+" 项"+(day.left==""?"    ·    本日已完成":"");
   B("Prev").IsEnabled=pick.SelectedIndex>0;B("Next").IsEnabled=pick.SelectedIndex<days.Count-1;
   var stack=Get<StackPanel>("Checks");stack.Children.Clear();
   foreach(var item in day.items){
     bool doneNow=item.Groups[1].Value!=" ";
     var line=new TextBlock{Text=item.Groups[2].Value.Trim(),TextWrapping=TextWrapping.Wrap,Foreground=Color(doneNow?"#77928F":"#1C3A40"),LineHeight=21};
     if(doneNow)line.TextDecorations=TextDecorations.Strikethrough;
     var cb=new CheckBox{IsChecked=doneNow,VerticalContentAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand,Content=line,Padding=new Thickness(8,0,0,0),Margin=new Thickness(0,6,0,5)};
     cb.Click+=(s,e)=>{try{Toggle(item,cb.IsChecked==true);}catch(Exception ex){cb.IsChecked=doneNow;Say("没有同步勾选  ·  "+ex.Message+"  请刷新后核对。");}};
     stack.Children.Add(cb);
   }
   var key=Regex.Match(string.Join(" ",day.items.Select(i=>i.Value)),@"L\d{2,}").Value;
   article=key==""?"":Regex.Match(source,@"(?m)^\*\*"+key+@" .*?\]\((https://[^\s)]+)\)").Groups[1].Value;
   B("Read").Visibility=article==""?Visibility.Collapsed:Visibility.Visible;
   B("Read").Content=key+" 原文 ↗";
   T("Last").Text=Tail(); T("Last").ToolTip=T("Last").Text;
   Say(day.left!=""?"已载入 "+day.id+"   ·   请选可用时间，点击模块开始记录。":days.All(y=>y.left=="")?"已完成全部学习日。点击续排七天。":"本日已完成。点右上角继续未完成任务。");
 }
 static void Toggle(Match m,bool status){
   var buf=source.ToCharArray();buf[m.Groups[1].Index]=status?'x':' ';Commit(new string(buf));Load(day.id);Say(day.id+" 已同步并备份。");
 }
 static void Commit(string value){
   byte[] old=File.ReadAllBytes(plan);
   bool bom=old.Length>=3&&old[0]==239&&old[1]==187&&old[2]==191;
   var encoding=new UTF8Encoding(bom,true);
   if(encoding.GetString(old,bom?3:0,old.Length-(bom?3:0))!=source)throw new Exception("计划已被其他程序修改。");
   string folder=app+"计划备份";Directory.CreateDirectory(folder);
   string id=DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff")+"_"+Guid.NewGuid().ToString("N").Substring(0,5);
   string tmp=folder+"\\"+id+".tmp";
   File.WriteAllText(tmp,value,encoding);
   if(!File.ReadAllBytes(plan).SequenceEqual(old))throw new Exception("计划已更新。");
   File.Replace(tmp,plan,folder+"\\研究课题_"+id+".md");
 }
 static void Save(){
   var text=memo.Text.Trim();
   if(text.Length==0){Say("先写下成果位置、卡点或下次要做的第一步。");memo.Focus();return;}
   var now=DateTime.Now;var id=draftId??day.id;
   string fn=now.ToString("yyyy-MM-dd")+".md";
   string stamp=now.ToString("yyyy-MM-dd HH:mm:ss")+" · "+id;
   string record=stamp+"  "+Regex.Replace(text,@"\s+"," ");
   Directory.CreateDirectory(log);
   File.AppendAllText(log+fn,(File.Exists(log+fn)?"":"# 科研日志 "+now.ToString("yyyy-MM-dd")+"\r\n")+"\r\n## "+stamp+"\r\n"+text+"\r\n");
   try{File.AppendAllText(progress,"\r\n- "+record+"\r\n");}catch{Say("日志已写入，进度文件被占用。请保留此记录并检查进度文件。");return;}
   memo.Clear();T("Last").Text=Tail();T("Last").ToolTip=T("Last").Text;
   Say("已保存 "+id+" 断点   ·   09_科研日志\\"+fn+"   ·   任务完成后请自行勾选。");
 }
 static string Prompt(int i){
   var r=roles[i];
   return "$phd-"+r[5]+"  我有 "+minutes+" 分钟，正在进行 "+day.id+"（计划日期 "+day.date+"）。"+
   (day.left!=""?"未完成事项："+day.left+"。":(days.All(y=>y.left=="")&&i==0?"请按 §11 续排下一周并保留原计划。":"请复核这一天的成果。"))+
   " 请参考 "+home+"00_科研总控 内的目标和最新进度，核对 "+plan+" 。"+r[3]+" 请按我的可用时间安排，不代勾。";
 }
 static void Launch(int i){
   if(File.ReadAllText(plan)!=source)Load(day.id);
   string msg=Prompt(i);
   Clipboard.SetDataObject(msg,true);
   Say(roles[i][0]+"  ·  "+day.id+"  ·  "+minutes+" 分钟的任务已复制。在对应对话按 Ctrl + V，确认后发送。");
   try{Open("codex://threads/"+Guid.Parse(roles[i][6]).ToString());}
   catch{Say("任务已复制，请手动打开 Codex → 博士科研 · G1 → "+roles[i][0]+"，按 Ctrl + V。");}
 }
 static void Guide(int section){
   string planText=File.ReadAllText(plan);
   var sections=Regex.Matches(planText,@"(?m)^## \d+ [^\r\n]+").Cast<Match>().ToArray();
   if(sections.Length==0){Open(plan);return;}
   var view=new Window{Owner=w,Title="研究课题   /   计划阅读",Width=Math.Min(910,w.ActualWidth-30),Height=Math.Min(720,w.ActualHeight-20),WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Color("#F3F6F6"),FontFamily=w.FontFamily,FontSize=15};
   var panel=new DockPanel{Margin=new Thickness(22)};
   var head=new DockPanel{Margin=new Thickness(0,0,0,14)};
   var combo=new ComboBox{ItemsSource=sections.Select(x=>x.Value.Substring(3)).ToList(),Padding=new Thickness(10,7,8,7)};
   var edit=new Button{Content="打开源文件",Margin=new Thickness(8,0,0,0)};
   edit.Click+=(s,e)=>Safe(()=>Open(plan));
   DockPanel.SetDock(edit,Dock.Right);head.Children.Add(edit);head.Children.Add(combo);DockPanel.SetDock(head,Dock.Top);panel.Children.Add(head);
   var txt=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(18),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Foreground=Color("#1A393C"),BorderBrush=Color("#D5E2E1")};
   TextBlock.SetLineHeight(txt,26);
   panel.Children.Add(txt);view.Content=panel;
   combo.SelectionChanged+=(s,e)=>{
    int n=combo.SelectedIndex;
    if(n<0)return;
    int start=sections[n].Index+sections[n].Length;
    int end=n+1<sections.Length?sections[n+1].Index:planText.Length;
    txt.Text=planText.Substring(start,end-start).Trim().Replace("**","");
    txt.ScrollToHome();
   };
   combo.SelectedIndex=Math.Min(section-1,sections.Length-1);if(w.Left<0){view.WindowStartupLocation=WindowStartupLocation.Manual;view.Left=w.Left;}view.Show();
 }
 static void Build(){
   links[2]=File.Exists(app+"本机课程.html")?app+"本机课程.html":(File.Exists(app+"原课入口.txt")&&File.Exists(links[2]))?links[2]:home+@"06_宇树G1机器人\G1实操计划42天.html";
   links[9]=app+"使用说明.md";
   using(var f=File.OpenRead(app+"Main.xaml"))w=(Window)XamlReader.Load(f);
   w.Icon=BitmapFrame.Create(new Uri(app+"Lab.ico"));
   w.Height=Math.Min(w.Height,SystemParameters.WorkArea.Height-12);w.Width=Math.Min(w.Width,SystemParameters.WorkArea.Width-12);
   roles=File.ReadAllLines(app+"roles.tsv").Select(x=>x.Split('\t')).ToArray();
   if(File.Exists(app+"本机对话.txt")){var ids=File.ReadAllLines(app+"本机对话.txt");for(int k=0;k<Math.Min(8,ids.Length);k++){Guid parsed;if(Guid.TryParse(ids[k],out parsed))roles[k][6]=parsed.ToString();}}
   pick=Get<ComboBox>("Days");memo=Get<TextBox>("Memo");
   memo.TextChanged+=(s,e)=>{T("Placeholder").Visibility=memo.Text.Length==0?Visibility.Visible:Visibility.Hidden;if(memo.Text.Length==0)draftId=null;else if(draftId==null)draftId=day.id;};
   w.Closing+=(s,e)=>{if(memo.Text.Trim()=="")return;var r=MessageBox.Show("要保存 "+draftId+" 的断点吗？","博士科研",MessageBoxButton.YesNoCancel);if(r==MessageBoxResult.Yes)Safe(Save);e.Cancel=r!=MessageBoxResult.No&&memo.Text.Trim()!="";};
   for(int j=0;j<links.Length;j++){int i=j;On("Link"+j,()=>{if(i==0)Guide(1);else if(i==1&&!File.Exists(links[i]))Guide(7);else Open(links[i]);});B("Link"+j).ToolTip=links[i];}
   On("Guide",()=>Guide(days.IndexOf(day)<7?12:10)); On("Read",()=>Open(article)); On("Progress",()=>Open(progress));On("Save",Save);
   On("Next",()=>pick.SelectedIndex++);On("Prev",()=>pick.SelectedIndex--);On("Today",()=>{if(draftId==null)Load(null);else Say("请先保存或清空断点，再继续。");});On("Refresh",()=>Load(day.id));
   pick.SelectionChanged+=(s,e)=>{if(!loading&&pick.SelectedItem!=null){if(draftId!=null&&draftId!=((Day)pick.SelectedItem).id){loading=true;pick.SelectedItem=day;loading=false;Say("请先保存或清空断点，再切换日期。");return;}Safe(Render);}};
   var times=Get<StackPanel>("Minutes");
   foreach(string t in new[]{"15","30","45","60","180"}){
     var b=new Button{Content=t+" 分",Tag=t,Padding=new Thickness(10,6,10,6),Margin=new Thickness(4,0,0,0),FontSize=13};
     times.Children.Add(b);
     b.Click+=(s,e)=>{if(sw.IsRunning)Pause();minutes=t;Recommend();foreach(Button a in times.Children)a.Style=(Style)w.FindResource(a==b?(object)"main":typeof(Button));Say("可用时间已设为 "+t+" 分钟。已按时间推荐任务。");};
     if(t==minutes)b.Style=(Style)w.FindResource("main");
   }
   for(int j=0;j<roles.Length;j++){
     int i=j;var r=roles[i];Guid.Parse(r[6]);
     var panel=new StackPanel();
     var row=new DockPanel();
     row.Children.Add(new TextBlock{Text=char.ConvertFromUtf32(Convert.ToInt32(glyphs[i],16)),FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=20,Foreground=Color(i<4?"#087865":"#376A9B")});
     row.Children.Add(new TextBlock{Text="0"+(i+1)+"   ↗",HorizontalAlignment=HorizontalAlignment.Right,FontSize=12,Foreground=Color("#597674")});
     panel.Children.Add(row);
     panel.Children.Add(new TextBlock{Text=r[0],FontSize=16,FontWeight=FontWeights.Bold,Margin=new Thickness(0,9,0,3)});
     panel.Children.Add(new TextBlock{Text=r[1],FontSize=12,TextWrapping=TextWrapping.Wrap,Foreground=Color("#506C70")});
     var btn=new Button{Content=panel,Margin=new Thickness(5),Padding=new Thickness(14,12,14,12),HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip="左键进入本地模块，右键使用可选 AI 或查看成果。"};
     btn.Click+=(s,e)=>Safe(()=>Notebook(i));
     var menu=new ContextMenu();
     var generic=new MenuItem{Header="复制通用角色与任务"};generic.Click+=(s,e)=>Safe(()=>{Clipboard.SetDataObject(RoleText(i)+"\n\n"+Prompt(i).Substring(Prompt(i).IndexOf("我有")),true);Say("已复制角色和任务，粘贴前请核对个人信息。");});menu.Items.Add(generic);
     if(Guid.Parse(r[6])!=Guid.Empty){var run=new MenuItem{Header="复制任务并打开 Codex"};run.Click+=(s,e)=>Safe(()=>Launch(i));menu.Items.Add(run);}
     var copy=new MenuItem{Header="仅复制任务"};copy.Click+=(s,e)=>Safe(()=>{Clipboard.SetDataObject(Prompt(i),true);Say("已复制 "+r[0]+" 的任务。");});menu.Items.Add(copy);
     var view=new MenuItem{Header="仅打开对话"};view.Click+=(s,e)=>Safe(()=>Open("codex://threads/"+r[6]));if(Guid.Parse(r[6])!=Guid.Empty)menu.Items.Add(view);
     var dir=new MenuItem{Header="打开成果目录"};dir.Click+=(s,e)=>Safe(()=>Open(home+r[4]));menu.Items.Add(dir);btn.ContextMenu=menu;
     Get<UniformGrid>("Roles").Children.Add(btn);
   }
   Load(null);Local();
 }

 [STAThread] public static int Main(string[] args){
   bool test=args.Length>0&&args[0]=="--test"&&app.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase)&&File.Exists(app+"isolated.test");
   try{
     if(args.Length==2&&args[0]=="--backup"){Backup(args[1]);return 0;}
     Build();
     if(test){
       w.ShowInTaskbar=false;w.Left=-6000;w.WindowStartupLocation=WindowStartupLocation.Manual;
       w.Show();w.UpdateLayout();
       var pic=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);
       pic.Render((Visual)w.Content);var img=new PngBitmapEncoder();img.Frames.Add(BitmapFrame.Create(pic));using(var f=File.Create(app+"test.png"))img.Save(f);
       Guide(12);if(!((TextBox)((DockPanel)w.OwnedWindows[0].Content).Children[1]).Text.Contains("margin.py"))throw new Exception("reader");w.OwnedWindows[0].Close();
       Extras();
       byte[] old=File.ReadAllBytes(plan);
       var stats=new List<string>();
       stats.Add(days.Count+" days; "+days.Sum(d=>d.items.Count)+" tasks; "+article);
       if(article==""||roles.Length!=8)throw new Exception("data");
       for(int j=0;j<days.Count;j++){pick.SelectedIndex=j;for(int i=0;i<8;i++)if(!Prompt(i).Contains(day.id))throw new Exception("day");}
       pick.SelectedIndex=0;
       bool initial=day.items[0].Groups[1].Value!=" ";
       Toggle(day.items[0],!initial);
       if(day.items[0].Groups[1].Value==" "&&!initial)throw new Exception("toggle");
       Toggle(day.items[0],initial);
       if(!File.ReadAllBytes(plan).SequenceEqual(old))throw new Exception("roundtrip");
       File.AppendAllText(plan,"test");
       bool conflict=false;try{Toggle(day.items[0],!initial);}catch{conflict=true;}
       if(!conflict)throw new Exception("conflict");
       memo.Text="断点测试";Save();
       if(!Tail().Contains("断点测试"))throw new Exception("memo");
       stats.Add("PASS: render, prompts, task roundtrip, external edit conflict, checkpoint");
       File.WriteAllLines(app+"result.txt",stats);w.Close();return 0;
     }
     var a=new Application();a.Run(w);return 0;
   }catch(Exception ex){if(test)File.WriteAllText(app+"result.txt",ex.ToString());else if(args.Length==0)MessageBox.Show(ex.Message,"科研工作台启动失败");return 1;}
 }
}
