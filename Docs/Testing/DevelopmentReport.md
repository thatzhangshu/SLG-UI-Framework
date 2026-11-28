# 本轮开发与验收

## UI 组件绑定阶段三（2026-11-14）

- 新增自动同步队列与项目开关。Prefab 保存、配置/脚本导入及依赖变化触发检查，重复通知合并；队列和失败任务分别保存在 Library，编译/重载后继续。运行及构建期间不写入；未保存的配置或 Prefab Stage 延后处理。内容一致不保存，错误只记录并等待修改/重试，避免循环生成。BatchMode 默认保持只读，由集成检查显式开启自动流程。
- 新增候选组件扫描窗口，包含未激活节点中的常用 UGUI 组件。扫描不写文件，开发者勾选并确认字段名后保存配置；可从另一个同脚本 Prefab/Variant 的已有生成字段导入引用，不接管手写成员。
- 支持普通 Prefab 中的嵌套组件引用和 Variant 自身引用覆盖。写回仅保存 Manifest 指定资产，不 Apply 到基础资源、不 Unpack；每份配置仍负责根节点上的业务组件。已保存且打开的 Prefab Stage 通过 Unity 正常导入机制刷新，保留未保存编辑。
- 同一业务脚本共用一套严格一致的字段声明，各 Prefab 单独保存目标映射；禁止重复 Prefab/脚本配置和不一致字段集合。生成文件按字段名稳定排序，一次编译后处理整组引用。正式 MailItem/MailDetailPopup 生成文件只调整字段顺序，业务主文件未在本阶段改动。
- 新增 `Tools/SLG/Validate UI Bindings` 和 `IPreprocessBuildWithReport`，检查配置归属、未保存修改、缺失/错误目标、字段冲突、过期生成文件/引用/快照、待处理任务及没有 Manifest 的生成绑定根组件 Prefab。构建不自动修复项目。
- EditMode **54/54**、PlayMode **29/29** 通过。阶段三新增 14 项编辑器测试，覆盖多 Prefab 独立引用与冲突、Variant 基础资源不变、嵌套资源不变、候选确认、构建拦截、自动同步收敛、开关、错误修复、打开/未保存 Prefab 与未保存配置保护；原有邮件点击、池化、虚拟列表与生命周期回归保持通过。
- 真实跨编译集成检查通过：使用独立临时脚本和两个 Prefab，主动引入编译错误，确认任务保留且 Prefab 不变；修复后拒绝被修改过的配置，重试原任务完成两份绑定。随后增加第二个字段，由自动队列跨编译/重载完成整组绑定，重复执行无写入。临时资源已清理，旧 `UIBindingCompilationCheck` 命令入口转发到此隔离检查。日志内 CS1029 是主动注入的预期错误。
- 证据位于 `Logs/UIBinding-Stage3/`：`editmode.xml`、`playmode.xml`、`recovery-check.txt` 及对应日志；阶段前备份为 `before.zip`、`font.before`、`settings.before`。使用流程和边界见 `Docs/Architecture/ProjectStructure.md`。
- Android Development APK 实际构建成功，ARM64 / IL2CPP，0 错误；日志确认新构建回调执行并通过 2 份 Manifest 校验。APK 为 `Builds/Android/SLG-UI-Demo.apk`，实际大小 44,252,370 字节，已确认包含 arm64-v8a 的 libunity.so 和 libil2cpp.so。SHA-256：`0B01DBC5D8444E0432C524C0973F6C65E8335F2DFA89BE7EE0D6B0E45E1C7676`。构建总产物统计包含符号等内容，不等于 APK 文件大小；尚未进行真机验收。
- 测试/构建产生的字体、URP、Burst 和 EditorSettings 自动改写已恢复至本阶段前状态，保留用户原有字体改动。MailItem、MailPanel、MailDetailPopup 的 Prefab 文件与阶段前备份一致；临时测试资源清理完毕，`git diff --check` 通过。
- 字段删除、改名、类型改变仍需人工迁移，不自动改写业务逻辑；多 Prefab 保存不是跨文件事务，发生保存失败时保留已完成部分，通过幂等重试继续。A1/A2 框架阶段保持不变，A3 之后未开始。

## UI 组件绑定阶段二（2026-11-14）

- 为绑定条目增加稳定 ID，并保存成功绑定快照（字段、类型、目标 GUID/local fileID、展示路径）。节点改名、移动和节点同名不会改变业务字段。预览区报告新增、替换、改名/移动；字段删除、字段改名和类型改变仍明确阻止覆盖，需人工迁移业务引用和序列化数据。
- 替换组件时保留原声明类型，组件删除后不按名字猜测替代目标。修复 Unity 已销毁对象仍保留托管引用时的 MissingReferenceException，改为带字段名和原位置的缺失提示。补充重复绑定 ID、继承成员冲突和不兼容类型校验。
- 编译后的绑定任务改为持久化到本机 `Library/SLG/UIBindingJob.asset`。失败保留任务；窗口增加“重试失败任务”和“清除失败任务（保留代码和 Prefab）”。重试校验原配置签名和生成文件，防止旧任务覆盖已经变更的配置。代码实现支持编辑器重启继续；本轮真实集成验收覆盖编译失败、修复、脚本重载和重试，没有单独运行失败任务跨编辑器进程重启验收。
- `MailItem` 接入 partial + `MailItem.Bindings.g.cs`，迁移 6 个原序列化字段，保留字段名、类型、主脚本 GUID、Prefab 引用与原点击/池化逻辑。新增 `MailItemBindings.asset`。已有 `MailDetailPopupBindings.asset` 从 Runtime/Manifests 移回 Editor/UI/Binding/Manifests，保留原资产 GUID 和内容后补充 ID/快照。
- EditMode **40/40**、PlayMode **29/29** 通过，0 失败。新增编辑器测试覆盖节点改名/移动/同名、删除组件后显式替换、字段破坏性变更保护、ID 重复/序列化稳定性和声明类型保留。新增运行测试连续复用同一个 MailItem 20 次，验证数据显示、标记刷新、旧回调清理和无重复点击。
- 独立真实编译恢复检查通过：故意引入临时编译错误，确认失败任务保留且 Prefab 未改；修复错误触发脚本重载，拒绝变更过的配置，再重试原配置成功绑定新字段；二次执行不改文件，业务代码保持一致，临时字段/脚本/Prefab 已清理。恢复测试日志里的 CS1029 为该验收主动注入的错误。
- 证据：`Logs/UIBinding-Stage2/editmode.xml`、`playmode.xml`、`recovery-check.txt` 和相应日志。阶段前备份在同目录 `before.zip`、`font.before`、`settings.before`。本次没有重新构建 APK 或进行 Android 真机验收。
- 阶段三尚未开发：Prefab 保存时自动同步、嵌套 Prefab/Variant、同脚本多 Prefab 管理、构建前绑定校验。A1/A2 框架进度保持不变，A3 以后继续暂缓。

## UI 组件绑定阶段一（2026-11-13）

- 已提供 `Tools/SLG/UI Binding` 编辑器窗口、Editor 专用绑定配置、生成器和编译后引用填写流程。支持普通 Prefab 根节点上的业务类，通过选择节点/组件及字段类型，手动执行“生成并绑定”。
- 邮件详情页的 8 个原有组件字段已迁移到 `MailDetailPopup.Bindings.g.cs`，原类改为 partial。字段名称、类型和主脚本 GUID 保留，业务回调继续在原文件维护。示例配置为 `Scripts/Editor/UI/Binding/Manifests/MailDetailPopupBindings.asset`。
- 生成内容和引用都相同时跳过写入。已有非工具生成文件禁止覆盖，重复/非法字段名、业务成员冲突、无效目标和类型会在写入前报错。阶段一对删除、改名和改变字段类型停止覆盖并提示迁移要求。
- EditMode **31/31** 通过，含 10 项绑定工具检查，覆盖幂等生成、现有引用正确性、缺失引用修复、非法配置拒绝及业务文件保护。PlayMode **28/28** 通过，新增邮件详情实际按钮回归，验证标题、领取奖励和关闭行为。
- 独立编译集成检查通过。临时新增字段经过真实编译与脚本重载后自动绑定成功，再次生成没有文件改动，业务源码完全一致。临时字段、Prefab 和配置已清理。结果位于 `Logs/UIBinding-Stage1/compilation-check.txt`，测试 XML 位于同目录的 `editmode.xml` 与 `playmode.xml`。
- 此次验证覆盖编辑器流程和现有运行行为，未重新构建 Android 安装包。阶段二、阶段三待用户确认后继续。使用步骤见 `Docs/Architecture/ProjectStructure.md` 的“UI 组件绑定工具：阶段一”。

## 阶段进度记录（2026-11-13）

- A1 已完成统一 UI Catalog、只读运行时定义、Key 打开入口及编辑器校验。历史验收为 EditMode 21/21、PlayMode 24/24，通过 Android ARM64 / IL2CPP 开发包构建。
- A2 已完成页面生命周期拆分，业务回调为 OnCreate、OnEnter、OnRefresh、OnClosing、OnClosed、OnDispose。框架负责状态、动画和缓存，关闭中重开会进入新一轮生命周期。
- A2 已迁移现有 9 个正式页面，覆盖单例刷新、缓存重开、关闭回调中重开、无效参数主动关闭，以及邮件旧详情请求迟到。历史验收为 EditMode 21/21、PlayMode 27/27，结果位于 Logs/A2-20261103/editmode.xml 和 playmode-final.xml。A2 尚未重新构建 Android 安装包。
- 按用户安排，A3 及后续阶段暂缓，后续明确启动时继续开发。
- 当前转入 UI 组件自动绑定与代码生成的需求设计。关注 Prefab 组件引用自动同步、稳定命名、生成文件与业务代码隔离，以及删除/改名/类型变化时的兼容规则。本次仅记录进度和制定方案。

## A1 统一 UI Catalog（2026-11-02）

- 主目录 `Assets/_Project/Data/UI/UICatalog.asset` 含 9 个正式页面；RewardPopup 放入独立 DevelopmentUICatalog。GameLauncher 绑定主目录，删除硬编码 GameUIRegistration。
- Framework 新增 UICatalog/UICatalogEntry/策略枚举，UIDefinition 改为不可变定义，UIRegistry 整体校验后原子替换。初始化失败不会清空旧快照，启动器在失败时中止启动。
- UIManager 仅公开 Key 打开入口；支持 DirectPrefab 与 Resources 两种互斥来源。UIBase 通过定义读取类型、层级、单/多实例、缓存、遮罩与返回策略。移除 Prefab 上重复策略字段和页面之间的资源引用，保留布局/动画/Item 引用。
- Editor 提供 Catalog Inspector、全目录校验菜单，现有 DemoBuild 在构建前执行同一校验。覆盖重复 Key/资源、互斥来源、资源缺失、错误根组件和策略组合；实际场景层级与请求组件类型在实例创建前检查。
- **EditMode 21/21、PlayMode 24/24 通过，0 失败、0 跳过**。结果和日志：`Logs/A1-20261102/editmode.xml`、`editmode.log`、`playmode.xml`、`playmode.log`。
- 新增运行测试覆盖 DirectPrefab 的同步/异步复用、未知 Key/错误组件不创建实例、Back=Block、DestroyOnClose、缺失层级。原有 20 项行为/结构/视觉回归继续通过；本机 1,000 / 10,000 条邮件仍为 9 个活动 Item。
- 邮件页和确认框渲染截图重新生成于 `Logs/UIReview/` 并已目视检查。此次没有修改界面布局，也没有移动业务资源或接入 Addressables。
- Android Development APK：**ARM64 / IL2CPP 构建成功，0 错误**；构建前 2 个 Catalog 校验通过。日志 `Logs/A1-20261102/android.log`，安装包 `Builds/Android/SLG-UI-Demo.apk`，实际文件大小 43,974,621 字节；已确认包含 arm64-v8a 的 libunity.so 与 libil2cpp.so。
- APK SHA-256：`47BFB5CCC536E15082677CAE61E88C31882927E6BCA185735D9D9AEB81689FAE`。尚未进行 Android 真机安装、触控与性能验收。
- Unity 自动改写的 11 个字体/渲染/Burst 文件已从本轮开发前的 `Logs/A1-20261102/baseline.zip` 恢复，保留原有字体改动；未覆盖用户已有 IDE 配置和面试资料。代码/场景/资产改动通过 `git diff --check`。

截至 A1 的阶段边界为保留异步共享请求/取消语义、实例缓存数量上限及会话重置逻辑。生命周期拆分已在 A2 完成，资源句柄和完整导航规则仍属于后续阶段。

## 结构迁移验收（2026-10-12）

目录、命名空间和程序集迁移已完成 Unity 实际导入与编译验证。结构约定见 [ProjectStructure](../Architecture/ProjectStructure.md)。

- PlayMode：**20/20 通过，0 失败、0 跳过**；结果为 `Logs/restructure-tests.xml`，日志为 `Logs/restructure-tests.log`。
- 新增检查覆盖 Framework 不反向依赖 Game/Editor、通用 UI 注册表、独立红点根节点、项目 Prefab 无 Missing Script、Resources 路径有效，以及 Main 场景的 GameUIService 与对话框引用。
- 原有生命周期、异步取消/失败重试、导航、会话切换、虚拟列表和持续开关回归继续通过。当前测试视口下 1,000 / 10,000 条邮件均为 9 个活动 Item，全量池化基线为 1,000 个。
- 实际渲染截图重新生成于 `Logs/UIReview/`，邮件页与确认框已目视检查；未新增运行时装饰 UI 生成逻辑。
- Android Development APK：**ARM64 / IL2CPP，构建成功，0 错误**。输出 `Builds/Android/SLG-UI-Demo.apk`，43,887,879 字节；已检查 `lib/arm64-v8a/libunity.so` 和 `libil2cpp.so`。日志为 `Logs/restructure-android-build.log`。
- APK SHA-256：`94647637914F88E392BA015D8073333F635BCF981B993FB69255A9F1D46DB80F`。
- 资产检查：实际资源 GUID 保留，270 处场景/Prefab 脚本引用可解析；删除的 16 个旧目录 `.meta` 均属于已搬空目录，不是功能资产。构建自动改写的 10 个字体/渲染/Burst 设置文件已按本次验证前备份恢复，避免覆盖更早的用户改动。

本次未安装到 Android 真机，也未做真机性能或触控验收；构建通过不等于真机通过。下文保留前一轮功能实现说明及历史验收记录。

## 范围与依赖顺序

本轮实现顺序：生命周期/实例所有权 → 异步打开与会话边界 → 邮件虚拟列表 → Prefab 原型样式 → 自动化与构建。外观在行为接口稳定后交叉推进，没有把装饰元素生成逻辑加入运行时。

### 方向一：可靠的 UI 与异步边界

- UIBase 明确 Closed / Opening / Opened / Closing / Disposed；新操作中断旧动画，销毁幂等。
- UIManager 分开管理 Prefab 身份与实例身份，支持同步多实例独立关闭、单实例复用、Panel 返回、嵌套 Popup 输入恢复；缓存上限默认 12。
- 异步结果区分 Success / Cancelled / Failed。同类型、同 key 的并发打开共享一次意图，最新参数生效；任何参与方取消会取消这次共享意图。这不是每个调用者独立取消的通用请求库。
- Resources.LoadAsync 本身不能中止底层加载，取消的含义是解除等待、忽略迟到结果、不再创建 UI；没有引入 Addressables 句柄或伪造资源卸载能力。
- 邮件页关闭开始即取消它发起的详情加载，不等待关闭动画结束；打开失败可再次点击重试。
- A/B 是本地模拟会话，切换时销毁 UI、取消请求并重建邮件/事件/红点，不包含真实登录、网络或持久化。

### 方向二：邮件虚拟列表与增量更新

- 固定行高 104、间距 8、上下缓冲各 2；活动 Item 随可视范围增长，不随总数据增长。
- 稳定邮件 ID、字典查询、O(1) 未读计数、单条变更通知；一帧合并 UI 刷新。
- 单条已读只重绑可见目标，屏幕外更新不重绑；批量插入/删除保留顶部邮件 ID 与像素偏移。
- Item 池有闲置上限，可切换全量池化基线进行对比；释放 UI 清理引用和订阅。
- 仅邮件实现虚拟化。武将、活动为小规模展示列表；聊天仍是普通动态列表，未宣称支持海量或可变高度虚拟化。

### 方向三：可复现的验证与交付

- PlayMode 测试覆盖竞态、迟到请求、失败重试、重复请求、多实例、导航/遮罩、单条增量、锚点、空列表、200 次释放和 20 次会话切换。
- 工程诊断以独立 Prefab 放置在 System 层，默认收起，仅 Editor / Development Build 启用。
- 诊断入口支持 100/1,000/10,000 条、全量/虚拟、A/B、批量更新、1.5 秒延迟、下次失败、200 次开关和 10 秒采样。
- 采样导出到 Application.persistentDataPath，记录设备、分辨率、帧耗时 P50/P95、整个应用的 GC 分配与托管内存；这些不是邮件组件独占的耗时/分配。
- Unity Profiler 可查 `SLG.Mail.Refresh`。对象/监听计数稳定不能替代 Memory Profiler 的完整泄漏检查。

## 界面维护

- 场景：`Assets/_Project/Scenes/Main/Demo_Main.unity`。
- 邮件主页面与详情：`Assets/_Project/Resources/UI/Features/Mail/Views/MailPanel.prefab`、`Assets/_Project/Resources/UI/Features/Mail/Views/MailDetailPopup.prefab`。
- Item、HUD、确认框、武将、聊天和活动：`Assets/_Project/Prefabs/UI/`；诊断和演示：`Assets/_Project/Prefabs/Development/`。
- 字号、配色、按钮大小、间距、文案与节点引用均在 Prefab 序列化。运行时只绑定状态、回收业务 Item、计算虚拟行位置和调整安全区，不生成装饰节点。
- 改邮件行高时同步调整 MailPanel 的 rowHeight 和 MailItem 的排版；Content 不使用 LayoutGroup/ContentSizeFitter，以免和虚拟定位互相争夺布局。
- 当前是深蓝灰底、暖白文字、琥珀主按钮和红色危险操作的横屏原型，不包含美术地图/立绘。

## 如何复现

1. 用 Unity 2022.3.62f3c1 打开 Demo_Main，运行，从 HUD 进入邮件 → 详情 → 领取/删除 → 返回；聊天发送消息，武将进入详情，活动查看任务。
2. 展开右上角“工程诊断”，切换规模；在 1,000 条时比较全量/虚拟，在 10,000 条时使用虚拟模式滚动。
3. 启用加载延迟，打开邮件，立即点击“取消加载”或按返回键；确认没有迟到弹出。启用“下次失败”后打开，再次打开验证重试。
4. 在打开状态切换 A/B，核对旧账号数据与页面消失；执行“开关 200 次”查看日志中的监听数。
5. Test Runner → PlayMode → Run All。命令行：`Unity.exe -batchmode -projectPath <项目绝对路径> -runTests -testPlatform PlayMode -testResults <结果.xml> -logFile <日志>`。截图测试需要图形设备，不要加 `-nographics`。
6. 菜单 `Tools/SLG/Build Android Development APK`，或命令行 `-batchmode -quit -buildTarget Android -executeMethod SLG.Editor.Build.DemoBuild.Android`。使用 IL2CPP / ARM64 / 横屏，输出 `Builds/Android/SLG-UI-Demo.apk`。这是开发调试包，不是商店发行配置。

## 验收证据与待办

以下为目录重构之前的功能开发验收记录；路径与命令已更新到当前结构。2026-10-11 本机 PlayMode 回归：**15/15 通过，0 失败**。其中连续释放 200 次、A/B 切换 20 次、关闭开始即取消详情请求、返回恢复与缓存上限均有自动化断言。

本机测试视口下的活动 Item 计数：

| 模式 | 邮件条数 | 活动 Item |
| --- | ---: | ---: |
| 虚拟列表 | 1,000 | 9 |
| 全量池化基线 | 1,000 | 1,000 |
| 虚拟列表 | 10,000 | 9 |

计数随视口尺寸改变。CSV 的 ElapsedMs 包含帧调度，且两条路径分别为打开与切换模式，不是等条件的 CPU 微基准；不要将二者相除作为性能倍数。BindCount 为当前面板累计绑定次数，不是当次新增次数。

测试 XML：`Logs/playmode-results.xml`；实际渲染截图与列表计数对比：`Logs/UIReview/`。Logs/Builds 是本机产物，不要求提交版本库。

当前没有连接 Android 真机。APK 构建、设备安装启动、触屏返回/安全区、热机滚动帧耗时和真机内存必须分别验收，不能把 Editor 截图或计数当作真机通过。

本机 Android 构建已成功，0 错误。最终 APK 大小 43,719,155 字节（约 41.7 MiB），已检查包含 `lib/arm64-v8a/libil2cpp.so` 与 Unity 原生库。构建报告为 `Logs/UIReview/build-Android.txt`，日志为 `Logs/android-arm64-build.log`。尚未安装或在设备启动。

SHA-256：`EE7CAE81863255E4DF6E1C91DEBC2D4BC498A7B1598D6A702312FA79CEEA4C8F`。

构建触发的 TMP 示例字体清理和 URP Shader 预筛选缓存序列化已还原，不将它们混入功能改动。业务字体仍沿用项目既有 NotoSansCJK 字体资源。

后续设备验收：固定设备/分辨率/质量/帧率，预热相同数据，分别记录静止与持续滚动各 10 秒；重复运行报告中注明 Development Build 与日志开销，采样前后保留 Memory Profiler 快照，检查托管引用、Unity 原生对象和纹理/字体占用。
