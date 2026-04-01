# Lookaway

一个基于 C# + WPF 的 Windows 远眺提醒软件（离线优先）。

## 当前状态

- 已完成：
  - Week1：脚手架、设置持久化、提醒调度、动作闭环、托盘最小可用
  - Week2：防打扰接线、事件日志持久化、空闲检测、异常兜底、CSV 导出
- 运行方式：本地启动 WPF 桌面应用（无需后端服务）

## 已支持功能（用户视角）

- 工作时长累计与提醒触发（达到阈值后触发提醒）。
- 工作时长可直接在主窗口调节并保存（分钟）。
- 开机自启动开关（主窗口勾选并保存后生效）。
- 主窗口实时显示当前累计工作时长（时:分:秒）。
- 托盘控制：显示主窗口、暂停提醒、恢复提醒、退出应用。
- 防打扰最小集：全屏时延后提醒，退出全屏后补触发。
- 事件日志本地持久化（JSONL）与 CSV 导出。

## 环境要求

- Windows 10/11
- .NET SDK 8.x

检查是否安装成功：

```powershell
dotnet --info
```

## 如何启动项目

### 1. 首次拉起（推荐顺序）

```powershell
dotnet restore Lookaway.sln
dotnet build Lookaway.sln -c Debug -v minimal
dotnet test Lookaway.sln -v minimal
dotnet run --project src/Lookaway.App/Lookaway.App.csproj -c Debug
```

### 2. 日常快速启动

```powershell
dotnet run --project src/Lookaway.App/Lookaway.App.csproj -c Debug --no-build
```

## 验证托盘功能（Day5）

启动后请手动验证：

1. 托盘中能看到应用图标。
2. 右键菜单包含：显示主窗口、暂停提醒、恢复提醒、退出应用。
3. 点击“暂停提醒”后状态变更为暂停。
4. 点击“恢复提醒”后状态恢复运行。
5. 关闭主窗口时不退出，而是隐藏到托盘。

## 项目结构

```text
Lookaway.sln
src/
  Lookaway.App/              # WPF UI、托盘、ViewModel、应用生命周期
  Lookaway.Core/             # 调度、动作模型、领域逻辑
  Lookaway.Infrastructure/   # 设置持久化等基础设施
tests/
  Lookaway.Core.Tests/       # Core 与基础行为测试
.github/
  copilot-instructions.md    # 工作区 AI 规则
  instructions/              # 细粒度规则（测试优先、MVVM 边界）
  prompts/                   # 可复用任务卡 Prompt
```

## 常用命令

```powershell
# 还原依赖
dotnet restore Lookaway.sln

# 调试构建
dotnet build Lookaway.sln -c Debug -v minimal

# 发布构建
dotnet build Lookaway.sln -c Release -v minimal

# 运行测试
dotnet test Lookaway.sln -v minimal
```

## 常见问题

### 1) 提示找不到 .NET SDK

安装：

```powershell
winget install --id Microsoft.DotNet.SDK.8 --exact --source winget --accept-package-agreements --accept-source-agreements
```

### 2) 启动后看不到窗口

应用可能已最小化到托盘，请在系统托盘中右键图标，点击“显示主窗口”。

## 开发约束（重要）

- 遵守 MVVM：业务逻辑不进 XAML/code-behind。
- 新增行为优先补最小自动化测试。
- 每次改动尽量只解决一个行为目标，先可用再扩展。
