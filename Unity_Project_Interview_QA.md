# SLG UI Framework：中高级 Unity 开发面试复习手册

核对日期：2026-11-15。基于当前源码、开发报告和历史测试日志整理，共 52 道主问题。每题包含对应答案、重点追问和源码入口。

本文区分“当前已实现”“历史已验证”“未来方案”。本轮只分析并更新本文件，没有运行 Unity、重新执行测试、修改业务代码或启动插件拆分。首次接入时自动迁移手写序列化字段的需求仍然延期。

## 一、项目定位与简历写法

### 推荐项目名称

**Unity UI 框架与编辑器组件绑定工具（个人工程实践项目）**

技术关键词：Unity 2022.3、UGUI / TextMeshPro、C#、asmdef、ScriptableObject、异步生命周期、虚拟列表、Editor 扩展、Prefab 序列化、自动化测试。

### 简历可用描述

以 SLG 邮件、武将、聊天等界面为验证场景，设计与实现 Unity UI 框架及编辑器组件绑定工具，重点解决页面生命周期、异步加载一致性、大列表刷新和 Prefab 引用维护问题。

- 通过 asmdef 划分框架、业务与编辑器代码；以 UICatalog 统一页面注册及实例、缓存、返回策略，建立独立于 Unity 原生回调的 UI 生命周期。
- 实现异步打开请求合并、取消与会话版本校验，处理快速开关、加载失败和旧会话结果迟到；结合实例缓存与事件清理约束控制生命周期。
- 实现固定行高邮件虚拟列表、Item 池化、按 ID 增量绑定和滚动锚点恢复；在既定测试视口下，1,000 / 10,000 条数据均保持 9 个活动 Item。
- 开发基于 Manifest、partial 和生成字段的 UI 组件绑定工具，支持编译后 Prefab 引用回写、自动同步、多 Prefab 共用脚本、Variant 校验及构建前检查。阶段三历史验收通过 54 项 EditMode、29 项 PlayMode 测试及 Android ARM64/IL2CPP 构建。

版面紧张时保留前三条，将工具独立列为一条编辑器工程能力。没有真实工时统计，不写“开发效率提升 80%”；没有真机数据，不写“稳定 60 FPS”“零 GC”。“设计与实现”的个人负责范围应按实际贡献调整，AI 辅助情况如实说明。

### 面试开场：约一分钟

> 这是一个以 SLG 页面验证通用 UI 能力的个人项目。运行时主要解决三个问题：快速开关时状态一致、异步结果不能污染新页面或新会话，以及大量邮件数据下控制界面实例与刷新成本。
>
> 框架层负责页面定义、生命周期、实例和导航；业务层负责数据与展示。邮件列表做了固定行高虚拟化、对象池和增量更新。另外我开发了编辑器组件绑定工具，将组件字段生成与业务代码分离，并处理生成代码触发编译之后的引用回写和失败恢复。
>
> 当前已有阶段性测试和 Android 构建记录，但资源加载仍是 Resources 与直接 Prefab 引用，还未完成 Addressables 资源生命周期、真机性能验证或独立插件发布。

### 当前项目各模块的实际作用

| 模块                           | 当前内容                        | 面试时的侧重点                  |
| ---------------------------- | --------------------------- | ------------------------ |
| UI Framework                 | Catalog、生命周期、实例、层级、导航、加载、缓存 | 主要架构成果，重点讲契约与异常时序        |
| Mail                         | 本地数据服务、详情、未读与奖励状态、虚拟列表、池化   | 主要性能与一致性验证业务             |
| Hero                         | TSV 配置、武将列表与详情、模拟拥有数据       | 说明静态配置与实例数据；列表仍直接创建 Item |
| Chat                         | 模拟消息、输入校验、本地发送与滚动到底部        | 页面接入示例；没有联网、分页或变高虚拟化     |
| Activity                     | 模拟任务、进度与本地倒计时               | 页面展示示例；不是服务器时间驱动的活动系统    |
| Main / Shared                | 主入口、确认框、Toast、文本查询、红点集成     | 页面组合、共用表现和业务接线           |
| Diagnostics / Tests / Editor | 故障注入、诊断、回归、构建、组件绑定          | 说明如何复现、验证与交付，而非只展示界面     |

邮件的虚拟化与池化没有自动覆盖武将、聊天和活动列表。简历应突出已深入验证的模块，避免把某一个页面的能力扩大成全项目统一能力。

### 当前成熟度与表述边界

这是具备工程验证的框架原型，能够体现中高级岗位所关注的状态管理、边界处理和工具链能力；目前还不能描述为已经在商业项目规模下证明的完整生产级框架。

| 范围      | 可以讲的实际成果                                                          | 不要当作已完成的能力                       |
| ------- | ----------------------------------------------------------------- | -------------------------------- |
| 架构      | Framework / Game / Editor 程序集边界，业务按功能组织                           | 每个业务都有独立程序集、完整依赖注入或完整 MVP        |
| A1 配置   | UICatalog、只读定义、启动快照校验                                             | 任意热修改运行中目录、Addressables 接入       |
| A2 生命周期 | OnCreate / OnEnter / OnRefresh / OnClosing / OnClosed / OnDispose | 直接销毁必定走完整关闭流程                    |
| 异步      | 同类型同 Key 请求合并、共享取消、会话隔离                                           | 每调用方独立取消、真正中断 Resources 底层加载     |
| 列表      | 邮件固定行高虚拟化、池化、脏 ID、锚点                                              | 通用变高列表、所有操作 O(1)、数据本身零内存         |
| 绑定工具    | 阶段一至三流程、跨编译恢复、多 Prefab、构建检查                                       | 手写字段一键迁移、任意 C# 自动重构、事务回滚         |
| 交付      | 历史测试通过、Android Development APK 构建                                 | 真机达标、完整 CI/CD、多 Unity 版本认证、已发布插件 |

**历史证据与当前状态：**

- 阶段三验收日期为 2026-11-14：EditMode 54/54、PlayMode 29/29，编译失败恢复检查通过，Android ARM64/IL2CPP 构建成功。
- 证据：`Docs/Testing/DevelopmentReport.md`、`Logs/UIBinding-Stage3/editmode.xml`、`playmode.xml`、`recovery-check.txt`、`build-Android.txt` 和 `android.log`。日志可能没有纳入版本控制，面试前自行确认可展示。
- APK 实际大小为 44,252,370 字节。构建报告包含符号等产物的总大小不能当作 APK 大小；构建成功不能替代真机验收。
- 上述验收覆盖的正式绑定示例是 MailDetailPopup 和 MailItem。当时构建校验通过 2 份 Manifest。
- 当前 MainHUD 另有手动接入修改：`MainHUDBindings.asset` 的 Entries 为空，生成文件已有多个字段，`loadingStatus` 从原来的 TMP_Text 改成了 UnityEngine.UI.Text。它不能算作已通过验证的第三个示例，后续需要单独核对配置、字段类型和 Prefab 引用。本轮保留这些修改。

## 二、复习顺序

“高频”在这里指这个项目容易引出的面试主题，不是对所有招聘公司的统计结论。

| 优先级 | 需要掌握的能力                | 对应题号  | 复习验收方式                      |
| --- | ---------------------- | ----- | --------------------------- |
| P0  | 架构、配置、生命周期、导航与缓存       | 1—8   | 画出依赖和状态变化，解释 Closing 中重开的行为 |
| P0  | 异步合并、取消、会话隔离、事件清理      | 9—14  | 手推“点击两次→关闭→切账号→旧请求完成”       |
| P0  | 集合复杂度、虚拟列表、增量刷新、池化     | 15—20 | 不看源码写出可见区间公式和锚点算法           |
| P0  | 工具全流程、partial、序列化、编译恢复 | 31—42 | 解释字段怎么生成、引用何时真正写入 Prefab    |
| P1  | 红点、UGUI 性能、诊断、交付与测试    | 21—30 | 区分实例数、CPU、GC、GPU，以及历史数据的限制  |
| P1  | Variant、同步防循环、失败与构建检查  | 43—49 | 说明“不自动做什么”以及失败后如何恢复         |
| P1  | 插件独立性与产品化              | 50—52 | 给出明确依赖、可安装的包结构和接入验收标准       |

高级岗位通常继续追问：为什么选这个方案、什么条件下会失效、怎样验证、升级如何保护旧资产。中级岗位至少应能独立讲清调用链并修改关键逻辑。框架项目也不能替代岗位所要求的渲染、资源系统或具体玩法经验。

以下源码位置默认相对 `Assets/_Project/Scripts/`。首次出现目录使用完整相对路径；同题中的同目录文件不重复前缀。

## 三、运行时框架与业务实践：问题和答案

### 第 1 题：如何介绍整体架构？为什么没有按 Manager 随意堆放？

**回答：**

Framework 提供 UIBase、UIManager、配置定义、加载接口、对象池和事件红点机制，不引用具体邮件或武将页面。Game 按业务组织数据、服务、页面和业务注册；Bootstrap 中的 GameLauncher 负责启动组装与模拟会话切换。Editor 提供配置、绑定、构建等开发工具。

UIManager 管理页面之间的关系；UIBase 管单个实例的状态与表现；MailDataManager 管邮件状态；MailPanel 管列表展示。这样可以分别测试打开流程和数据变化，而不是让一个管理器了解所有业务。

**追问：这是完整的 MVP / MVVM 吗？**

不是。MailPanel 仍直接调用数据服务并承担虚拟列表算法。当前重点是明确职责与依赖，而不是套用模式名称。业务交互继续增长后，可把页面协调逻辑和通用列表组件分别抽离，前提是有明确复用需求。

**源码：**`Runtime/Framework/UI/Core/UIManager.cs`、`Runtime/Framework/UI/Base/UIBase.cs`、`Runtime/Bootstrap/GameLauncher.cs`、`Runtime/Game/Features/Mail/`。

### 第 2 题：asmdef 是什么？文件夹分层与程序集分层有什么区别？

**回答：**

asmdef 定义一组 C# 脚本编译为哪个程序集及其引用、平台限制。文件夹帮助人理解代码；程序集引用约束编译期依赖，能阻止 Framework 意外使用 Game 类型，也可缩小一部分改动的重新编译范围。它不是线程、进程，也不自动形成资源包。

当前 SLG.Game 引用 SLG.Framework；SLG.Editor 为 Editor-only，但仍引用 Game、Framework、UGUI 和 TMP。Bootstrap、Diagnostics 与业务共用 Game 程序集，并非每个目录都有独立 DLL。程序集越多也不一定越好，需要结合稳定边界和编译成本。

**追问：为什么挪程序集后会出现 MovedFrom？重新编译能替代吗？**

命名空间、程序集、类名变化可能影响旧资产对类型的识别。MovedFrom 为类型迁移提供旧身份信息，和字段重命名的 FormerlySerializedAs 不是一回事。重新编译只生成新类型，不保证旧序列化记录已迁移。要去掉兼容标记，先确认旧资产及外部依赖均完成迁移与验证；不能只看代码能否编译。当前源码仍存在这些标记。

**源码：**`Runtime/Framework/SLG.Framework.asmdef`、`Runtime/SLG.Game.asmdef`、`Editor/SLG.Editor.asmdef`。

### 第 3 题：A1 的 UICatalog 解决了什么问题？为什么要有运行时快照？

**回答：**

UICatalog 是可编辑的 ScriptableObject 目录；每个 Entry 定义业务 Key、DirectPrefab 或 Resources 来源、页面类型、层级及实例、缓存、遮罩、返回策略。UIRegistry 初始化时先构造并完整校验新的字典，再替换旧快照，避免只注册了一半就让业务开始运行。

UIDefinition 的属性只读，将页面定义与实例状态、单次打开参数分开。这样修改 Inspector 中的原始目录不会悄悄改变已经运行的页面策略。布局、Item 引用和动画参数仍属于 Prefab，不全部塞进 Catalog。

**追问：校验不只是查重复 Key 吗？**

还检查资源来源互斥、路径格式、枚举值、Type 与 Layer 的对应、遮罩关闭和返回策略的适用范围，以及重复 Prefab / Resources 路径。Resources 资源加载后还要校验实际 Prefab。当前 Type 与 Layer 采用固定对应，是有意收窄的配置契约。

**源码：**`Runtime/Framework/UI/Configuration/` 中的 `UICatalog`、`UICatalogEntry`、`UIDefinition`、`UIRegistry`；`Tests/EditMode/UICatalogTests.cs`。

### 第 4 题：为什么不用 Awake / OnEnable / OnDisable 直接表示 UI 业务生命周期？

**回答：**

Unity 回调表示对象的创建、激活与销毁，不完整表达“这次页面业务打开了没有、正在关闭还是已关闭、只是被上层页面盖住”。缓存页面可能存在很久，却被多次打开；覆盖页面也不一定 SetActive(false)。

当前契约：OnCreate 初始化一次；OnEnter 开始一轮打开并接收参数；Opening / Opened 状态重复打开走 OnRefresh；OnClosing 开始退出；OnClosed 关闭完成；OnDispose 最终释放且防重复。Closing 中重新打开走 OnEnter，而不是 OnRefresh。

按钮的固定监听可在 OnCreate / OnDispose 配对；每轮打开所需的数据监听和取消源按打开周期管理，并防止关闭中重开造成重复订阅。需要立刻终止的异步工作应在 OnClosing 处理。

**追问：Awake 能读取 UIDefinition 吗？直接 Destroy 一定执行 OnClosed 吗？**

当前定义在 Instantiate 之后由管理器注入，Awake 可能先执行，因此依赖定义的初始化放在 OnCreate。直接销毁走 Dispose 兜底，不应假定一定经过完整关闭动画及 OnClosed。

**源码：**`Runtime/Framework/UI/Base/UIBase.cs`、`Runtime/Game/Features/Mail/UI/MailPanel.cs`。

### 第 5 题：快速打开、关闭、重开，以及生命周期回调中重入，怎样保持一致？

**回答：**

UIBase 用 Closed、Opening、Opened、Closing、Disposed 区分状态。新的切换操作停止旧动画并推进 transition 版本，动画结束和关键回调之后检查版本及销毁状态。只有仍有效的操作可以提交最终状态。

例如 OnClosed 中业务又打开页面，旧关闭流程不能接着通知管理器把它放入缓存。检查“仍是这一轮操作”比只检查对象非空更重要。StopCoroutine 负责停止执行，版本检查负责禁止过期流程提交结果，两者用途不同。

**追问：单线程为什么也会重入？**

调用生命周期或业务委托时，对方可以同步调用 Open、Close 或 Release，返回后原函数还会继续。因此没有多线程也存在逻辑重入。不能只在动画最后加一次检查；调用外部逻辑后同样要重新确认当前操作有效。

**源码：**`Runtime/Framework/UI/Base/UIBase.cs` 的 Open、Close、动画完成与 Dispose 流程；`Tests/PlayMode/ArchitectureRegressionTests.cs`。

### 第 6 题：Prefab、实例、Single / Multi 与缓存是什么关系？

**回答：**

Prefab 是模板身份，实例是运行时创建的对象，打开请求是一次业务意图。UIManager 分别记录实例 ID 与来源 Prefab ID，不能仅用脚本 Type 当作唯一身份，因为同一个类可以挂在多个 Prefab 上。

Single 会复用该 Prefab 未销毁的实例，包括正在关闭的对象。Multi 可以同时存在多个实例，但也会复用已关闭对象。关闭后 Retain 策略进入缓存，其他策略释放实例；释放实例不等于释放资源加载句柄。

**追问：缓存是严格 LRU 吗？会不会无限增长？**

当前是按完成关闭后进入缓存的顺序淘汰，默认容量为 12。它更接近“最早进入关闭缓存的实例先淘汰”，不能包装为带内存权重的严格 LRU。大图或复杂页面的内存成本不一样，生产项目可进一步引入预算、分组和低内存清理策略。

**源码：**`Runtime/Framework/UI/Core/UIManager.cs` 的 OpenResolved、关闭完成处理、TrimCache、ReleaseUI。

### 第 7 题：Panel、Popup、遮罩、返回键和输入怎么协作？

**回答：**

Panel 使用有序集合维护页面关系，顶部页面可见并参与输入，下面页面可以保持实例但处于覆盖状态；Popup 维护弹窗顺序，顶部弹窗获得交互，遮罩放在它下方，按配置决定点击遮罩是否关闭。

Back 优先取消待打开请求；没有待打开请求时优先处理顶层 Popup，再处理顶层 Panel。Block 策略阻止本次返回，不继续穿透到底层。返回行为与缓存释放是不同职责：返回关闭页面，是否保留由缓存策略决定。

**追问：被遮住就不运行了吗？CanvasGroup.alpha=0 就不会接收点击吗？**

都不能直接这样推断。覆盖状态还需要管理 interactable / blocksRaycasts；对象没有停用时，订阅和脚本仍可能执行。当前 IsOpen 包括 Closing，也不能等同于可点击。现有方案不是适用于任意多个独立 Canvas 的完整输入路由系统。

**源码：**`Runtime/Framework/UI/Core/UIManager.cs` 的 Back、RefreshPresentation；`Runtime/Framework/UI/Base/UIBase.cs`。

### 第 8 题：为什么确认框和 Toast 不放进框架管理器的具体业务代码里？

**回答：**

框架提供 Popup / Toast 的层级、实例和生命周期机制；具体确认框 Prefab、文案参数和业务回调由 GameUIService 及具体页面提供。UIManager 不需要知道“删除邮件”的按钮文字或回调。

“所有项目都可能用”不等于现在就必须进框架。通用机制与具体表现分开，才方便不同项目使用不同界面风格。真正抽成 SDK 时，可以再将默认页面作为可选 Samples，而不是核心依赖。

**追问：现有依赖注入程度如何？**

资源加载通过接口可以替换，业务服务仍有静态入口，并未完整引入 DI 容器。可测试性通过可替换加载器、可重建会话和独立测试实现；不应宣称所有依赖都已注入。

**源码：**`Runtime/Game/Shared/UI/GameUIService.cs`、`Runtime/Game/Shared/UI/Dialogs/`、`Runtime/Game/Shared/UI/Toasts/`。

### 第 9 题：连续点击同一个入口，为什么不会重复加载？

**回答：**

异步打开以请求类型与 Catalog Key 组合为键，保存待完成请求。同键新调用复用现有任务，并更新请求中的 Data，因此当前语义是“一个待完成打开意图，采用最新参数”。完成后移除自己的记录。

finally 清理时还要确认字典中保存的仍是当前请求对象，否则旧请求结束可能删除后来创建的同键请求。这是异步代码很容易忽略的身份检查。

**追问：多实例窗口是不是每点一次就一定创建一个？取消某个调用方会影响别人吗？**

目前 pending 请求合并也会影响同键 Multi 页面，因此待加载期间的多次点击不等价于多次创建。调用方取消会取消共享请求，其他等待方也受影响。它不是“共享资源加载、独立打开与独立取消”的完整实现；如果业务要求逐次打开，需要重新划分这两层。

**源码：**`Runtime/Framework/UI/Core/UIManager.cs` 的 OpenUIAsync、Pending、CompleteOpen。

### 第 10 题：CancellationToken 能否真正取消 Resources.LoadAsync？

**回答：**

当前加载器用 TaskCompletionSource 将 AsyncOperation 转成可等待的 Task，并注册完成事件和取消通知。取消可以停止等待、阻止后续创建页面，但不表示 Unity 已中止底层 Resources 资源加载。

完成后再次检查 Token，并在 finally 清理完成事件和取消注册，处理“取消与完成非常接近”的情况。管理器也会在真正打开页面前重新检查请求是否仍有效。

**追问：取消源应该什么时候释放？**

取消用于通知，Dispose 用于释放取消源持有的资源，二者不等价。MailPanel 为每轮打开管理自己的 CTS。管理器 Pending 的 CTS 仍有补充统一释放审计的空间，所以不能宣称所有异步句柄已经完全治理。

**源码：**`Runtime/Framework/UI/Loading/ResourcesUIResourceLoader.cs`、`Runtime/Framework/UI/Core/UIManager.cs`、`MailPanel.cs`。

### 第 11 题：切换账号时，如何防止旧请求打开新账号的页面？

**回答：**

管理器在重建会话时递增 generation，取消并清除待打开请求、释放旧实例。每个异步请求记录开始时的 generation，完成后校验管理器是否仍存在、是否正在重置、Token 是否取消、generation 是否一致。

GameLauncher 同时清理业务监听、邮件数据、红点与事件，再初始化新的本地模拟会话。只清空 UI 字典不够，否则旧异步结果、静态事件或数据仍可能影响新页面。

**追问：Token 已取消，为什么还要 generation？**

取消是协作式协议；不同操作不一定都能中断。generation 明确表达结果属于哪一轮上下文，作为提交结果前的最后约束。当前账号 A/B 是本地演示，不是服务器认证、断线重连或真实账号系统。

**源码：**`Runtime/Bootstrap/GameLauncher.cs` 的 SwitchSession；`Runtime/Framework/UI/Core/UIManager.cs` 的 ResetSession、CompleteOpen。

### 第 12 题：async / await、协程和线程有什么区别？项目里为什么用 Task.Yield？

**回答：**

async / await 描述异步等待，不自动创建后台线程；协程由 Unity 调度，同样不等于并行线程。Unity 对象创建和大多数 API 应在主线程调用。当前打开入口按 Unity 主线程调用来设计，不提供任意后台线程调用的线程安全保证。

CompleteOpen 开始处的 Task.Yield 让方法先让出执行，确保调用方来得及把返回 Task 存到 Pending，再进入可能很快结束的加载或失败流程，避免任务赋值与完成之间的同步竞态。

**追问：用 Task.Run 加载或 Instantiate 能加速吗？**

不能把 Unity API 随意搬到线程池。可以考虑把与 Unity 对象无关的纯数据计算放到后台，再在主线程提交。还要处理取消、异常、结果过期和线程切换成本；本项目没有宣称实现后台 UI 构建。

**源码：**`Runtime/Framework/UI/Core/UIManager.cs`、`Runtime/Framework/UI/Loading/ResourcesUIResourceLoader.cs`。

### 第 13 题：加载失败如何收尾？将来切换 Addressables 是否只需要换一个加载器？

**回答：**

失败或取消都必须清理 pending 状态，保证按钮能够重试。内部 CompleteOpen 在取消时返回 null；对外 OpenUIAsync 则返回带状态的 UIOpenResult，区分成功、取消和失败，有效会话中的异常消息会进入失败结果。打开阶段如果已经创建实例却抛异常，管理器释放该实例，避免留下半初始化页面。

换 Addressables 不只是换 LoadAsync。需要定义资源句柄由谁持有、多个实例共享资源时怎样计数、缓存实例何时释放租约、取消后完成的句柄如何归还，以及会话切换和应用退出的释放顺序。当前接口主要负责加载，没有完整资源租约协议。

**追问：Destroy 实例是否等于卸载纹理和 Prefab？**

不是。对象实例生命周期和资源生命周期不同，Resources 引用、目录直接引用及其他持有者都可能继续保留资源。未来应将资源句柄与实例分开建模，而不是在每次关闭时盲目卸载。

**源码：**`Runtime/Framework/UI/Loading/IUIResourceLoader.cs`、`ResourcesUIResourceLoader.cs`、`Runtime/Diagnostics/Loading/DiagnosticUIResourceLoader.cs`。

### 第 14 题：事件为什么会泄漏？当前代码如何避免重复回调？

**回答：**

长生命周期发布者或静态字典持有委托，委托又持有订阅对象，就可能使已关闭页面仍被引用。需要明确订阅所有者和有效期：打开时订阅，关闭或销毁时解除，重开时有防重复保护，会话重建时兜底清理。

EventManager 的 Add 有委托去重，移除最后一个监听后清理字典键；MailPanel 也有自己的订阅状态。池化 Item 归还时清理旧点击回调，防止对象复用后仍操作上一条数据。不能将去重当作不需要解除订阅的理由。

**追问：所有事件通道都做了去重与异常隔离吗？**

没有。RedPointManager 的监听添加没有同样的去重；普通多播委托调用中，一个监听抛异常可能阻断后续监听。改进时需要明确是否逐监听捕获异常及如何记录，而不能简单吞掉错误。

**源码：**`Runtime/Framework/Events/EventManager.cs`、`Runtime/Framework/RedPoints/RedPointManager.cs`、`MailPanel.cs`、`MailItem.cs`。

### 第 15 题：邮件数据为什么同时用 List 和 Dictionary？复杂度是什么？

**回答：**

List 保存展示顺序并支持按索引取数据，Dictionary 按稳定 ID 查找邮件。典型情况下按索引访问 O(1)，字典查找平均 O(1)，但在头部插入、按对象删除 List 和当前 IndexOf(id) 都有 O(N) 成本。

两份索引需要在添加、删除、重置时同步维护。虚拟列表控制的是可视对象和绑定量，不会自动消除数据排序、查询索引或结构修改成本。GetMailList 返回新 List，也有分配成本，不能在每帧热路径无节制使用。

**追问：再加 ID→Index 字典是否就全部 O(1)？**

不能。头部插入会改变大量索引，维护映射同样可能 O(N)。应根据读取、插入和排序频率选择数据结构，先测实际瓶颈，而不是为简历堆叠字典。

**源码：**`Runtime/Game/Features/Mail/Services/MailDataManager.cs`。

### 第 16 题：固定行高虚拟列表如何计算可见项？

**回答：**

设行高为 h、间距为 s、步长 d=h+s，视口高 H，滚动偏移 y，数据量 N，缓冲行数 b。可使用半开区间：first=max(0, floor(y/d)-b)，last=min(N, ceil((y+H)/d)+b)。Content 高度根据总数据量计算，当前实现还保证不小于视口高度。

只给区间内的数据分配 Item，把区间外的 Item 归还池。当前活动字典以展示索引为键，业务数据使用邮件 ID；二者不是同一个概念。活动对象数量主要由视口、行高和缓冲决定，数据从一千增加到一万不需要一万个 GameObject。

**追问：为什么说 9 个 Item 不能成为永久指标？**

9 来自特定视口测试。换分辨率、行高或缓冲区后数量会变；所有邮件数据仍占内存。合理结论是可视实例规模与视口相关，不能写成“任意分辨率固定 9 个对象”或“数据量不影响任何性能”。

**源码：**`Runtime/Game/Features/Mail/UI/MailPanel.cs`；`Tests/PlayMode/UIRegressionTests.cs`。

### 第 17 题：增量刷新和批量通知是怎样配合的？

**回答：**

邮件状态变化携带变化种类和稳定 ID。普通 Update 加入 dirtyIds，插入、删除、重置则标记结构变化；页面在 LateUpdate 合并处理，避免同一帧每个事件都完整刷新一次。

普通变化只重绑命中的可见 Item；结构变化会重算区间和重绑受影响的显示。当前实现仍遍历可见区间检查 dirtyIds，不是每次更新只有严格 O(1) 的 UI 工作。汇总文本只在数量或未读数变化时更新。

**追问：BeginBatch 是把全部变化合成一条事件吗？**

不是。数据服务批处理中暂存 MailChange，最外层 BatchScope 结束时仍逐条通知 Changed，再统一发送旧式汇总通知；页面借助 dirtyIds 和一帧一次刷新进一步合并。要区分数据通知批次、事件数量和真正 UI 刷新次数。

**源码：**`MailPanel.cs` 的 Changed、LateUpdate、Refresh；`Runtime/Game/Features/Mail/Services/MailDataManager.cs` 的 BeginBatch、Publish。

### 第 18 题：列表头部插入邮件，怎样避免阅读位置跳动？

**回答：**

在结构变化前记录顶部锚点邮件 ID，以及视口顶部相对该行的像素偏移。变化后按 ID 找到新的索引，再以“新索引×行步长+原偏移”恢复滚动位置，并按 Content 新高度限制边界。

如果只保存旧索引，头部插入一条后就会定位到另一封邮件。稳定 ID 保持内容身份，像素偏移保持阅读位置；锚点被删除时退化到接近旧索引的位置。

**追问：当前算法的成本和适用限制是什么？**

IndexOf(id) 是线性查找，结构变化时可能 O(N)。固定行高让偏移与索引可直接换算，变高列表需要高度缓存和前缀和等结构，还要考虑图片或文字异步改变高度后的锚点修正。

**源码：**`Runtime/Game/Features/Mail/UI/MailPanel.cs` 的锚点记录与恢复逻辑；`MailDataManager.IndexOf`。

### 第 19 题：对象池与虚拟化有什么区别？Item 复用时要清理什么？

**回答：**

对象池减少重复 Instantiate / Destroy；虚拟化限制同时需要的视图数量。只有对象池而仍为一万条数据保留一万个激活 Item，不能解决大列表显示成本。

Item Bind 必须覆盖新数据的所有显示状态，包括标题、未读、奖励标记和点击目标。Release 清理旧回调及数据状态，防止展示残留或点击旧 ID。业务更新不能假设这个 GameObject 永远对应同一封邮件。

**追问：对象池越大越好吗？**

不是。池会保留内存和对象引用。当前有 inactive 上限和裁剪，关闭页面会归还可见项，最终销毁时清池。应结合复用峰值和对象成本设置容量，并通过连续复用测试检查一次点击只触发一次。

**源码：**`Runtime/Framework/UI/Pooling/UIItemPool.cs`、`IUIItemPoolable.cs`、`Runtime/Game/Features/Mail/UI/MailItem.cs`。

### 第 20 题：为什么打开邮件详情传 ID，而不是传 Item 或可变 MailData？

**回答：**

Item 是可复用的视图，不能代表长期稳定的业务身份。传 MailData 引用也可能在等待加载期间变旧，或者跨越会话生命周期。传 ID 后由当前业务服务查询，可显式处理邮件已经删除、奖励状态变化等情况。

ID 只解决业务身份，不自动解决会话归属，因此还需要打开请求的取消和 generation 校验。生产项目的服务端 ID 若在不同账号间重用，应将账号上下文一并纳入数据访问约束。

**追问：展示层能直接把 IsRead 改成 true 吗？**

应该由数据服务完成状态变更并发通知，让未读计数、详情、列表和红点共享事实来源。页面直接修改局部字段容易造成显示正确但汇总状态错误。

**源码：**`Runtime/Game/Features/Mail/UI/MailDetailPopup.cs`、`MailPanel.cs`；`Runtime/Game/Features/Mail/Services/MailDataManager.cs`。

### 第 21 题：红点树如何聚合？为什么把父节点设为 0 不一定清掉红点？

**回答：**

节点区分 SelfCount 和 TotalCount，总量等于自身与子节点总量之和。业务通过 MailRedPointBinding 把未读邮件数写到邮件节点，框架逐层重新计算，计数真正变化时才通知视图。

父节点自身为 0，子节点仍可能非 0。清整棵子树需要先清后代自身计数，再从叶到根重算；但业务未读状态未变时，下一次通知又会恢复红点。因此“全部已读”应该改业务数据，而不是只清界面的红色标记。

**追问：传播是否严格 O(树高)，树结构是否绝对安全？**

当前每层重算都会遍历子节点，所以成本还与各层子节点数有关；也不能从树的名字推断已经具备完整的环检测和任意重新挂父节点保护。业务注册目前是受控配置，若开放给外部模块，应补结构校验。

**源码：**`Runtime/Framework/RedPoints/RedPointNode.cs`、`RedPointManager.cs`；`Runtime/Game/Integration/RedPoints/MailRedPointBinding.cs`。

### 第 22 题：泛型事件能否避免 GC？object 参数有什么代价？

**回答：**

泛型 Action<int> 可避免为了传递 int 而把它装箱到 object；但泛型不等于零分配。捕获局部变量的 lambda、创建委托、字符串拼接、LINQ 临时集合、GetInvocationList 都可能分配。

UIBase 使用 object 作为通用打开参数，传入值类型时会装箱，也失去编译期参数约束。优点是 API 简单，缺点是错误延后到运行时；复杂框架可考虑类型化参数或入口封装，但需要平衡易用性和 API 数量。

**追问：要不要把所有 lambda、foreach 全部删掉？**

不应按语法形式盲目优化。结合目标运行环境、集合具体类型和 Profiler 判断热路径。当前缓存点击委托、复用临时集合是明确场景的优化；不能把编辑器离线扫描也按每帧预算来限制。

**源码：**`Runtime/Framework/Events/EventManager.cs`、`Runtime/Framework/UI/Base/UIBase.cs`、`MailPanel.cs`。

### 第 23 题：UGUI 的性能瓶颈有哪些？对象数减少以后为什么还可能卡？

**回答：**

CPU 侧关注布局计算、Graphic 重建、Canvas 批处理更新、脚本刷新和射线检测；GPU 侧关注 Draw Call、材质切换、透明 Overdraw 和纹理带宽。对象数只是其中一个指标。

可按更新频率划分 Canvas，避免频繁变化影响过大的重建范围，但拆分过多也可能增加批次。动态列表可以明确计算布局，减少多层 LayoutGroup / ContentSizeFitter 的相互驱动；没有交互需求的 Graphic 关闭 raycastTarget。图集、共享材质、字体资产和遮罩也需要结合实际渲染结果分析。

**追问：把 alpha 设为 0 或把节点移到屏幕外就完成优化了吗？**

不能保证。脚本、布局与输入可能仍运行。要先通过 CPU Profiler、UI Profiler、Frame Debugger 和目标设备确认瓶颈，再决定隐藏、停用、虚拟化或拆 Canvas。本文不把这些优化建议全部算作当前已实施成果。

**源码：**`Runtime/Game/Features/Mail/UI/MailPanel.cs`、`Runtime/Framework/UI/Base/UIBase.cs`；各业务 Prefab 的布局与组件设置。

### 第 24 题：你怎样证明优化有效？现有数字能证明什么？

**回答：**

先固定场景、数据、视口、设备和测试流程，记录基线，再单独改变策略进行对照。当前诊断入口支持 100 / 1,000 / 10,000 条数据、完整列表与虚拟化对照、加载延迟与失败、循环开关及模拟会话切换。

可以观察活动 Item、池大小、实例数、监听数、打开耗时，以及采样期间的 P50 / P95 帧耗时和托管内存等。历史 9 个 Item 的测试证明可视对象规模受控，不直接证明某台手机稳定多少 FPS。

**追问：打开耗时、内存上涨和 GC 次数要怎样解释？**

当前管理器的打开 CPU 计时不包含完整异步加载和动画时长。应用级 GC / 内存数据不能全部归因于 UI。缓存、字体图集和采样工具自身都有影响；泄漏需要观察多轮操作后的趋势、引用链及释放后的稳定状态。没有真机测试，不宣称真机指标。

**源码：**`Runtime/Diagnostics/UI/DemoDiagnostics.cs`、`Runtime/Diagnostics/Loading/DiagnosticUIResourceLoader.cs`、`Docs/Testing/DevelopmentReport.md`。

### 第 25 题：确认框怎样保证结果只触发一次？Toast 为什么使用非缩放时间？

**回答：**

确认框用 hasResult 表示本轮已有明确结果。按钮处理先标记结果并保存当前参数，再按配置关闭和调用回调；OnClosed 在没有明确结果且配置允许时才补取消回调，并先清理内部状态，降低回调重入导致旧状态污染的风险。

Toast 每次显示先停止上一次计时，再启动新的 WaitForSecondsRealtime，关闭开始时停止计时。UIBase 动画也使用非缩放时间，使游戏暂停时 UI 仍可响应。

**追问：直接销毁确认框一定回调取消吗？确认后不关闭还能重复确认吗？**

不能把当前实现说成强保证的结果 Promise。直接销毁走 OnDispose，主要清理引用与监听，并不等于 OnClosed 的取消语义；hasResult 置位后，若配置不关闭，本轮也不会继续重复触发确认。若业务有不同要求，需要明确协议再调整。

**源码：**`Runtime/Game/Shared/UI/Dialogs/ConfirmPopup.cs`、`ConfirmPopupData.cs`、`Runtime/Game/Shared/UI/Toasts/Toast.cs`。

### 第 26 题：屏幕适配、Safe Area、TMP 和本地化应怎样解释？

**回答：**

锚点决定随父区域变化的关系，CanvasScaler 决定设计分辨率到设备分辨率的缩放。Safe Area 是额外的可用屏幕区域约束，当前 UISafeArea 监听尺寸或 safeArea 变化，把屏幕安全矩形归一化为根 RectTransform 的 anchorMin / anchorMax。

这依赖父区域与全屏坐标的对应关系，并不能直接用于任意嵌套面板。TMP 还需要关注字体字形、fallback、动态字体图集和文本更新成本。当前 TextManager 从 TSV 读取中文列，以 textId 查询、格式化文本，缺失时返回带标记的 ID；这不等于完整国际化，多语言切换、长度变化、RTL、数字格式和资源切换仍是独立问题。

**追问：Android 构建成功是否证明异形屏、横竖屏和字体都没有问题？**

不证明。需要在目标设备上测试刘海区、旋转、缩放、输入法和字体缺字，记录设备与版本。当前项目没有完整的真机适配验收报告。

**源码：**`Runtime/Framework/UI/Components/UISafeArea.cs`；业务 Prefab 的 CanvasScaler、RectTransform 和 TMP 配置。

### 第 27 题：代码、Prefab、美术、配置怎样组织？移动资源为什么要保留 .meta？

**回答：**

代码按职责和业务组织，Prefab 主要按业务集中，资源加载策略由目录或加载层表达，不应仅因“运行时能加载”就把同一业务拆得难以维护。当前 Resources 来源仍受 Resources 路径规则约束；未来使用 Addressables 时，资源文件夹和加载分组可以分别设计。

.meta 中保存资产 GUID，引用依赖稳定身份而不只依赖文件名。移动资产时连同 .meta 保留，通常能保持引用；删除后重新创建同名文件不等于原资产。字段名、类型身份和资源 GUID 是不同层次的迁移问题。

**追问：UICatalog 与普通业务配置应该合在一起吗？**

没有必要。Catalog 描述框架页面契约，英雄等配置描述业务数据。只共享确有必要的加载或校验机制，避免一个巨型配置管理器理解所有业务。当前 ConfigLoader 以换行和制表符拆分 TSV，不能当成完整支持引号、转义和多行单元格的通用解析器；ConfigManager 的加载标记也不等于所有数据严格有效。配置、生成文件及必要的 .meta 应纳入版本控制，而 Library 缓存不是项目事实来源。

**源码：**`Runtime/Game/Configuration/ConfigManager.cs`、`Runtime/Framework/Configuration/ConfigLoader.cs`、`Runtime/Framework/UI/Configuration/`；`Docs/Architecture/ProjectStructure.md`。

### 第 28 题：将邮件扩成联网系统，或扩成聊天、World UI，哪些设计需要改变？

**回答：**

联网领奖不能以客户端 ClaimReward 为最终事实。需要请求幂等标识、服务器校验、等待态、失败重试和状态对账；页面关闭不一定应该取消业务交易，UI 订阅生命周期与业务操作生命周期要区分。

聊天的变高消息需要高度测量和缓存、前缀和或其他区间查询，以及顶部插入历史消息和异步图片撑高后的锚点保持。现有固定行高邮件算法不能直接声称支持这些。

活动页目前用 Time.deltaTime 递减本地剩余时间；真实限时活动应基于服务器结束时间和校准后的当前时间计算，不能让暂停、后台或重开页面改变活动期限。还可仅在显示秒数变化时更新文本，而不是每帧格式化同一秒。

World UI 还涉及世界坐标到屏幕转换、相机与遮挡、距离裁剪、可见性和更新频率。当前相关演示或基类不等于完整世界标记系统。

**追问：会优先继续加业务页面吗？**

目标是通用框架时，应先补当前契约和资源所有权、接入成本与测试，再以实际需求驱动扩展。这里是未来设计讨论，不表示已恢复 A3 或本轮开始开发。

**源码：**`MailDataManager.ClaimReward`、`Runtime/Game/Features/Chat/`、`Runtime/Diagnostics/Samples/UIWorldBase.cs`。

### 第 29 题：项目测试怎样分层？为什么不能只手动点一遍？

**回答：**

EditMode 适合目录策略、生成规则、资产检查等无需运行游戏的逻辑；PlayMode 验证生命周期、动画切换、输入关系、池化与列表行为。编辑器脚本生成还需要真正触发编译和 Domain Reload 的集成流程，普通单次测试调用不足以覆盖。

手动演示用于观察视觉和操作体验，不能稳定覆盖时序边界。测试要验证业务不变量，例如旧请求不创建页面、重开不被旧关闭回调缓存、一次点击只回调一次、列表实例数不会随数据量线性增加。

**追问：54 / 29 个测试是否说明当前分支百分之百可靠？**

不说明。它们是 2026-11-14 阶段三快照的历史通过记录，数量也不是覆盖率。之后 MainHUD 有手动修改；本轮只做静态核对，没有重跑。测试、构建、设备验证分别证明不同层次，不能互相替代，也不能把本地脚本称为已上线 CI。

**源码：**`Tests/EditMode/`、`Tests/PlayMode/`、`Logs/UIBinding-Stage3/`、`Docs/Testing/DevelopmentReport.md`。

### 第 30 题：这个项目的不足是什么？AI 辅助后怎样证明是你的能力？

**回答：**

当前不足包括资源句柄释放协议未闭环、共享取消语义不适合所有业务、列表只覆盖固定行高、若干静态服务需要更严格的生命周期审计、工具首次迁移手写字段仍不方便，以及缺少真机和跨项目兼容验证。这些应给出影响范围和下一步验证方式，而不是笼统说“还可以优化”。

AI 可以参与代码和测试草案，但个人贡献要说明具体做了哪些需求判断、方案取舍、代码检查、复现和验收。能够独立解释并修改关键路径，比背诵完整答案更重要。未亲自完成的部分不能表述为全部独立手写。

**追问：面试官现场改需求怎么办？**

先澄清行为契约，再指出受影响的状态、数据与测试。例如把“同键共享取消”改成“每个调用独立取消”，应先分离资源加载任务和打开请求，再设计等待者生命周期；不是只删掉一个 Cancel 调用。可以现场画流程或做小范围修改证明理解。

**源码：**优先准备 `UIBase`、`UIManager.CompleteOpen`、`MailPanel`、`UIBindingPipeline` 四处关键路径。

## 四、UI 组件绑定工具：描述、原理和面试问答

### 工具的推荐名称与描述

**推荐名称：Unity UI 组件绑定与代码生成工具。**

“序列化工具”容易让面试官以为你实现了 JSON、二进制存档或通用对象序列化协议。这里利用的是 Unity 已有序列化能力，自研部分是绑定配置、字段生成、资产写入及其编辑器工作流。

简历可以单独写：

> 开发 Unity 编辑器 UI 组件绑定工具，以 Manifest 管理组件引用并生成 partial 序列化字段，自动完成编译后 Prefab 引用回写；支持变更检测、多 Prefab 共用脚本、Variant、失败重试及构建前一致性校验，减少手写查找和重复拖拽维护。

价值主要是维护性、可验证性和开发效率。不要描述成“每帧自动生成 UI”“自研 Unity 序列化引擎”“运行时反射注入框架”。

### 第 31 题：这个工具解决的实际问题是什么？相比手动拖引用有什么价值？

**回答：**

手写 SerializeField 再拖拽引用是有效的基础方案，但页面组件多时，字段声明、Prefab 引用和团队命名容易不一致；节点改动后也可能留下失效引用。工具将需要暴露的组件集中在 Manifest 中，并对字段、目标、脚本和 Prefab 关系进行校验。

生成文件只负责声明字段，业务文件继续写事件和展示逻辑。组件引用由编辑器写入 Prefab，运行时由 Unity 恢复，不需要工具在 Awake 逐条查找。

**追问：是不是完全零手工接入？**

不是。开发者仍要选择 Prefab 和业务脚本、确定需要暴露的组件与字段名、处理业务成员冲突及破坏性变化。候选扫描减少重复输入，但不会理解按钮业务含义。手写序列化字段的一键迁移尚未实现。

**源码：**`Editor/UI/Binding/UIBindingWindow.cs`、`UIBindingManifest.cs`、`UIBindingGenerator.cs`。

### 第 32 题：从选择组件到运行时使用，这条流程到底怎么走？

**回答：**

1. 业务 MonoBehaviour 已编译，满足工具约束，并声明为 public partial class。
2. 创建或选择 Editor 目录下的 Manifest，指定 Prefab 根资产和业务 MonoScript。
3. 添加绑定项，确认字段名、目标对象和声明类型；可扫描候选，再人工确认。
4. 预检查当前 Manifest 及使用同一脚本的其他配置，生成与业务文件同目录的 `.Bindings.g.cs`。
5. Unity 导入脚本并编译。工具保留任务，等待新字段真实出现在已编译类型中。
6. 加载 Prefab 内容，通过 SerializedObject 将相应组件引用写入字段，保存指定 Prefab，并记录成功快照。
7. 游戏运行时，普通 Unity 序列化机制恢复这些字段，业务代码直接使用。

**追问：生成 C# 文件成功，就算绑定完成了吗？**

不算。还要经过编译、字段检查、引用写入和资产保存。仅有字段声明但引用为 null，业务仍会失败。这也是工具需要任务状态和构建校验，而不能只做一个文本模板按钮的原因。

**源码：**`Editor/UI/Binding/UIBindingPipeline.cs`、`UIBindingGenerator.cs`、`UIBindingChanges.cs`。

### 第 33 题：partial 和 .g.cs 分别是什么？两份文件为什么能访问同一个 private 字段？

**回答：**

partial 是 C# 语言特性：同一程序集、同一命名空间内，匹配的分部类型声明在编译后合成同一个类型。`.g.cs` 是生成文件的命名约定，不是 Unity 的特殊脚本类别，也不因为文件名就自动生成。

例如业务文件中的 OnCreate 可以访问另一份分部声明中的 btnClose，因为它们最终属于同一个类，不存在跨对象访问 private 的问题。业务主文件保留继承关系和行为，生成文件声明组件字段。

```csharp
// ExampleView.cs：手写业务文件
public partial class ExampleView : UnityEngine.MonoBehaviour
{
    private void Awake() => btnClose.interactable = true;
}

// ExampleView.Bindings.g.cs：示意生成文件
public partial class ExampleView
{
    [UnityEngine.SerializeField]
    private UnityEngine.UI.Button btnClose;
}
```

以上是概念示例，不表示当前框架业务页应该把 OnCreate 全部改为 Awake。

**追问：能把生成文件放进 Editor 程序集吗？**

不能。它是运行时业务类型的一部分，必须和业务主文件处于同一程序集。生成器和 Manifest 属于 Editor；生成出的字段属于 Runtime。这两层不能混为一谈。

**源码：**`Runtime/Game/Features/Mail/UI/MailDetailPopup.cs`、`MailDetailPopup.Bindings.g.cs`、`MailItem.Bindings.g.cs`。

### 第 34 题：SerializeField、SerializeReference、SerializedObject 有什么不同？

**回答：**

SerializeField 让符合条件的非公开字段参与 Unity 序列化；按钮、图片等 UnityEngine.Object 的引用由 Unity 的对象引用机制保存。private 不妨碍 Inspector 或序列化系统处理字段，但业务外部仍不能直接访问。

SerializeReference 主要用于支持受管理对象引用的序列化场景，如需要多态和共享引用的普通 C# 对象图；这里绑定 Button / TMP_Text 不需要用它。SerializedObject / SerializedProperty 是编辑器访问序列化数据的接口，本身不是运行时存档格式。[Unity 官方序列化说明](https://docs.unity3d.com/2022.3/Documentation/Manual/script-Serialization.html)

**追问：工具保存的是组件副本还是引用？为什么声明字段后还要保存 Prefab？**

这里保存的是目标组件引用，不是复制一份按钮。字段声明只是规定“有这个槽位”；SerializedProperty.objectReferenceValue 指定槽位引用哪个对象，最后保存资产才使结果离开当前编辑器内存。

**源码：**`Editor/UI/Binding/UIBindingPipeline.cs` 的引用回写；`UIBindingGenerator.BuildSource`。

### 第 35 题：Manifest 是什么？每个字段代表什么？与 UICatalog 有何区别？

**回答：**

Manifest 是绑定事实来源。Prefab 指明被写入的资产；Script 指定根节点的业务组件类型；Entry 的 fieldName 是代码字段名，target 是目标 Component 或 GameObject，typeName 是声明类型及程序集信息。id 标识该绑定项，lastBindings 保存上次成功状态用于比较变化。

UICatalog 管理“有哪些页面以及如何打开”；UIBindingManifest 管理“某个页面脚本字段绑定哪个组件”。它们各自使用 ScriptableObject，但承担完全不同的职责。

**追问：MainHUD 的 Manifest 应叫什么？直接在 Inspector 随便填字符串是否安全？**

可命名为 MainHUDBindings，资产显示名本身不决定绑定关系。关系由 Prefab、Script 和 Entries 决定。优先通过工具选择真实组件和类型，不手工猜程序集名；TMP_Text 与 UnityEngine.UI.Text 是不同类型，不能因为都显示文字就互换。

**源码：**`Editor/UI/Binding/UIBindingManifest.cs`、`UIBindingWindow.cs`；`Runtime/Framework/UI/Configuration/UICatalog.cs`。

### 第 36 题：几十个按钮和文本怎么命名？为什么不能跟着节点名字自动改字段？

**回答：**

字段名应表达稳定业务语义，例如 btnClaimReward、txtSender、imgRewardIcon；节点名可以服务于美术布局，两者不必实时相同。当前工具可扫描常见 Graphic、Selectable、ScrollRect 并生成候选名，但仍需要人工确认，不把所有装饰节点都暴露给业务。

稳定 binding ID 与字段名分开，允许识别“同一绑定项的变化”。Prefab 中移动或重命名同一个组件时，保留引用和字段名即可；若节点改名就自动改 C# 字段，所有业务使用点都可能编译失败。

**追问：TMP 目标是 TextMeshProUGUI，为什么可以声明 TMP_Text？**

声明类型可以使用兼容的基类；工具校验目标是否可赋给声明类型。选择 TMP_Text 能让业务依赖更稳定的文本抽象。替换目标时应保留合理的声明类型，不能每次都按对象的具体类自动收窄契约。

**源码：**`Editor/UI/Binding/UIBindingCandidates.cs`、`UIBindingChanges.cs`、`UIBindingGenerator.FieldType`。

### 第 37 题：已有 SerializeField 为什么不能直接生成同名字段？现在能一键迁移吗？

**回答：**

partial 合并后仍然是一个类；业务文件和生成文件各声明一次 btnClose 会产生重复成员，序列化槽位也不是“两个文件各算一份”。当前工具识别成员冲突并阻止写入，不自动删除用户源代码。

当前 ImportExisting 导入的是带本工具 GeneratedCode 标记的已有生成字段，主要服务于另一份 Prefab / Variant 共享脚本时接入。它不是对任意手写 SerializeField 的自动迁移器。这正是目前首次接入不够方便的地方。

**追问：未来一键迁移应该怎样设计？**

先分析源声明和已有引用，展示计划；保持字段名、类型和必要属性；备份后将声明整体迁移到生成文件，等待编译，再核对各 Prefab 引用。多变量声明、条件编译、自定义属性和已有生成文件冲突必须处理。若要可靠重写任意 C#，应评估语法树分析，而不是用简单正则直接删行。这项需求已延期，当前未实现。

**源码：**`UIBindingGenerator.Validate` 的成员冲突检查；`UIBindingCandidates.ImportExisting`。

### 第 38 题：怎样保证重新生成不会覆盖业务代码？GeneratedCode 能提供什么保护？

**回答：**

生成器只输出约定的 `.Bindings.g.cs`，业务逻辑保留在主 partial 文件中。生成文件包含工具名称与业务脚本 GUID 的所有权头，字段带 GeneratedCode 标记。重写前验证归属，并拦截现有字段的删除、改名、改类型等破坏性变化。

输出按字段名稳定排序，使用完整类型名，内容相同则跳过写入，减少无意义的版本差异与重新编译。GeneratedCode 标记只是可识别的元数据，不会让编译器禁止手改，也不是安全隔离机制。

**追问：这是 Roslyn Source Generator 吗？会分析并重构业务调用处吗？**

不是。当前用文本构造生成代码，用有限的正则检查声明和已有生成字段，用反射检查已编译类型。它不会任意解析并重构业务文件，也不自动更新所有调用点。用户修改生成文件可能被检测、阻止或在再生成时替换，业务代码必须放到主文件。

**源码：**`Editor/UI/Binding/UIBindingGenerator.cs`。

### 第 39 题：生成字段以后，为什么要跨一次编译才能回写？Domain Reload 会造成什么问题？

**回答：**

把文本写成 C# 文件不会立即改变当前内存里的 Type。只有 Unity 编译并重新加载程序集后，反射和 SerializedObject 才能看到新字段。Domain Reload 还会使普通静态字段和临时对象失效，不能把待处理任务只放在 static 变量里。

当前先把任务写到 Library 下的 ScriptableSingleton，包含 Manifest 身份、配置签名、生成源码和目标集合等；导入脚本后等待编译。恢复时检查编译状态、任务输入是否改变以及字段是否真实存在，再执行回写。

**追问：其他脚本编译失败怎么办？用户在等待期间又改了配置呢？**

保留失败任务并给出错误，修复后显式重试。若配置签名、生成源码或同脚本配置集合已改变，不能拿旧计划继续写资产，需要重新生成任务。生成器不仅要会“成功一次”，还要知道什么时候必须停止。

**源码：**`Editor/UI/Binding/UIBindingJobStore.cs`、`UIBindingPipeline.cs`。

### 第 40 题：SessionState、ScriptableSingleton 和 ProjectSettings 应如何选择？

**回答：**

SessionState 是编辑器会话内的键值存储，能跨程序集重载，但 Unity 退出后清空，适合临时会话标记。它不等于跨重启永久存储。[Unity SessionState 文档](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SessionState.html)

当前工具通过带 FilePath 的 ScriptableSingleton 保存文件：任务和队列在 Library/SLG，项目启用开关在 ProjectSettings/UIBindingSettings.asset。前者是本机可恢复工作状态，后者是项目配置；是否需要进入版本控制应按团队使用策略决定。测试中的 SessionState 开关不应被描述成整个任务系统的存储机制。

**追问：有 Library 文件就一定永远恢复吗？**

不能。清理 Library、损坏文件或改变输入后不能保证沿用旧任务。真正需要协作与重建的事实是 Manifest、业务脚本、生成文件和 Prefab；临时队列不是替代它们的数据库。恢复也要重新验证输入有效性。

**源码：**`Editor/UI/Binding/UIBindingJobStore.cs`、`UIBindingQueue.cs`、`UIBindingSettings.cs`、`UIBindingAutoSync.cs`。

### 第 41 题：组件身份为何不用 Transform 路径或 GetInstanceID？

**回答：**

名字可能重复，路径会因父节点改名或移动而变化；GetInstanceID 是运行期身份，不能当作跨编辑器会话的稳定键。Manifest 使用持久化资产对象引用，成功快照还记录资产 GUID 与 local file ID 组成的目标身份，路径用于诊断展示。

写入 LoadPrefabContents 得到的对象时，工具从当前资产对象推导层级索引链及同类型组件索引，找到加载内容中的对应对象。这是当前结构的映射，不是永久保存一条名字路径供运行时查找。

**追问：删掉按钮再建一个同名按钮，会自动认为是原按钮吗？**

不会理所当然地视作同一个对象。新组件有新身份，引用丢失时应提示原目标并让开发者明确替换，避免工具根据近似名称猜错业务组件。稳定 ID 也不能让已经删除的对象自动复活。

**源码：**`Editor/UI/Binding/UIBindingChanges.cs`、`UIBindingPipeline.cs` 的 ResolveTarget。

### 第 42 题：Prefab 的引用回写具体怎么做？为什么不只用反射 FieldInfo.SetValue？

**回答：**

工具 LoadPrefabContents 得到隔离的 Prefab 内容，找到根业务组件，建立 SerializedObject，按字段名查找 SerializedProperty，给 objectReferenceValue 赋正确的加载内容组件，再 ApplyModifiedPropertiesWithoutUndo，必要时记录实例属性覆盖，最后 SaveAsPrefabAsset 并在 finally 卸载内容。

反射可以检查字段元数据，但单纯 SetValue 不完整表达资产编辑与 Prefab 保存流程。当前自动流程使用临时加载内容，不等同于用户在 Inspector 中的一次可撤销编辑；不能声称所有修改都支持 Ctrl+Z。

**追问：为什么写入时还要检查字段类型和已编译字段？**

源代码可能仍未编译，字段可能被改名，目标也可能是错误类型。生成成功、编译成功、序列化字段存在、目标可赋值和资产保存成功是不同检查点，缺一项都可能留下看似正常的空引用。

**源码：**`Editor/UI/Binding/UIBindingPipeline.cs` 的 FieldsCompiled、引用回写与 SaveAsPrefabAsset 调用。

### 第 43 题：Prefab Variant 与嵌套 Prefab 有什么难点？会不会改到基础资源？

**回答：**

Variant 从基础 Prefab 继承内容并保存覆盖；嵌套 Prefab 是一个 Prefab 中引用另一个 Prefab 实例。对外层或 Variant 的绑定操作要明确写入目标，不能为了修复一个页面而误把修改 Apply 到基础或嵌套源资产。

当前支持普通 Prefab 和 Variant 根资产，业务组件必须在所选根上且只有一个；引用目标必须属于该 Prefab 的有效对象。回写保存指定资产，对继承的业务组件记录属性覆盖，已有测试检查基础资源及嵌套源资源不被意外修改。

**追问：这是否支持任何复杂嵌套组合？**

不能用几个测试推导无限兼容。源资源改变、同类型多组件、继承关系变化和未保存编辑状态都有各自风险。当前只承诺工具约束和已验证场景；产品化需要更全面的兼容矩阵。

**源码：**`Editor/UI/Binding/UIBindingGenerator.Validate`、`UIBindingPipeline.cs`；`Tests/EditMode/UIBindingStageThreeTests.cs`。

### 第 44 题：两个 Prefab 挂同一个脚本，为什么需要按脚本分组校验？

**回答：**

一个业务类型只有一份生成字段声明，但不同 Prefab 可以把同名字段指向各自组件。因此必须将“类型字段结构”和“每份资产的引用映射”分开。

当前按业务脚本分组，同组 Manifest 的字段名和声明类型必须一致，各自 target 可以不同；每个脚本只生成一份代码。先校验整组，再写代码和各资产。它没有静默把各 Prefab 字段取并集，也不隐式把某些字段当成可空选项。

**追问：只给一个 Variant 新加字段，另一个不填，可以吗？**

按当前契约不可以。需要同步完善同组配置，或在设计上使用不同的业务类型。若未来支持 optional 字段，应显式设计空值约束及运行时处理，而不是让随机空引用成为正常行为。单份 Manifest 关闭 Auto Sync 也不代表同组手动操作时忽略它。

**源码：**`Editor/UI/Binding/UIBindingProject.cs` 的分组与 ValidateGroup；`UIBindingPipeline.GenerateAndBind`。

### 第 45 题：自动同步如何触发？为什么不会无限“导入→生成→再导入”？

**回答：**

工具监听资产导入、删除、移动和 Prefab 保存，结合依赖关系找到受影响配置；约 0.35 秒去抖，把重复变化合并到按身份去重的队列，再按脚本组处理。基础或嵌套资源变化也需要影响对应依赖者。

自身写入确实可能触发新事件，所以不能仅靠“忽略所有自己的事件”。关键是确定性输出、内容相同不写文件、引用一致不重存资产，以及当前状态检查，让下一轮检测能够收敛为无操作。

**追问：每次在编辑器里改了节点都会立刻生成吗？**

不是。编译、导入、Play、构建、失败任务、未保存的相关编辑状态都会影响处理时机；还受项目开关与 Manifest Auto Sync 控制。候选扫描不是自动暴露所有新节点，保存后自动同步也不是 IDE 打开脚本时才触发。

**源码：**`Editor/UI/Binding/UIBindingAutoSync.cs`、`UIBindingQueue.cs`、`UIBindingSettings.cs`。

### 第 46 题：如何保护未保存的 Prefab？失败重试是否等于事务回滚？

**回答：**

工具检查相关 Manifest 和 Prefab Stage 的未保存状态，暂停或拒绝会覆盖用户编辑的写入。干净的已打开 Prefab 可以通过独立加载内容完成回写，由 Unity 处理资产刷新，不需要直接操纵内部 Prefab Stage API。

失败任务保留原输入信息，重试前验证输入仍匹配。相同配置重复执行应得到相同结果，已经正确写入的资产可跳过，这是幂等恢复。

**追问：一组十个 Prefab 写到第六个失败，会自动恢复前五个吗？**

当前不是跨资产原子事务。整组预检查能提前挡住很多错误，但保存阶段仍可能部分成功。清除失败任务也不自动回滚已写文件。若要事务式迁移，需要额外的备份、写入日志和补偿机制，不能把现有“可重试”说成“完整回滚”。

**源码：**`Editor/UI/Binding/UIBindingPipeline.cs` 的 Retry、DiscardFailedJob、HasUnsavedStage；`UIBindingAutoSync.cs`。

### 第 47 题：为什么构建前还要检查绑定？直接在构建时自动修复不更方便吗？

**回答：**

构建前通过 IPreprocessBuildWithReport 执行项目级校验，检查配置分组、生成代码、已编译字段、Prefab 引用、快照及未完成任务等一致性；失败则阻止构建并给出定位信息。菜单也提供手动全量校验入口。

默认批处理模式下不自动同步生成，目的是使构建检查可预测：检查使用已提交资产，不在打包过程中突然写 C# 触发重编译。代码生成应该是构建之前的显式准备步骤。

**追问：有构建回调是不是已经有 CI？**

不是。它提供接入 CI 的验证入口；真正 CI 还需要干净检出、固定 Unity 版本、依赖恢复、测试、产物归档和失败反馈。当前已有本地批处理及构建证据，没有完整持续集成服务的落地证明。

**源码：**`Editor/UI/Binding/UIBindingProject.cs`；菜单 `Tools/SLG/Validate UI Bindings`。

### 第 48 题：这种编辑器工具应该怎样测试，而不是只测试字符串里有没有字段名？

**回答：**

分为四类：生成规则测试验证合法名、冲突、确定性与所有权；资产测试验证引用、共享脚本、Variant、嵌套资源和缺失目标；跨编译集成测试验证 Domain Reload 后续接及编译失败恢复；运行与构建回归验证页面仍可使用且失效配置能拦截交付。

阶段三还检查自动同步收敛、开关、候选确认、未保存保护。MailItem 的复用测试检查数据显示与点击不重复，说明工具接入不能只让代码能编译，还要保持原业务语义。

**追问：为什么不能把新增字段并回写都放在同一个普通测试函数里完成？**

真正编译会更换程序集和测试上下文。需要将准备、触发编译和恢复后核验组织成持久化的阶段流程，不能用一次反射模拟代替全部真实导入行为。54 项 EditMode 是整个阶段的编辑器测试总量，不是“54 项全部专测工具”。

**源码：**`Tests/EditMode/UIBindingTests.cs`、`UIBindingStageTwoTests.cs`、`UIBindingStageThreeTests.cs`、`UIBindingCompilationCheck.cs`、`UIBindingStageThreeCheck.cs`。

### 第 49 题：这项工具主要优化运行性能还是开发维护成本？

**回答：**

主要价值是减少重复声明和绑定维护，前移引用错误检测，并让生成产物可审核。运行时直接使用普通序列化字段，不增加一套逐项查找或反射注入流程；这比每次打开都遍历节点更稳定，但不能未经测量声称显著提高 FPS。

编辑器侧仍有扫描、文本生成、导入编译和资产保存成本。应该关注扫描范围、事件去抖、无变化不写入和错误定位质量。生成多少字段不是成果指标，可靠处理变化才是。

**追问：既然手动 SerializeField 也不查找，工具还有什么优势？**

运行表现可以相同，差异在接入和维护流程。优势应通过大型页面维护次数、错误发现阶段、变更审查和自动检查体现；而现有首次迁移不便也是需要承认的短板。没有统计数据就不写固定效率提升比例。

**源码：**`Editor/UI/Binding/UIBindingGenerator.cs`、`UIBindingAutoSync.cs`；`MailDetailPopup.Bindings.g.cs`。

## 五、独立 Unity 插件的可行性：问题和答案

### 第 50 题：这个工具能独立抽成插件吗？是否必须依赖当前 UI 框架？

**回答：可以，技术上已经具备独立提取的基础，但现在仍是项目内工具，不是已交付的独立插件。**

生成与绑定流程主要处理 MonoBehaviour、MonoScript、Prefab、组件及序列化字段，不要求业务类继承当前的 UIBase。生成产物也不需要运行时绑定管理器，这使它适合成为以 Editor 为主的 UPM 包。

需要区分源码逻辑上的独立性和程序集上的独立性。当前工具位于 SLG.Editor，而这个程序集仍引用 SLG.Game 和 SLG.Framework；窗口默认保存路径也含项目目录，任务路径和菜单含 SLG 命名，测试及示例依赖现有邮件资产。所以不能直接说“复制文件夹到任何项目就能用”。

**追问：能把它作为自己开发的插件写在简历里吗？**

目前可写“开发了可独立提取的 UI 组件绑定工具”或“完成项目内工具及插件化设计”。完成独立安装、示例和兼容验证后再写“开发并交付 UPM 插件”；真正发布后才写发布经历。实际设计、实现、AI 辅助和验证的分工仍需如实说明。

**源码：**`Editor/UI/Binding/`、`Editor/SLG.Editor.asmdef`、`UIBindingWindow.cs`、`Tests/EditMode/UIBindingStageThreeTests.cs`。

### 第 51 题：如果要插件化，你会怎样组织代码和依赖？

**回答：**

优先做范围清楚的 Editor-only UPM 包，用 package.json 声明版本和依赖，用专属 Editor asmdef 隔离工具实现。首版明确支持 UGUI / TMP 和已验证 Unity 版本，不一开始承诺适配所有 UI 体系。Unity 官方包规范支持 Editor、Tests、Samples~ 与 Documentation~ 等目录。[创建自定义包](https://docs.unity3d.com/2022.3/Documentation/Manual/CustomPackages.html)、[包目录约定](https://docs.unity3d.com/2022.3/Documentation/Manual/cus-layout.html)

建议的最小结构如下；这里仅为设计，没有创建这些目录：

```text
com.yourname.ui-bindings/
├── package.json
├── README.md
├── CHANGELOG.md
├── LICENSE.md
├── Editor/
│   ├── YourName.UIBindings.Editor.asmdef
│   ├── Configuration/     # Manifest、项目设置
│   ├── Generation/        # 校验、字段结构、生成器
│   ├── Pipeline/          # 任务、编译恢复、Prefab 写入
│   ├── Synchronization/   # 监听、依赖、队列
│   ├── Validation/        # 项目校验、构建检查
│   └── UI/                # 编辑窗口、候选确认
├── Tests/Editor/          # 独立测试与专用测试资产
├── Samples~/BasicView/   # 无邮件业务依赖的示例
└── Documentation~/      # 接入、限制、失败恢复、升级说明
```

没有运行时功能就不为形式创建 Runtime 层。生成出的字段仍留在使用者自己的业务程序集，不引用插件 Editor 程序集。首版可明确依赖 TMP；以后若支持可选 TMP，再单独设计适配程序集，而不是让核心中残留无法编译的 using。

**追问：包安装在 Packages 下，生成文件应该写在哪里？**

插件实现属于包，用户生成产物应写入可编辑的 Assets 业务目录，并与主 partial 类处于同一程序集。不能默认修改缓存中的第三方包源码。当前生成器也限制业务脚本位于 Assets，这一约束需要在插件文档中明确。Manifest 的保存位置应可配置，并保证属于 Editor 资产区域。

### 第 52 题：从“项目工具能跑”到“别人放心安装”，还差什么？

**回答：**

关键不是再添加几个按钮，而是建立可交付边界：独立项目安装不需要 SLG 代码；命名、路径和设置键不会冲突；用户清楚哪些修改会自动同步、哪些会被阻止；失败后能定位和恢复；升级不会误判旧生成文件为外部文件。

优先处理以下事项：

| 顺序 | 插件化工作 | 可以验收的结果 |
| --- | --- | --- |
| 1 | 独立程序集与包依赖；移除固定项目路径 | 干净项目安装后编译通过，不复制 Game / Framework |
| 2 | 明确工作范围与用户资产位置 | 普通 MonoBehaviour 示例可生成、编译、回写和运行 |
| 3 | 版本及旧产物兼容 | 原 Manifest、生成头和字段标记升级后仍可识别，不静默丢失引用 |
| 4 | 独立测试和兼容矩阵 | 在声明支持的 Unity 版本验证导入、重载、Variant、失败恢复与构建 |
| 5 | 接入说明、示例、错误提示和变更日志 | 使用者能自行完成首次接入，并理解破坏性变更处理 |
| 6 | 首次迁移体验 | 明确当前手动限制；未来再开发可预览、可恢复的手写字段迁移 |

当前工程版本为 2022.3.62f3c1，已有验证只支持对这套环境作具体陈述，不能推断 Unity 6、其他 2022.3 补丁或 macOS 都已通过。Package 名称、命名空间和工具标记改名时，必须考虑旧 Manifest 的脚本 GUID 以及生成文件所有权识别，不能只全局替换 SLG。

**追问：一定要先做自动迁移才能发布 0.1 吗？**

不一定。可以发布明确面向新页面或手动接入的实验版，写清已有字段需要迁移的限制。但若目标是面向成熟项目的通用插件，这会是关键使用障碍。用户已经决定延期迁移需求，因此当前只记录优先级，不擅自实现。

## 六、源码阅读路线：按一条流程串起来

不要从所有 Manager 逐个背起，先准备四条能在面试中画出来的调用链。

### 路线 A：页面注册与打开

`GameLauncher.Awake → UICatalog → UIRegistry.Initialize → UIDefinition → UIManager.OpenUIAsync / OpenResolved → UIBase.Open`

阅读时回答：定义来自哪里、何时校验、资源何时加载、什么时候有实例、定义何时注入、哪一个回调第一次访问业务参数。重点留意 Instantiate 与 OnCreate 的先后关系。

### 路线 B：关闭、重开与会话切换

`UIBase.Close → OnClosing → 动画 / transition 检查 → OnClosed → 管理器缓存或释放`

再对照 `GameLauncher.SwitchSession → UIManager.ResetSession → 请求 generation 校验`。手推三种情况：关闭动画中重开；OnClosed 中同步重开；旧请求在新会话建立后才完成。能解释为什么不会被旧流程覆盖，才算读懂生命周期。

### 路线 C：一封邮件变化到整个界面更新

`MailDataManager.MarkMailRead → MailChange / 未读通知 → MailPanel.dirtyIds → LateUpdate → 可见 Item.Bind`

并行阅读 `MailRedPointBinding → RedPointManager → RedPointView`。分别找出业务事实来源、展示索引、稳定 ID、事件所有者与池化清理位置。

### 路线 D：组件绑定工具

`UIBindingWindow / Candidates → Manifest → Generator.Validate / BuildSource → Pipeline → JobStore → 编译重载 → SerializedObject → SaveAsPrefabAsset`

然后补读 `AutoSync → Queue → Project.ValidateGroup / ValidateAll`。重点回答“生成产物为什么必须等待编译”“输入变化如何使旧任务失效”“共享脚本为什么必须一起校验”。

### 建议优先精读的文件

| 文件 | 必须能独立解释的内容 |
| --- | --- |
| `Runtime/Framework/UI/Base/UIBase.cs` | 六个生命周期钩子、状态、动画版本、重入与 Dispose |
| `Runtime/Framework/UI/Core/UIManager.cs` | 三种身份、pending 合并、共享取消、generation、缓存与导航 |
| `Runtime/Game/Features/Mail/UI/MailPanel.cs` | 可见区间、dirtyIds、锚点、pool、订阅和取消源 |
| `Editor/UI/Binding/UIBindingGenerator.cs` | 输入约束、类型与成员检查、确定性输出、生成文件归属 |
| `Editor/UI/Binding/UIBindingPipeline.cs` | 跨编译任务、输入签名、回写、失败、重试与非事务边界 |
| `Editor/UI/Binding/UIBindingAutoSync.cs` | 触发、去抖、依赖、暂停条件与同步收敛 |
| `Editor/UI/Binding/UIBindingProject.cs` | 同脚本契约、全量检查、构建阻断 |

## 七、面试演示建议与自测清单

以下是后续自行准备的演示流程，不代表本轮已执行或当前工作树已重新验收。先处理 MainHUD 的未完成接入，再运行测试；不要用带已知不一致配置的状态声称工具全量检查通过。

### 运行时演示：约五分钟

1. 打开邮件，切换数据规模，展示活动 Item 与数据总量的区别。
2. 滚动到中间，头部插入或删除邮件，解释锚点保持；修改单封状态，解释增量绑定。
3. 注入加载延迟，重复点击、返回取消；切换模拟会话，观察旧请求不污染新状态。
4. 连续开关页面，观察实例、池与监听数量。再注入一次失败，说明恢复与重试路径。
5. 用日志说明历史测试与 Android 构建情况，主动区分尚未完成的真机验证。

### 工具演示：约五分钟

1. 从已验证的 MailDetailPopup / MailItem 说明 Manifest、业务 partial 文件和生成字段之间的对应。
2. 在隔离的示例资产中新增一个绑定，展示生成、编译、引用回写三个阶段，而不仅是代码文件出现。
3. 保存后重命名或移动原目标节点，说明稳定引用与字段名不需要一起变化。
4. 删除目标组件或制造字段契约冲突，展示错误能够阻止危险写入，而不是猜测目标。
5. 查看测试或演示共享脚本、Variant、编译失败恢复；最后执行全量校验。不要在正式业务资产中随意制造故障。

### 复习完成标准

- 能不用术语堆叠，用一封邮件的流程讲清分层、生命周期、异步和数据流。
- 能手写可见区间公式，指出哪些操作仍是 O(N)。
- 能区分取消等待与取消加载、释放实例与释放资源、类型身份与资产身份。
- 能解释 partial 只有一个运行时类型，以及生成字段与序列化引用的区别。
- 能解释为什么不能同时在业务文件和生成文件声明同名字段。
- 能解释 Domain Reload 后任务如何恢复，为什么失败重试不等于全量回滚。
- 能解释自动同步如何收敛，为什么批处理构建默认不自动生成代码。
- 能说出当前项目至少三项真实限制，并提出带验收标准的改进方案。
- 能将实际个人贡献、AI 辅助部分和已经执行的验证分别说明。

## 八、资料与使用说明

项目实现以源码为准；验证情况以对应日期的报告和原始日志为准。面试中的“我实现了”仅用于已实现并能解释的内容；“我计划”用于本文明确标注的扩展方案。

- 项目结构与工具约束：`Docs/Architecture/ProjectStructure.md`。
- 阶段验收与构建记录：`Docs/Testing/DevelopmentReport.md`、`Logs/UIBinding-Stage3/`。
- 本文更新的是项目根目录这份手册，`Docs/Interview/Unity_Project_Interview_QA.md` 的历史副本没有同步修改，不应将其旧生命周期描述作为当前实现依据。
- 官方机制参考已在对应题目附近附链接；源码中的具体行为优先于泛化的框架设计建议。
