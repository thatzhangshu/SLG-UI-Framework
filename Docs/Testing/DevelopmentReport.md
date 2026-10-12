# 本轮开发与验收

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
