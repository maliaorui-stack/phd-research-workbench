from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
import subprocess, tempfile, shutil, json
root=Path(__file__).resolve().parent
fw=Path('C:/Windows/Microsoft.NET/Framework64/v4.0.30319')
def compile_to(out,sources,refs,extra=()):
    subprocess.run([str(fw/'csc.exe'),'/nologo','/codepage:65001','/out:'+str(out)]+['/r:'+str(r) for r in refs]+list(extra)+[str(root/f) for f in sources],check=True,cwd=root)
base='博士科研/11_科研助手配置/工作台2.0/'
with tempfile.TemporaryDirectory() as folder:
 t=Path(folder)
 compile_to(t/'Research.exe',['Research.cs','Local.cs'],[fw/'WPF'/(n+'.dll') for n in ('PresentationFramework','PresentationCore','WindowsBase')]+['System.Xaml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Windows.Forms.dll'],['/target:winexe','/win32icon:Lab.ico'])
 compile_to(t/'AgentKit.exe',['AgentKit.cs'],['System.Web.Extensions.dll'],['/nowarn:0649'])
 with ZipFile(t/'app.zip','w',ZIP_DEFLATED) as z:
  for name in ['Lab.ico','Main.xaml','roles.tsv','使用说明.md','Research.cs','Local.cs','Setup.cs']:
   z.write(root/name,base+name)
  z.write(t/'Research.exe',base+'Research.exe')
  for name in ['AgentKit.cs','agents.json','建立命令.md']:
   z.write(root/name,base+'助手包/'+name)
  z.write(t/'AgentKit.exe',base+'助手包/AgentKit.exe')
  for a in json.loads((root/'agents.json').read_text('utf-8-sig')):
   z.writestr(base+'助手包/'+a['name']+'.md','# '+a['name']+'\n\n'+a['instructions'])
 with ZipFile(t/'seed.zip','w',ZIP_DEFLATED) as z:
  z.writestr('研究课题.md',(root/'example.md').read_text('utf-8-sig'))
  for name in ['当前科研进度','个人研究背景','博士研究目标','待解决问题']:
   z.writestr('博士科研/00_科研总控/'+name+'.md','# '+name+'\n\n请填写个人研究内容。\n')
  z.writestr('博士科研/06_宇树G1机器人/G1实操计划42天.html','<!doctype html><meta charset=utf-8><h1>42 天练习清单</h1><p>请在 06 本地打卡保存完成状态。可用自己的课程表替换此模板。</p>'+''.join('<p><label><input type=checkbox> 第 %d 天</label></p>'%i for i in range(1,43)))
 compile_to(root/'Workbench-Setup.exe',['Setup.cs'],['System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Windows.Forms.dll','System.Drawing.dll','Microsoft.CSharp.dll'],['/target:winexe','/win32icon:Lab.ico']+['/resource:'+str(t/f)+','+f for f in ('app.zip','seed.zip')])
