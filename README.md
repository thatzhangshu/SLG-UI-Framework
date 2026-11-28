# 🎮 SLG UI Framework Demo

[Unity AI Engineering Harness MVP 运行指南](Docs/Harness/README.md)

## 当前可运行版本

已实现生命周期/异步会话边界、邮件虚拟列表与增量刷新、工程诊断和自动化回归，并以 Prefab 完成原型界面统一。请先阅读 [本轮开发与验收](Docs/Testing/DevelopmentReport.md)，其中区分已实现能力、验证结果与待完成的 Android 真机验收。

启动场景：`Assets/_Project/Scenes/Main/Demo_Main.unity`。下文 World UI 等内容是长期规划，不代表本轮已经实现。

A1 已接入统一 UI Catalog：主配置为 `Assets/_Project/Data/UI/UICatalog.asset`，由 GameLauncher 绑定；页面统一通过 UI Key 打开，实例/缓存/遮罩/返回策略集中配置。新增页面流程见 [目录与依赖约定](Docs/Architecture/ProjectStructure.md)。本机 21 项 EditMode 与 24 项 PlayMode 测试通过，Android ARM64 / IL2CPP 开发包构建成功，尚未进行真机验收。

2026-10-12 结构迁移验收：Unity 编译通过、20/20 PlayMode 测试通过、Android ARM64 / IL2CPP 开发包构建成功。真机验收仍未完成。

> 基于 Unity 的企业级 SLG UI 架构与 World UI 管理 Demo

---

# 📌 项目简介

本项目是一个基于 Unity 开发的 SLG（策略类游戏）UI 框架 Demo，目标是模拟：

> 企业级 SLG 项目的 UI 架构设计与 World UI 管理方案

项目结合个人在网易《率土之滨》相关 UI 系统开发经验进行设计与拆分，重点关注：

- 🧱 大型 SLG UI 工程架构
- 🖥️ 通用弹窗与主界面系统
- 📜 ScrollView / 聊天系统 / 卡牌列表
- ♻️ UI 生命周期与层级管理
- ⚡ UI 性能优化
- 🌍 大地图海量 World UI 管理
- 🪖 行军名牌 / 城池名牌 / 血条系统
- 🧩 对象池与可见性裁剪

---

# 🎯 项目定位

本项目定位为：

> 工程化 SLG UI Demo

而不仅仅是简单的 UI 展示。

重点体现：

- Unity 客户端工程能力
- SLG UI 架构设计能力
- 大地图 World UI 管理能力
- 企业级 UI 性能优化思路

---

# 🧭 项目目标

---

# 🖥️ 第一部分：通用 UI / 弹窗系统

主要模拟：

> SLG 中与地图无关的常规 UI 系统

---

## ✨ 功能范围

- 🏠 主界面 HUD
- 📦 通用弹窗系统
- 🌫️ 背景模糊弹窗
- 📧 邮件系统
- 💬 聊天系统
- 🃏 武将卡牌系统
- 🎒 背包系统
- 📜 ScrollView 列表系统
- 🔘 通用按钮与界面模板

---

## 🧠 技术重点

- UIManager 架构
- 多层级 Canvas 管理
- UI 生命周期管理
- UI 资源复用
- ScrollView 虚拟列表
- 聊天列表性能优化
- UIItem 对象池
- Canvas 重建优化

---

# 🌍 第二部分：地图 World UI 系统

主要模拟：

> SLG 大地图中的世界空间 UI 管理

---

## ✨ 功能范围

- 🏰 城池名牌
- 🌲 资源点名牌
- 🪖 行军部队名牌
- ❤️ 血条系统
- 🛡️ 联盟标识
- 📍 地图状态图标
- ⚠️ 世界事件提示

---

## 🧠 技术重点

- WorldUIManager
- Screen Space 与世界坐标转换
- 海量名牌性能优化
- 可见性裁剪
- 屏幕外隐藏
- 分帧刷新
- 名牌对象池
- Camera 缩放联动

---

# 🏗️ 当前项目结构

```plaintext
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Runtime/
│   │   │   ├── Bootstrap/        # 启动与会话编排
│   │   │   ├── Framework/        # SLG.Framework：可复用机制
│   │   │   ├── Game/             # SLG.Game：具体游戏规则与界面
│   │   │   │   ├── Main/
│   │   │   │   ├── Features/     # Mail、Hero、Chat、Activity
│   │   │   │   ├── Shared/       # 项目内共享对话框、事件、文案等
│   │   │   │   ├── Configuration/
│   │   │   │   └── Integration/  # 邮件数据与红点系统的绑定
│   │   │   └── Diagnostics/      # 开发诊断与保留的演示样例
│   │   ├── Editor/              # SLG.Editor：Build、Tools
│   │   └── Tests/PlayMode/       # SLG.Tests.PlayMode
│   ├── Prefabs/                 # UI/Main、UI/Shared、UI/Features；Development
│   ├── Resources/               # 当前按路径加载的 UI 和 Configs
│   ├── Art/                     # 实际 UI 字体及浅层美术分类
│   ├── Audio/                   # 预留
│   ├── Cinematics/              # 预留
│   ├── Data/                    # 预留导入后配置、ScriptableObject
│   ├── Scenes/
│   └── Settings/                # 渲染及项目资产设置
├── ThirdParty/TextMesh Pro/     # 保留供应商内部结构
└── Plugins/                    # 预留原生插件与 SDK
Docs/                           # Architecture、Testing、Planning
SourceData/                     # 预留配置源表，不随客户端打包
ArtSources/                     # 预留 PSD、Blender 等创作源文件
Tools/                          # 预留不依赖 Unity Editor 的工具
BuildPipeline/                  # 预留 CI、发布与构建编排
```

依赖方向为 `SLG.Game → SLG.Framework`；Editor 和 Tests 可以依赖二者，运行时不依赖 Editor/Tests。详细归档规则、Resources 约束和命名见 [目录与依赖约定](Docs/Architecture/ProjectStructure.md)。空目录用 `.gitkeep` 保留，不代表对应系统已经实现。

---

# 🧰 技术关键词

---

## 🎨 UI 系统

* Canvas Layer 管理
* RectTransform
* EventSystem
* GraphicRaycaster
* ScrollView
* 虚拟列表
* UI 生命周期
* 通用弹窗架构

---

## ⚡ 性能优化

* Object Pool
* Canvas 拆分
* UIItem 复用
* 分帧刷新
* GC 控制
* 海量 UI 管理

---

## 🌍 World UI

* WorldToScreenPoint
* 世界 UI 跟随
* 名牌系统
* 行军 UI
* 可见性裁剪
* Camera 缩放联动

---

# 🚀 当前开发计划

---

# ✅ Phase 1

* UIManager 基础框架
* 多层级 Canvas
* 通用弹窗系统
* ScrollView Demo

---

# 🔄 Phase 2

* 聊天系统
* 虚拟列表
* UIItem 对象池
* UI 性能优化

---

# 🌍 Phase 3

* WorldUIManager
* 城池名牌系统
* 行军部队名牌
* 血条系统

---

# ⚡ Phase 4

* 海量名牌优化
* 可见性裁剪
* Camera 缩放联动
* 分帧刷新

---

# 🎯 项目适用方向

本项目适用于：

* Unity 客户端开发
* 游戏 UI 系统开发
* SLG 客户端岗位
* 技术策划
* UI 技术方向

---

# 💻 开发环境

| 项目              | 版本         |
| --------------- | ---------- |
| Unity           | 2022.3 LTS |
| Render Pipeline | URP        |
| Language        | C#         |

---

# 📈 后续计划

后续将逐步加入：

* ✨ UI 动画系统
* 📦 Addressables
* 🌍 世界地图交互
* 🗺️ 小地图系统
* ⚔️ 战斗 HUD
* 💥 UI 特效管理
* 📱 多分辨率适配
* 🌐 网络同步演示

---

# 📸 项目展示

> 后续将持续补充：

* UI 截图
* 功能演示 GIF
* World UI 效果展示
* ScrollView 性能演示
* 大地图名牌效果

---

# 🧠 项目核心目标

本项目重点展示：

* 🧱 Unity 客户端工程能力
* 🌍 SLG UI 架构设计能力
* ⚡ 大地图 UI 性能优化能力
* 🪖 海量 World UI 管理能力
* 🧩 工程化 UI 开发思维

---

# 👤 作者

基于个人 SLG 项目经验进行设计与实现。

持续更新中。 🚀

