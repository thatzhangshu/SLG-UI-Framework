# 目录与依赖约定

## 代码归属

- `Scripts/Runtime/Framework`：不含游戏规则的 UI 生命周期、加载接口、层级、池、事件总线、红点树、配置读取机制。独立程序集 `SLG.Framework` 不引用 `SLG.Game`。
- `Scripts/Runtime/Game/Features/<Feature>`：按邮件、武将、聊天、活动等业务聚合；只建立实际存在的 Data、Services、UI、Configuration 等子目录。不按每个目录建立程序集。
- `Scripts/Runtime/Game/Main/UI`：主界面 HUD。`Game/Shared/UI`：项目级确认框与 Toast，以及场景拥有的 `GameUIService`。它们不是通用框架。
- `Game/Configuration`：项目 UI 注册、业务红点树、配置入口；`Game/Integration`：跨系统适配，当前为 `MailRedPointBinding`。
- `Bootstrap`：启动与会话编排；`Diagnostics`：开发诊断、故障注入与历史演示样例。三者与 Game 当前共用 `SLG.Game`，避免为了目录拆出过多程序集。
- `Editor`：Unity 编辑器工具与构建入口，程序集只在 Editor 编译。`Tests/PlayMode`：自动化回归；`Manual` 保留手工调试脚本。

依赖：`SLG.Game → SLG.Framework`；`SLG.Editor / SLG.Tests.PlayMode → SLG.Game + SLG.Framework`。Framework、Game 均不得依赖 Editor/Tests。

命名空间从 `SLG` 开始，与 Scripts 下去掉 Runtime 后的目录一致，例如 `SLG.Framework.UI.Core`、`SLG.Game.Features.Mail.UI`。类和文件名保持一致；语义清晰的集合命名使用 `UIKeys`、`GameEvents`、`RedPointKeys`；`UIRegistry` 是可注册目录，`UIDefinition` 是单条定义。不再新增含义模糊的 Common/Manager 杂物目录。

## 资源归属

| 目录 | 内容 |
| --- | --- |
| `_Project/Prefabs/UI/Main` | HUD 等主界面 |
| `_Project/Prefabs/UI/Shared/Dialogs、Toasts` | 项目通用确认框、轻提示 |
| `_Project/Prefabs/UI/Features/<Feature>/Views、Items` | 业务页面、列表项 |
| `_Project/Prefabs/Development` | 开发诊断和演示预制体 |
| `_Project/Resources/UI/Features/Mail/Views` | 当前使用 Resources 路径加载的邮件页面与详情，只保留一个权威副本 |
| `_Project/Resources/Configs` | 当前实际由 ConfigLoader 加载的配置文本 |
| `_Project/Art/UI/Fonts/Source、TMP` | Unity 使用的字体文件及 TMP 字体资产 |
| `_Project/Art/Characters、Environment、VFX` | 预留角色、场景、特效资源；资源出现后再按对象细分 |
| `_Project/Audio、Cinematics` | 预留音频和过场资源 |
| `_Project/Data` | 预留导入后的配置资产和 ScriptableObject，不复制当前 Resources 表 |
| `_Project/Settings` | URP 等项目设置资产；Template 保留原模板 Readme 资产 |
| `Assets/ThirdParty` | 供应商完整资源包；尽量保留内部目录与文件名 |
| `Assets/Plugins` | 预留原生库与 SDK；不是存放普通游戏 C# 的目录 |
| `SourceData、ArtSources`（仓库根） | 配置源表、设计源文件；不放入 Assets，不自动进入 Unity 导入/打包 |
| `Tools、BuildPipeline`（仓库根） | 外部工具、CI 与发布脚本；Unity Editor API 脚本仍在 Scripts/Editor |

同一业务可以同时拥有代码、普通序列化引用的 Prefab、Resources 中按键加载的 Prefab；这是“归属”和“加载方式”两个维度，不需要复制资源来强行镜像目录。

`Resources` 不是所有资源的总仓库。当前邮件注册路径为 `UI/Features/Mail/Views/MailPanel` 和 `UI/Features/Mail/Views/MailDetailPopup`。未来引入 Addressables 时由其工具创建配置并迁移加载器，本次不创建空的 Addressables 配置或假设已接入热更新。

贴图、材质、动画优先随所属角色/场景/特效聚合，确有跨模块复用时再建立 Shared。不提前生成每个角色的 Models/Materials/Textures 多层空树。大型源文件与二进制资源后续应按团队流程配置 Git LFS，本次未修改 LFS 或提交策略。

## 迁移维护

- 移动已有 Unity 资产时必须同时移动 `.meta`；不要复制出具有相同 GUID 的第二份资产。
- 本轮保留脚本 GUID，添加命名空间/程序集迁移标记。Main 场景中的具体对话框引用从 UIManager 转交 GameUIService。
- 空旧目录及其目录 `.meta` 可清理；不删除实际功能资产。`UIConfig`、`UIWorldBase` 等历史空壳保留在 Diagnostics/Samples，不再作为 Framework 已实现能力展示。
- 预留目录仅用 `.gitkeep` 跟踪。已有内容的目录不再保留 `.gitkeep`。
- 构建产物放根 `Builds`，测试与运行报告放根 `Logs`，两者忽略。`.gitignore` 的 Build 忽略规则只针对仓库根，不能误忽略 Scripts/Editor/Build 下的构建代码。
- 构建入口：`SLG.Editor.Build.DemoBuild.Android`；启动场景路径不变。

先读 GameLauncher，再读 GameUIRegistration 和 UIManager，之后进入 MailPanel / MailDataManager；红点链路看 MailRedPointBinding，最后看回归测试和诊断入口。
