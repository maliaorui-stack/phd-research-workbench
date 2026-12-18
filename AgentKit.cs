using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Linq;
class AgentKit {
 public class Agent { public string id,name,description,instructions; }
 static string dir=AppDomain.CurrentDomain.BaseDirectory;
 static void Write(string path,string body){
  if(File.Exists(path)){Console.WriteLine("已保留 "+path);return;}
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(var s=new StreamWriter(new FileStream(path,FileMode.CreateNew),new UTF8Encoding(false)))s.Write(body);
  Console.WriteLine("已创建 "+path);
 }
 static int Main(string[] args){
  try{
    Console.OutputEncoding=new UTF8Encoding(false);
    string mode=args.Length>0?args[0]:"list",role=args.Length>1?args[1]:"all";
    string root=Path.GetFullPath(args.Length>2?args[2]:Path.Combine(dir,@"..\..\.."));
    var all=new JavaScriptSerializer().Deserialize<Agent[]>(File.ReadAllText(Path.Combine(dir,"agents.json"))).Where(a=>role=="all"||a.id==role||a.name.StartsWith(role+" ")).ToArray();
    if(all.Length==0)throw new Exception("角色应为 01 至 08 或 phd-sim 等标识");
    if(mode=="list"){foreach(var a in all)Console.WriteLine(a.name+"    "+a.id);Console.WriteLine("AgentKit.exe list | prompt | export | codex | claude  [01..08 或 all] [博士科研目录] [可选输出目录]");return 0;}
    bool found=Directory.Exists(Path.Combine(root,"00_科研总控"));
    if(!found&&mode!="prompt")throw new Exception("第三个参数应为包含 00_科研总控 的博士科研目录。");
    string skills=Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex"),"skills");
    string output=Path.GetFullPath(args.Length>3?args[3]:mode=="codex"?skills:Path.Combine(root,mode=="claude"?@".claude\agents":@"11_科研助手配置\通用角色"));
    foreach(var a in all){
     if(!Regex.IsMatch(a.id,@"^phd-[a-z0-9]+$"))throw new Exception("角色标识无效");
     string text=(found?"工作区 "+root+"\n\n":"")+a.instructions;
     string hdr="---\nname: "+a.id+"\ndescription: "+a.description+"\n---\n\n";
     switch(mode){
      case "prompt":Console.WriteLine("# "+a.name+"\n\n"+text);break;
      case "export":Write(Path.Combine(output,a.id+".md"),"# "+a.name+"\n\n"+text);break;
      case "codex":Write(Path.Combine(output,a.id,"SKILL.md"),hdr+text);break;
      case "claude":Write(Path.Combine(output,a.id+".md"),hdr+text);break;
      default:throw new Exception("请先运行 AgentKit.exe list");
     }
    }return 0;
  }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
 }
}

