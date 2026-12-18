# PhD Research Workbench 2.0

Windows 本地科研工作台，适合分段安排学习、保存实验记录和恢复中断的任务。支持中文界面、Markdown 笔记、SQLite 计时与复盘、文献归档、力矩计算和八种可选的 AI 角色。

## 安装

下载 [Workbench-Setup.exe](Workbench-Setup.exe)，在 Windows 10/11、.NET Framework 4.8 上选择一个尚不存在的新目录。安装程序未签名，也可自行构建。新建工作区使用 [七天模板](example.md)，日期可自行调整。换机时选择自己导出的工作台 2.0 数据 ZIP。只导入可信的本地备份。

本仓库不提供个人科研数据、付费课程、实机控制器或模型。课程页是占位清单。软件运行无需账号。可选脚本实验需要自备 Python 环境，只运行可信的代码。

## 源码构建

在 Windows 安装 Python 3.10+，运行 `python build.py`。脚本使用标准库与系统的 .NET Framework C# 编译器，在当前目录生成安装程序。

## 助手与数据

安装后在“助手与建立命令”目录运行 `.\AgentKit.exe list` 查看角色。详见 [创建命令](建立命令.md)、[通用角色](agents.json) 和 [使用说明](使用说明.md)。数据目录请与代码仓库分开，导出的 ZIP 含私人资料。

## 主要文件

- Main.xaml、Research.cs 负责工作台界面和任务进度。
- Local.cs 负责本地计时、学习与实验工具、备份。
- Setup.cs、AgentKit.cs 负责安装迁移与角色配置。
