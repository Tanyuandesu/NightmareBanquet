# 《他人即地狱》Phase 6：校舍 V1 全系统收尾、性能与 Windows Build 验收

> **执行顺序修订（2026-11-19）：本任务已暂缓。用户明确要求先完成 Phase 5.3 的真实投射阴影、2D 角色地面阴影、URP 实时灯光和软阴影。请先执行 `docs/haunted-school-phase5-3-real-time-shadows.md` 并完成 Unity 实机验收，之后才回到 Phase 6。不得跳过 Phase 5.3。**

> 建议执行：**ChatGPT Work / GPT-6.1 Sol High（高）**。
>
> 唯一工作分支：`feat/procedural-haunted-school-v1`，GitHub `Tanyuandesu/TaninSokuJigoku`；开始前读取分支最新 HEAD 和 `AGENTS.md`。
>
> Phase 5.2 视觉选择已获用户确认：用户说“D 的光影效果合适”。目前程序实际只有四个选项（Baseline/A/B/C），**第四个按钮为 `C Dramatic`**；已经在 `HellSchoolLighting.cs` 将默认改为 `HellSchoolLightingProfile.C`，提交 `1e2c8155cf8acb6506dded58e2c4277b38f682c6`。这里的 `Lighting C Dramatic` 与校舍比例的 `Proportion C` 是两个独立设置。
>
> **直接解决实际问题并提交代码；不得只交方案，不 merge main；不得开辟任何新环境大阶段。** 在实机验证完成之前，不要自行宣称 V1 全部通过，更不能擅自合并主分支。

## 0. 最终设计冻结条件

保持用户认可的 **C Dramatic 光影张力** 为正式非训练游戏的默认视觉基线：
- 以现有 RGB 光场、墙体遮光、地板光池、转角暗部和 2D 角色同步受光为基础。只有真实性能/可读性问题可以调局部，不得偷偷把亮度改回 Baseline，或用整体增亮来掩盖优化失败。
- 仍保留 F3 `Baseline/A Gentle/B Spatial/C Dramatic` 四档调试功能，让用户可以同 Seed 原位对照。Shader/资源不支持时优先安全回退 Baseline 并记录可定位告警，而非红屏或悄悄失效。
- **Proportion C**（建筑 1.50、角色 .96、玩家眼高 .70）保持默认，Original/A 的既有调试能力保留。
- 继续保留 Phase 4.1 有序布置、Phase 5 静态制度异常在正式 Run 默认启用、Phase 5.1 稀有动态 E1/E2（动态 OFF 独立开关）。不调整它们的内容密度，不新增怪物剪影、跳吓、严重频闪。
- 不添加新关卡、敌人、房间模板、完整家具碰撞或校规正史。现有“room assets”提交不覆盖、不回退。背景是舞台，FPS 战斗仍为主角。

## 1. 完成后应该是什么状态

正式 Windows Run 从开场、生成地图、遭遇战斗到重开及退出/返回标题都没有阻断性错误；用户不需开 Debug 就能看到所选光影；各类像素角色、武器及敌弹可辨识；大地图能运行；资源不会随局数累积；可以交付正式 Windows Build 候选供用户自己最终游玩。

**特别注意：Work 的 Mono 相容宿主 != Unity 原生 Editor、GameView、Windows Player。** 如果没有原生 Unity 能力，只做有证据的静态/宿主验证，补齐用户可运行的原生自动化检查入口，将其列为阻断项，不冒充已通过。

## 2. 高优先级：新照明事故的防复发

用户已在 Unity 6 `6000.0.61f1`、URP `17.0.4`、D3D11 上遇到 96 条 Console 错误、整图红紫色 Shader 错误材质以及约 100 MB Editor.log。

已经确认并修复的两个根因：
1. 共用 `Assets/Resources/HellSchoolLighting.hlsl` 里的 HLSL 保留字变量 `sample` 和 `point`，分别由 `40458182`、`402d47c` 修复。
2. `HellSchoolActorLighting.cs` 在 `MonoBehaviour` 字段初始化中 `new MaterialPropertyBlock()`，导致 `UnityException: CreateImpl`，进而 `LateUpdate` `ArgumentNullException` 每帧雪崩（日志里十几万条重复）；已由 `2310253` 改为在 `Awake()` 初始化。

Phase 6 必须将这类事故纳入回归防线：
- Unity 导入/Shader 预编译 `HellSchoolArchitectureLighting`、`HellSchoolPropsLighting`、`HellSchoolDynamic`，在 Windows D3D11 URP 路径验证。检查 HLSL 共用 include 的保留字、纹理绑定/渲染队列，并在平台不支持时明确回退。
- 任一新 MonoBehaviour 的 native Unity 对象实例化，只能在 Awake/Start 等合规生命周期；不允许构造器/字段初始化。
- 添加 Editor 诊断菜单或 EditMode 自动检查：报错立即失败；在正式场景实测 C 默认光照，扫描 Console 的 Shader error/ArgumentNullException/NullReferenceException，不允许错误刷屏。不要以简单地关闭日志输出掩盖异常。
- 如影响正式 Build，应检查 Shader Stripping/Resources 引用确保照明 Shader、HLSL include 在 Player 正确存在；不能只在 Editor 正常。
- 对已有解决方法作**回归检查**，不是再次无意义地改名/重写光场。

## 3. 光照与战斗视觉的真实验收

按 `640x360` 目标画面（也可以同时测试用户常用 GameView 分辨率）实际检查：
- 正常 C 模式下：头顶灯是否对应地面/墙面连续光池，沿走廊移动是否有层次，转角阴影不会呈现穿墙亮块/闪跳/奇怪接缝；
- E1 灯管变暗时灯体、墙地顶与 2D 敌人响应同源；E2 阴影贴墙而不是屏幕 UI；关闭 Dynamic 后基础 C 光照必须保留；
- PixelLab 学生 8 向 + 独立武器（包括近战拳头、书本、红笔/扩音器等）、回退 Shooter/Rusher、Boss 的受光正常。武器 Overlay 与角色主体不能一亮一暗，透明像素边缘不能产生脏边；
- 蓝弹、黄延时弹、Boss 魔炮/紫弹、红近战弧、头部判定提示、受击反馈均需保持识别；不可把弹幕与环境亮斑混淆。
- 黑板、门牌、公告牌内容在 C 模式下仍可读；校规/房号异常不应被灯池压成一片黑。
- 特别审查 `HellSchoolActorLighting` 的 MaterialPropertyBlock 与原人物着色/受伤 tint 的协作：`LateUpdate` 不得持久覆盖其他组件设置、不能错误清空额外 PropertyBlock 内容、Disable 后颜色复原、无每帧分配。**若发现真实错误，做局部修复并保留视觉效果。**

## 4. 随机性、生命周期和系统隔离

沿用 30 个固定 Seed（36/50/72 各 10）+ 训练图，Original/A/C 比例和四个 Lighting Profiles 交叉抽样；C Dramatic 为正式重点：
- 不改变 XZ 拓扑、`HellMapGenerator`、`HellRuntimeNavigation`、`HellRunDirector`、玩家/敌人的位置、碰撞、LOS、攻击/闪避/伤害或 Boss 行为。把视觉层开关前后地图指纹与敌方生成序列做对比；
- 连续至少 20 次正式 Run/Restart 同 Seed/新 Seed/返回标题/Training，再重开；确认资源释放，Scene 中不会留下旧 Chunk、Overlay、灯光 Texture、Prop Mesh、临时 Material/Renderer、可碰撞错误实体；
- F3 UI：Proportion、SCHOOL INFO Normal/Anomalous、Dynamic LOW/OFF、Lighting Baseline/A/B/C、Decor Ordered/Legacy/Off 与 F7-F10/M/ESC、R/T 组合正常；照明切档原位生效，不重置 HP/敌群/Seed；
- 存在异常与照明失效的安全兜底，不得黑屏/红屏/标题进不了正式 Run；
- Scene Preview/Gallery/Lighting Lab 对正式运行无全局 Shader 残留；Editor 离开 PlayMode 再进入应恢复 C 默认且每一轮可控。

## 5. 性能优化：只优化有证据的瓶颈

必须有真正的 Unity Profiler 或 Windows Player 实测（若工具环境没有 Unity，写清尚缺），在同一台机器、同 Seed、同相机、同分辨率/质量/刷新设置下比较：
- 地图尺寸 36/50/72；每档 Baseline 与 C，选用正常/稀有动态 E1/E2 对照；
- 4 敌/10 敌/20 敌（F3 上限已可调；若某模式不适用则说明），普通战斗、Boss 弹幕压力、重开周期；
- 指标：平均 FPS、1% low、CPU/GPU frame time（ms）、主线程、GC Alloc/frame、Mesh/Renderer、SetPass/DrawCalls、Texture/Material 占用、地图构建峰值/均值与内存峰值；
- 不允许只引用 `Tools/SchoolLighting` 的 Mono CPU 构建毫秒来推断 FPS。所有声称的帧率必须来自真实运行。
- 初始目标：`640x360` 正式 Windows Build 典型场景达到可持续的 60fps 或帧时间不超过 ~16.7ms；遇到项目已有更严指标以已有实际目标为准。若未达标，给出具体硬件、瓶颈与优化前后数据，不盲目降低 C Dramatic 效果。
- 按瓶颈排序：全局 Shader/Texture 更新、灯光 CPU 采样、每 Renderer PropertyBlock、Shader 每像素开销、Chunk 分组、过多同屏敌人/特效及 GC。避免在每帧构建 Texture、Mesh、Material、string。
- 可调低质量路径只能作为独立选项；默认仍是用户选定 C。

## 6. Windows Build 与原生复现工具

- Unity Editor 全部 C# 与两个照明 Shader、Dynamic Shader 可以编译，Console **0 红色 Runtime/Shader 错误**（少量已知且有解释的非阻断美术警告可单独列出）；
- Windows Standalone Build 能启动标题、开始 Easy/Normal/Hard、进入学校、游玩、死亡/胜利/重启、返回标题和正常退出；检查 Build 与 Editor 是否存在 Shader 版本差异；
- 录制同 Seed Baseline vs C 的固定机位画面，另有 C 正常/E1 中/恢复及主要 2D 敌人受光对照，明确用 Unity GameView/Build 渲染，CPU 图绝不能替代；
- 原生 Unity 无法在 Work 主机启动时，至少交付可在用户电脑**直接点一次运行**的诊断脚本/Editor Menu（含 36/50/72 Seed、Lighting 强制切换、截图、日志与资源快照），供用户返回结果后最终验收；
- 把 `Editor.log` 的采集与裁剪流程写清，只提取错误摘要/近期重现日志，不要把含账户令牌、完整 Windows 目录、用户名的原始日志公开到 GitHub。项目 Assets 里不保存大型 Editor.log 或 Build 临时目录。

## 7. 执行顺序，避免“全做完才发现又红屏”

**Checkpoint A：紧急健康检查**
- 读取最新提交和 AGENTS.md，审核光照默认 C 提交是否生效；
- 用 Unity/可用测试确保 Shader 不能因保留字/URP 类型报错，ActorLighting MonoBehaviour 不发生构造器 Exception；
- 先保证完整正式战斗无崩溃、画面无错误材质；若失败先修复，不开始性能优化。

**Checkpoint B：视觉融合与回归**
- 重点检查 C Dramatic 的空间光池、2D 本体/武器、敌方弹幕与异常 E1/E2；
- 修复有截图/日志证据的伪影与明显错误，保持用户选择风格。

**Checkpoint C：压力测试与优化**
- 30 Seed 的算法稳定性 + 原生 3 地图规模及 4/10/20 敌压力；
- 20 次建图释放，找出真实瓶颈再局部优化。

**Checkpoint D：候选 Build 与用户验收**
- 导出可复现 Windows Build 或准确记录环境限制与用户本机操作；
- 以复现截图、日志、Profiler 表、失败列表提供最终审查材料；必须给出能清楚操作的验收顺序。

## 8. 交付与严禁事项

提交到 `feat/procedural-haunted-school-v1`，不合并 main；最后必须给：
1. 每个修改的 Commit SHA/文件/原因，尤其热修/光照设置；
2. Checkpoint A-D 逐项 pass/fail/untested，明确宿主 vs Unity 原生 vs Windows Build；
3. 30 Seed CSV、20 轮重建与不同照明/比例回归、原始战斗玩法一致性摘要；
4. 照明/敌人/弹幕/异常视觉证据、固定机位截图；
5. Unity Profiler + Build FPS 实测或明确说明无法测量，严禁杜撰；
6. 剩余 Bug/可见伪影/性能退步，按阻断/重要/低优先级分类；
7. 最终用户验收表以及“是否已满足提交合并审查条件”的结论。

**阶段成功定义：用户选择的光影真正成为游戏的一部分，持续战斗时稳定、清晰、不报错，能够从 Unity 构建出可玩的 Windows 游戏。** 如果尚缺用户实际操作结果，停止在“候选待实机验证”，而不是自动合并/宣布最终完成。
