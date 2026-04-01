# 项目指南

## 产品目标
- 开发一个 Windows 桌面应用，用于在长时间使用电脑后提醒远眺。
- 可靠性优先于功能数量：低打扰、低资源占用、异常可恢复。
- 当前阶段坚持离线优先（不做账号系统和云同步）。

## AI优先工作流
- 以小步、可验证任务推进。每个任务只覆盖一个行为目标。
- 开始修改前，先给简短变更计划和预计修改文件。
- 未经明确请求，不做大范围重构。
- 每次修改后运行相关构建/测试并汇报结果。
- 修复缺陷时，可行则补最小回归测试。
- 需求不清晰时，先提一个聚焦问题再实现。

## 架构
- 技术栈：C# + WPF。
- 遵守 MVVM 边界：
  - Views/XAML：仅负责渲染和绑定。
  - ViewModels：呈现逻辑、命令和状态。
  - Services：调度、通知、自启动、设置、统计。
- 建议目录：
  - src/Lookaway.App（WPF UI 与应用生命周期）
  - src/Lookaway.Core（领域逻辑与调度）
  - src/Lookaway.Infrastructure（系统集成与持久化）
  - tests（单元/集成测试）

## 构建与测试
- 当解决方案存在时，使用：
  - dotnet restore Lookaway.sln
  - dotnet build Lookaway.sln -c Debug -v minimal
  - dotnet build Lookaway.sln -c Release -v minimal
  - dotnet test Lookaway.sln -v minimal
- 若因缺少解决方案或项目导致构建/测试失败，需要说明阻塞原因并给出最小化初始化命令集。

## 约定
- 提醒必须可解释：记录每次提醒触发原因（达到阈值、延后回放、手动恢复后触发）。
- 首次运行默认值：
  - workMinutes: 45
  - breakSeconds: 20
  - snoozeMinutes: 5
  - idlePauseSeconds: 60
- 优先保障韧性行为：
  - 单实例运行
  - 睡眠/唤醒后可安全恢复
  - 通知通道不可用时具备降级兜底
- 命名规范：
  - 类/方法：PascalCase
  - 私有字段：_camelCase
  - 绑定相关公开属性：必须触发属性变更通知

## 文档
- 不要把大段文档复制进指令文件。
- 后续若新增 docs 目录文档，请以链接引用为主，并保持本文件简洁。
