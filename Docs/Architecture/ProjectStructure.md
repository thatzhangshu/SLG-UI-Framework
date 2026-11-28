# 目录与依赖约定

## 代码归属

- `Scripts/Runtime/Framework`：不含游戏规则的 UI 生命周期、加载接口、层级、池、事件总线、红点树、配置读取机制。独立程序集 `SLG.Framework` 不引用 `SLG.Game`。
- `Scripts/Runtime/Game/Features/<Feature>`：按邮件、武将、聊天、活动等业务聚合；只建立实际存在的 Data、Services、UI、Configuration 等子目录。不按每个目录建立程序集。
- `Scripts/Runtime/Game/Main/UI`：主界面 HUD。`Game/Shared/UI`：项目级确认框与 Toast，以及场景拥有的 `GameUIService`。它们不是通用框架。
- `Game/Configuration`：项目 UI Key、业务红点树、配置入口；UI 注册数据来自 `_Project/Data/UI/UICatalog.asset`。`Game/Integration`：跨系统适配，当前为 `MailRedPointBinding`。
- `Bootstrap`：启动与会话编排；`Diagnostics`：开发诊断、故障注入与历史演示样例。三者与 Game 当前共用 `SLG.Game`，避免为了目录拆出过多程序集。
- `Editor`：Unity 编辑器工具与构建入口，程序集只在 Editor 编译；`Editor/UI` 提供 Catalog Inspector 和校验。`Tests/EditMode` 检查目录配置，`Tests/PlayMode` 检查运行行为；`Manual` 保留手工调试脚本。

依赖：`SLG.Game → SLG.Framework`；`SLG.Editor / SLG.Tests.PlayMode → SLG.Game + SLG.Framework`。Framework、Game 均不得依赖 Editor/Tests。

命名空间从 `SLG` 开始，与 Scripts 下去掉 Runtime 后的目录一致，例如 `SLG.Framework.UI.Core`、`SLG.Game.Features.Mail.UI`。类和文件名保持一致；集合命名使用 `UIKeys`、`GameEvents`、`RedPointKeys`；`UICatalog` 是可编辑资产，`UIDefinition` 是只读运行时定义，`UIRegistry` 是启动时原子替换的目录快照。不再新增含义模糊的 Common/Manager 杂物目录。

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
| `_Project/Data/UI` | 主 UI Catalog 和独立开发样例 Catalog，不复制当前 Resources 表 |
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
- 结构迁移保留脚本 GUID 和命名空间/程序集迁移标记。A1 将页面资源引用集中到 Catalog，GameUIService 只负责项目级对话框接口。
- 空旧目录及其目录 `.meta` 可清理；不删除实际功能资产。`UIConfig`、`UIWorldBase` 等历史空壳保留在 Diagnostics/Samples，不再作为 Framework 已实现能力展示。
- 预留目录仅用 `.gitkeep` 跟踪。已有内容的目录不再保留 `.gitkeep`。
- 构建产物放根 `Builds`，测试与运行报告放根 `Logs`，两者忽略。`.gitignore` 的 Build 忽略规则只针对仓库根，不能误忽略 Scripts/Editor/Build 下的构建代码。
- 构建入口：`SLG.Editor.Build.DemoBuild.Android`；启动场景路径不变。

先读 GameLauncher，再看 UICatalog → UIDefinition → UIRegistry → UIManager，之后进入 MailPanel / MailDataManager；红点链路看 MailRedPointBinding，最后看回归测试和诊断入口。

## A1：新增或调整页面

1. 在所属业务目录制作 Prefab，根节点挂一个 UIBase 派生组件、RectTransform 和 CanvasGroup。布局、按钮、动画参数、Item 引用仍在 Prefab 上配置。
2. 在 `UIKeys` 添加稳定 Key，在主 Catalog 的 Entries 添加唯一条目；Key 不要求等于文件名，改文件名不应顺带改 Key。
3. 来源二选一：DirectPrefab 填根节点 UIBase 引用且清空 Resource Path；Resources 只填相对路径，不带 Resources 前缀或 .prefab 后缀，Prefab 引用留空。邮件保持 Resources，其他正式页面使用直接引用。
4. 配置 Type、Layer、单/多实例、关闭缓存、遮罩关闭和返回策略。A1 保持现有一一对应层级；遮罩关闭仅用于 Popup，HUD/Toast/World 使用 Back=Block。Retain 仍受 UIManager 的缓存数量上限约束；DestroyOnClose 只销毁 UI 实例，不代表卸载资源。
5. 点击 Inspector 的“验证 UI Catalog”，或菜单 `Tools/SLG/Validate UI Catalogs`。校验资源存在、来源互斥、重复 Key/资源、根组件、层级和策略组合。
6. 业务通过 `OpenUI<T>(UIKeys.X, data)` 或 `OpenUIAsync<T>(UIKeys.X, data, token)` 打开。同步配置错误抛出带 Key 的异常；异步返回 Failed/Error。不存在绕过 Catalog 的公开 Prefab 打开重载。

GameLauncher 在 Awake 初始化目录。目录整体校验成功后才替换快照，失败时启动中止；运行中编辑资产不会修改已有实例的定义。不要在页面存活时重新初始化注册表，需先 ResetSession。UIBase 的 Definition 在 OnCreate 前绑定。开发样例 RewardPopup 在 DevelopmentUICatalog 中，不加入主场景目录。

页面在 OnCreate 中绑定实例级按钮，在 OnEnter 中处理本轮打开参数。Opening/Opened 时重复打开会触发 OnRefresh；Closing 中重开会重新触发 OnEnter，此时上一轮 OnClosing 已执行，但 OnClosed 不会执行。页面应在 OnClosing 取消本轮异步工作，OnClosed 回收本轮数据，OnDispose 处理从任意状态直接销毁。框架统一维护状态、动画和缓存，业务回调无需调用基类推进状态。

A1 没有引入 Addressables、资源句柄、独立调用者取消、导航守卫或页面 Scope；这些是后续阶段。编辑器资源完整性校验应在提交/构建前执行，运行时仍在资源解析和实例创建前检查实际组件及场景层级。

## UI 组件绑定工具：阶段一至三

入口为 Unity 菜单 `Tools/SLG/UI Binding`。配置位于 `Assets/_Project/Scripts/Editor/UI/Binding/Manifests/`：`MailDetailPopupBindings.asset` 包含邮件详情的 8 个字段，`MailItemBindings.asset` 包含邮件列表项的 6 个字段。配置必须保存在 Editor 目录。

1. 将试点配置拖入窗口的“绑定配置”。新配置用“新建绑定配置”保存到 Editor 文件夹，选择普通 Prefab 或 Variant 资产和已编译的业务脚本。业务类需声明为 `public partial class`，并挂在 Prefab 根节点。
2. 点击“添加绑定”，填写唯一 C# 字段名，再通过“从 Prefab 选择对象”选择节点或具体组件。字段类型可以选择组件的基类，例如 `TMPro.TMP_Text`。可选择未激活节点。
3. 保存目标 Prefab，再点击“预览变更 / 检查配置”和“生成并绑定”。阶段三允许目标 Prefab 保持打开；有未保存修改时手动生成拒绝执行、自动任务等待。已有手写同名字段会提示冲突，应先完成声明迁移。
4. 工具将 `<业务脚本名>.Bindings.g.cs` 写在业务文件旁边。新增字段触发编译后，自动填写 Prefab 的序列化引用并保存，窗口显示结果。
5. 业务代码在原文件的 OnCreate/OnEnter 等回调中直接访问字段。生成文件由工具维护。生成内容与引用均一致时，重复操作跳过写入和 Prefab 保存。

阶段二为每条绑定维护稳定 ID，并在成功绑定后记录字段、类型、目标 GUID/local fileID 和展示路径。节点改名、移动、同名节点不会导致业务字段改名；路径只用于提示和当前 Prefab 内容定位，不作为持久身份。删除并重建组件会产生新对象身份，必须人工选择替代目标，工具不按节点名猜测。选择新目标保留原声明类型（如 TMP_Text），不兼容时报错。

“预览变更 / 检查配置”报告新增、节点改名/移动、替换引用和破坏性修改。字段删除、改名、改变类型仍阻止覆盖，需要人工迁移；阶段二不自动改写业务代码、不插入旧字段别名。成功快照和条目 ID 由工具维护，不应手动修改以跳过检查。普通节点同名允许，字段同名、绑定 ID 重复和业务成员冲突不允许。

待办持久化在 `Library/SLG/UIBindingJob.asset`，仅保留一个任务，包含生成内容和配置签名。编译/绑定失败保留任务与错误信息；修复编译错误并等待成功后点击“重试失败任务”。等待期间配置或生成文件变化会拒绝旧任务，此时可“清除失败任务”后重新检查、生成；清除只删除任务记录，不回滚代码或 Prefab。待执行任务会在脚本重载或编辑器重启后继续，失败任务等待人工重试。Library 被删除则恢复记录丢失，配置和生成文件仍可用于重新生成。

节点绑定与生成配置均在 Editor 程序集中，运行时只保留强类型序列化字段。列表项仍自行在 Awake/OnDestroy 维护按钮监听，在池回收时清理数据和业务回调，生成器不接管生命周期。

### 阶段三：自动同步、复杂 Prefab 与项目检查

- 全局开关位于绑定窗口“保存后自动同步（项目）”，保存到 `ProjectSettings/UIBindingSettings.asset`。每份 Manifest 的 `autoSync` 决定它的变化是否触发自动处理；同脚本的配置始终作为一组校验、生成和绑定。关闭某份配置的触发开关，不代表它可以违反共享字段约束。
- 监听 Prefab 保存及相关资源导入；合并重复通知，延后执行，每次处理一个脚本组。基础/嵌套 Prefab 变化通过资源依赖传播到对应配置；资源删除/移动触发重新扫描。队列保存于 `Library/SLG/UIBindingQueue.asset`，编译期间暂停，重载后继续。运行模式、构建期间不写资产；未保存的绑定配置或 Prefab Stage 会延后处理，不替用户确认正在编辑的字段。代码、引用和快照均一致时不再保存，工具写回产生的导入通知最终收敛为空操作。
- 新节点不会直接变成代码字段。点击“扫描未绑定组件”，查看包括未激活子节点在内的 Graphic（含 Text/TMP）、Selectable、ScrollRect 候选，勾选业务需要访问的对象并确认字段名。确认只保存配置，由已开启的自动同步或手动生成执行后续流程。已有字段删除、改名、类型改变继续阻止覆盖。
- 同一业务脚本生成唯一 `.Bindings.g.cs`，按字段名排序，所有相关 Manifest 的字段名和声明类型必须完全一致，每份配置分别指定自身 Prefab 内的目标。禁止同一 Prefab/脚本组合存在多个 Manifest。新增字段时先补齐组内所有配置，再生成；真正不同的结构应拆分业务类，不隐式合并成大量可空字段。
- 新增同脚本 Prefab/Variant 的配置，可选择 Prefab 和脚本后点击“导入已有生成字段”，读取该 Prefab 已序列化的字段名、类型和引用，再检查、生成。导入只识别带本工具 GeneratedCode 标记的字段，不自动接管手写字段。字段引用缺失时需手动选择组件。
- 每份 Manifest 仍负责目标 Prefab 根节点上的一个业务组件。父页面可以引用嵌套实例中的组件；嵌套子 Prefab 自身的业务组件由该子 Prefab 的配置维护。所有写回只保存 Manifest 指定的资产，Variant 写成自身的 override，不 Apply 到基础 Prefab，不 Unpack 嵌套实例。打开且已保存的 Prefab Stage 由 Unity 的资产导入机制刷新，不调用内部编辑器 API 或强制保存用户编辑。
- `Tools/SLG/Validate UI Bindings` / 窗口“检查全部绑定”进行只读扫描：配置位置、有效目标、共享字段冲突、生成代码过期、编译字段、Prefab 引用、快照、未保存编辑、未完成任务，以及使用生成绑定根组件却未配置 Manifest 的 Prefab。`IPreprocessBuildWithReport` 在任意 BuildPlayer 入口接入同一检查，失败抛 BuildFailedException；不在构建时修改代码或修复资产。
- BatchMode 默认不自动修复项目，适合 CI 只读验证。跨编译测试显式开启批处理自动队列；现有 `UIBindingCompilationCheck.Run/RunWithRecovery` 改用独立临时脚本与 Prefab，避免改写正式业务文件。检查不传 `-quit`，由检查器完成后退出，证据输出到 `Logs/UIBinding-Stage3/`。
