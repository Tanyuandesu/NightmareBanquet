# 《他人即地狱》诡异校舍：第一阶段 Work 实装规格
## 操作者与任务边界
- 指定执行：ChatGPT Work，用户选择 **Astra / Medium 推理**。若当前界面无法选择该模型，必须由用户在 Work 界面确认，不得声称已自动切换。
- 仓库：`Tanyuandesu/TaninSokuJigoku`（私有）。
- **唯一工作分支：`feat/procedural-haunted-school-v1`**，已由用户当前对话创建。
- 创建时的起点：`feat/pixellab-enemy-visual-v1` 的 `f9ec7ce1e8fc693f399eda2429b84632254aa10c`。
- 在此分支上提交代码与测试文档。不可合并到 main，不可覆盖其它分支，更不可重写现有玩法。
- 本次仅做**第一阶段：空间语义分析及调试工具**，**不做**第 2–6 阶段的建筑模型、程序美术、家具、异常告示与音效。

## 目标
已存在的 `HellMapGenerator` 提供以 Seed 决定的二维迷宫拓扑（`IsWall(x,y)`、`WalkableCells`、`PlayerSpawn` 等）。自动理解这个结构，识别较有理由的：
1. 长廊 / 走廊段（corridor）
2. 交叉口 / 公共交通节点（junction）
3. 房间候选区域（room candidate）
4. 狭窄连接口 / 潜在门位（connector / doorway candidate）
5. 死胡同 / 走廊末端（dead end）
6. 无法可靠判断的区域（ambiguous），不能强迫每个开放单元格成为教室

最后可输出按 Seed 重现的区域语义图与指标报告，为后续学校建筑生成提供稳定接口。这里的“教室候选”只是基于空间条件的房间，不得暗中添加黑板、家具或固定主题。

## 当前工程重要约束（必须先读代码再次核实）
- `Assets/Scripts/HellMapGenerator.cs`：唯一权威地图；禁改现有造图流程、墙格、随机数调用顺序、Seed 复现。
- `Assets/Scripts/HellSchoolGeometry.cs`：生成墙、天花板、地板。已有 V1 `HellEnvironmentArt` 着色与简单装饰；本阶段不要重构这部分。
- `Assets/Scripts/HellRuntimeNavigation.cs`：NavMesh 直接从地图网格建，不得改。
- `Assets/Scripts/HellGameBootstrap.cs`：生成、R/T 重建地图与生命周期。必要时只添加初始化/重置分析器，注意清理调试资源。
- `Assets/Scripts/HellRunDirector.cs`：战斗、随机敌人、出生。不可改。
- `Assets/Scripts/HellWorldScale.cs`：格子是 1 世界单位，墙高=1、相机眼高=0.5，显示层必须遵守；本阶段不需要 3D 模型。
- `Assets/Scripts/HellMiniMap.cs` 与 `HellRunDiagnostics.cs`：有现存调试功能。F7、F8、F9 用于难度，F10 用于诊断，F3 为参数面板，M 为小地图。新增调试开关使用未占用键（可考虑 F11，先全面确认），或仅提供 Editor 菜单。
- 训练四室图应能安全分析，也可以单独标记 Training；严禁修改其结构与玩法。
- 视觉 RNG 与战斗 RNG 是隔离的，分析器不得消耗/修改任何随机流；输出只取决于输入网格与明确版本化的参数，不可使用 `UnityEngine.Random` / 时间或全局 `System.Random`。

## 算法要求（不要只写简陋的“开阔就算教室”）
- 先提取网格连通性、局部通行宽度/壁距、直线连续性、图节点度数以及窄连接位置；优先识别显著的长条交通区域与交叉节点。
- 再对剩余开阔块做连通区域分析，合并过度碎片，确定房间候选及其“入口/相邻走廊”关系。
- 防止把整个复杂交叉走廊误标为大教室，也防止把大房间碎裂成几十个小区域。
- 为存在多个合理解释的空间保留 ambiguous 标签和置信度/依据，不能伪造“完整学校”。
- 走廊与房间的判断应该基于空间特征而非固定绝对数量，适配 mapSize 36 / 50 / 72，考虑 1 格和 2 格宽通道、大小房间、随机重叠房间等。
- 可自主选择具体算法（距离场、骨架、图分割、形态学、局部矩形拟合等），但文档要说明为什么适合现有地图的房间/走廊特性，并给出误判例与改进建议。
- 区域 ID 稳定、遍历次序确定；同 Seed 输出完全一致。结果包含区域边界/单元格集合、类型、得分或理由、邻接关系、可用墙面候选等基础结构，供第二阶段直接读取。
- 建立可测试 API，例如 `HellSchoolSpatialAnalyzer.Analyze(HellMapGenerator map)`，以及承载结果的 `HellSchoolSpatialAnalysis`。命名可以小幅调整，但避免把所有逻辑塞进 Bootstrap。

## 调试可视化
- **必须交付彩色分类平面图**：墙、走廊、交叉口、房间候选、连接口、死胡同、ambiguous 各自区分色彩，标注区域 ID 或在邻接报告列出。
- 最好提供 Editor 菜单/批处理导出 PNG + 机器可读摘要（CSV/JSON），让测试者在不用进入 FPS 的情况下检查 30 张 Seed；如再加运行时开关，必须不影响既有 UI/快捷键。
- 导出的图像可在非版本控制目录，如 `Artifacts/SchoolAnalysis/`，但不要提交上百张大 PNG 或重新设置工程全局渲染。
- 调试层是只读的，不产生碰撞体、不新增 NavMesh 障碍、不影响敌人 LOS、出生和射击。

## 自动测试及硬性验收
- 生成至少 **30 个不同 Seed**，覆盖 `mapSize=36,50,72`（各 ≥10）；可另加固定训练布局。固定记录 Seed 列表方便复现。
- 所有有效走格都有角色分类（允许 ambiguous），墙始终是墙；分类区域不重叠、不越界，房间候选可追溯到具体格子。
- 重复生成同一 Seed，按格角色/区域 ID/统计完全一致。
- 验证分析步骤前后原始地图网格、玩家出生点、墙射线结果等不变；导航与正式战斗仍引用原 `HellMapGenerator`。
- 报告：每张地图的走廊段数、房间候选数、交叉口数、连接口数、死胡同数、ambiguous 比例、房间候选面积分布及明显误判。给至少 6 张具有代表性的彩色例图（含失败/困难案例）。
- 若现有原始拓扑没有足够可识别的教室候选，**明确标记为系统性限制**；给下一阶段可能的解决建议，但**本阶段不能修改生成器**。
- 检查可编译与运行（如 Work 环境不能启动 Unity，明确说明未验证的项目，至少做静态结构检查，不可宣称 Unity PlayMode 已通过）。
- 不能使地图启动变慢到明显影响游玩；分析结果只在启动/重建地图时计算，禁止每帧全图计算。

## 建议交付文件
- `Assets/Scripts/HellSchoolSpatialAnalyzer.cs`
- `Assets/Scripts/HellSchoolSpatialAnalysis.cs`（类型也可合并但必须便于复用）
- `Assets/Editor/HellSchoolAnalysisExporter.cs`（如果用 Editor 批处理 PNG 导出）
- `docs/school-spatial-analysis-report.md`（算法、测试结果、限制、6 个代表案例图链接或相对路径）
- Unity 相关 `.meta` 必须完整。
- 可以新增必要的测试文件，但不要大规模修改已有架构。

## 步骤
1. 在当前指定分支读取上述源码和既有调试入口，确认接口、按键、安全边界。
2. 先实现**最小的只读分类数据 API** 和 1 个 Seed 的可视化。
3. 做 36/50/72 的批量测试、调整阈值，输出至少 30 Seed 的完整报告。
4. 集成（只读）调试入口与资源生命周期，检查冲突。
5. 提交 1 至若干易审查 commit，并写清楚改动文件、测试结果、存在问题与 Commit SHA。
6. 不要自动启动第二阶段，也不要 merge。

## 失败判定
- 仅给一个根据随机数为方块着色的贴图、却没有真正的拓扑分析。
- 同 Seed 输出不稳定或占用/污染原战斗 RNG。
- 在第一阶段偷偷修改地图形状、NavMesh、战斗配置或角色动画。
- “所有开放区域都强行标为教室”，不允许 ambiguous 结果。
- 声称 Unity 测试成功但未实际运行。

## 最终回复格式（Work）
请给：
1. 分支与 commit 链接；
2. 新增/修改文件；
3. 30 Seed 统计表（简明摘要）；
4. 6 张最有代表性的分类可视化和问题判断；
5. 未验证的内容；
6. 给负责艺术/技术审查的 GPT 的审查重点。

这阶段不是给学校画皮，而是让程序**读懂随机建筑**。
