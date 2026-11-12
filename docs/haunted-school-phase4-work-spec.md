# 《他人即地狱》诡异学校 Phase 4：空间语义驱动的程序化环境布置
> 执行：ChatGPT Work / 建议 GPT-6.1 Sol High（高）。
>
> 仓库：`Tanyuandesu/TaninSokuJigoku`
>
> 工作分支：`feat/procedural-haunted-school-v1`
>
> 本阶段基准：Phase 3 commit `3de32017576fbd14896df0441d58e3e76c383f23`。执行前读取最新 HEAD，保留中间新增文档与修改；不要 merge main。
>
> 本轮只做 **Phase 4 环境布置整合**，严禁提前做 Phase 5 异常校规、动态恐怖事件与 Phase 6 大规模重构。**完成后必须能在正式 PlayMode 看到程序生成的学校道具**，不能只交付 Editor Gallery。

## 一、核心目标与验收立场
在原有纯随机地图及 C 比例基准（建筑高度 1.50、角色视觉 .96、玩家眼高 .70）下，把 Phase 1 空间识别、Phase 2 建筑、Phase 3 道具库**用确定性的空间规则连接**。生成的学校要有教室倾向、走廊制度感、公共设施节奏、局部地标。禁止放置完全无视空间语义的随机家具。

优先实现“远看与高速移动时也能识别为学校”：学校特征主要来自正确位置的黑板、门牌、公告栏、广播器、时钟与有限的家具轮廓；数量与装饰密度不等于辨识度。至少在无严格教室和无 DoorSites 的 Seed 中，依旧清楚有学校语汇。

重要限制：Phase 3 道具全部是无 Collider 的不透明 Mesh。玩家、敌人、弹丸仍按原地图 XZ 规则移动与判定，**绝不可宣称无碰撞落地家具能充当掩体或天然“不可能穿过”**。优先壁挂式道具；落地物件必须保守、数量低、明确列出可穿模的已知限制，不能形成虚假的战术遮挡。可以提供可切换的落地装饰实验选项，但默认正式方案应以战斗可读性优先。不允许偷偷添加新碰撞体、不可通行区或修改 NavMesh 来掩盖问题。

## 二、必须读取的真实接口
- `HellMapGenerator`、`HellSchoolSpatialAnalysis`、`HellSchoolSpatialAnalyzer`、`HellSchoolRegionSemantics`: `Regions`、`Role`、`IsTraffic`、`IsCrossing`、`IsComplex`、`IsClassroomCandidate`、`DoorSites`、`WallFaces`、`RegionIdAt` 与连通关系。分类只提供证据，不能认为所有 `IsTraffic` 格都属于长走廊。
- `HellSchoolArchitecturePlan`、`HellSchoolArchitecture`、`HellSchoolGeometry`: 墙、窗、门框、灯具、墙面法向、完整生命周期。现有窗框和新壁挂物不能穿插或重叠；若必须增加“占用墙面段”接口，应保持建筑语义与原网格确定性不变。
- `HellSchoolPropCatalog`、`HellSchoolPropFactory`、`HellSchoolPropInstance`: 每件道具的 `Width/Height/Depth`、`AnchorType`、`SafeClearance`、`MountMin/Max`、`DoorWindowGap`、`PreferredRoomType`、`VisualSafetyRisk`；坐标约定：Wall 背面为 local z=0，正面 local -Z；Floor 为底面中心；实例必须 Dispose。
- `HellRuntimeProportions`、`HellSchoolScaleProfile`、`HellGameBootstrap`、`HellRuntimeNavigation`、`HellRunDirector`、现有角色/弹道与训练场景入口。比例切换通过同 Seed 重建；请合理绑定布局生命周期，确保 Original/A/C 的尺度和装饰位置同步变换。
- 原 Phase 1.1、2、2.2、3 的测试报告及规格文件。

## 三、建议的软件分层（可调整命名，需保持职责清楚）
- `HellSchoolPropPlacementPlan`：输入 map、空间分析、现有建筑面与墙面占用、profile、配置；输出**只读**放置项（物件 kind/variant/seed，区域/墙面来源，姿态，外包围尺寸，排除理由及诊断数据）。不创建 Unity 物件、不读写 gameplay RNG。
- `HellSchoolPropPlacementPlanner`：生成候选、按优先级和局部空间证据筛选、排斥/占用检查、限制密度、生成地标与 fallback，输出 deterministic Plan。
- `HellSchoolPropPlacementView`：将 Plan 转换为 Phase 3 `HellSchoolPropInstance`，清楚拥有和释放每个资源；切换配置、地图 R/T、训练与退出 PlayMode 时不遗留物件与 Material。
- `HellSchoolPlacementDiagnostics`：数量统计、冲突与避让原因、同 Seed 复现、结构检查、位置叠加图、FPS 视角截图/导出。

可将 View 的生命周期挂在 `HellSchoolGeometry` 下，由其统一创建/Release；或更恰当的现有环境宿主。不可通过 `LateUpdate` 每帧生成、销毁或重算整图；不应把规划算法塞到 Bootstrap 内部。

## 四、具体摆放规则

### 1. 优先壁挂物件（第一优先级，默认开启）
- **教室候选**：在合格 `IsClassroomCandidate` 的真实实体墙段优先安排黑板（宽度满足真实净宽，避开已有窗口、门框与拐角），在适当门位旁安排 RoomPlate；后续课堂内容由 Phase 5 处理，现在只要空白板/普通图形。
- **长走廊**：根据局部细长通行段与墙面长度安排少量 Noticeboard、Clock、Speaker、RoomPlate，强调整条走廊的重复节奏，但同一条走廊不许每格放同一物件。
- **交叉口与公共节点**：适量 Clock、FireCabinet、Speaker，帮助形成可记忆地标，不要把四面墙都塞满。
- **复合/待定空间**：使用普通学校公共设施，不强行贴“教室黑板”；优先给具有真实背衬的墙选择公告牌等通用设施。
- **无严格教室的地图**：引入保守的“学校走廊标志性组合”作为 fallback（如公告栏 + 时钟或广播器），但不得假造入口/黑板专属教室语义；整体数量受预算约束。
- 钟、门牌等小物件必须根据相机 C 方案眼高和实际可视距离检验；过小可以微调素材尺寸/挂高，但不改 C 的墙高/眼高/人物比例。

### 2. 真实几何约束（必须实现）
- 计算墙体连续段、法向、中心位置和可用于粘贴物件的净宽；使用 `WallFaces`、已有建筑 Surface/WindowFrame/DoorFrame 等真实几何。
- 与门框/窗框、墙角、灯具、其他壁挂物留出可测量的 Gap，不可交叠或 z-fighting。宽黑板需足够连续墙段。墙面 Y 区间不穿地面/天花板。
- 统一方向变换：贴墙物件正面朝向可行走区，挂载背面贴在实体墙；不许背向或穿墙。
- 所有足迹/排斥检查以实际 `HellSchoolPropCatalog.Describe(...)` 测得的宽高深为准，不可只相信名义尺寸。预规划大量候选时避免在循环内为每次尝试构建昂贵 Mesh，可增加轻量真实尺寸查询/复用缓存，避免内存膨胀。
- 不复用战斗/地图 RNG：种类、变体、位置的取舍由独立 hash(seed, regionId, wallCell, kind, salt) 决定；固定排序，重建/PlayMode 可重现。

### 3. 落地道具（第二优先级，谨慎开启）
- 允许将讲台/桌椅/储物柜/洗手台作为**受控、稀疏的实验装饰**放入真正宽敞、具合理意义、远离门与主要狭窄交通线的空间。使用 RoomCandidate/核心与局部宽度、实际占用外包围、净空和玩家/敌人的路线风险评估；候选不足时宁可不放。
- 必须有可关闭落地道具的调试选项或配置，提供纯壁挂的视觉安全基线。不可让无碰撞立体物件挡住视线却被射穿而不说明；记录可穿模风险并实际 PlayMode 测试。
- **绝对禁止**在狭窄走廊、出生点周围、门位通道、主要交叉口、射击训练区核心位置进行落地摆放；不可只凭大区域标签判断“安全”，要有局部空间证据。
- 保留地图可自由移动的事实。不能在 Phase 4 偷偷建立可碰撞家具、重建 NavMesh、改敌方路径或加入玩家“隐形挡板”。
- 默认场景如需要学校辨识度，优先加壁挂黑板/学校导向标识而不是靠密密麻麻的桌椅。数量阈值配置化，初始少量，并记录实际屏幕遮挡。

### 4. 视觉密度、随机与地标
- 以区域尺度分层控制：整局一个建筑基调、区域几个有理由的主题、每面墙只做有限变化。
- 可调的总体道具密度、地标上限和各类别上限；大图不是简单按走格数等比例无限增殖。对 36/50/72 使用可说明的密度/覆盖指标。
- 保证不同 Seed 确有变化，但同 Seed 完全重现；避免所有地图得到相同的“每四格一块公告板”的公式化节奏。
- 同一房间不出现彼此矛盾的“普通教室+洗手台+连续储物柜”堆砌，优先基于 region 证据建立简洁功能倾向，**不得在此阶段引入 Phase 5 异常校规与故意不合理的房号**。

## 五、正式游戏集成和测试入口
- **必须在正式 PlayMode 可见**。进入正式 Run 或训练时能看到符合规则的学校道具，而不只是在 Editor Gallery 或 CPU 预览中出现。
- 建议添加一个明确的 F3 或编辑器调试切换（例如 Decorations OFF / Wall-only / Conservative）和当前模式可见状态；切换后可以同 Seed 重建，明确说明会重置战斗。不要占用既有 F3 配置、R/T、M、F7/F8/F9/F10 功能。
- 保留 Phase 2.2 的 Original/A/C 比例切换；同 Seed 切换比例时，重新计算并重新建立物件；不得改变玩家相机、头身框、武器射线和 Boss FX。
- 使用既有 `HellSchoolPropInstance` 的 Dispose 生命周期。建构失败需要安全回滚，若 Shader 资源缺失不应让正式 FPS 整局无法启动（至少安全回退到无装饰层并输出 Error）。
- Editor 有菜单批处理输出：30 Seed 规划审计 CSV、特定 Seed 的俯视叠加图、至少 6 个可重现机位的 FPS 环境图；真实 Unity/PlayMode 截图和 CPU 模拟图必须分别标注。

## 六、不可触碰的玩法边界
不修改 map XZ、种子原拓扑、墙体/玩家移动碰撞、敌人导航、射击/弹幕判定、敌人出生/逃跑与难度、玩家速度、武器伤害射程、Boss 技能及角色美术。装饰全部为视觉物件，不含有效 Collider、NavMeshObstacle、可挡子弹的假墙；不能污染游戏随机序列。

## 七、严苛的验收标准
1. 30 个固定 Seed（36/50/72 各 10）+ 训练图，有记录的**同 Seed 同配置全布局一致**，无面/位置重叠、门位窗位冲突，所有占用与挂装满足约束；重复 build/release 20 次资源不积累。
2. 重点 Seed：
   - 36 / 672368043 和 50 / 3235421126：没有合格教室/门位也要有学校认知线索；
   - 36 / 1150508477：大片待定区域不要硬生成为正式教室；
   - 50 / 317089695 与 72 / 840118659：复合区域拒绝错误教室语义；
   - 72 / 607727843：可靠教室墙面与门位能生成黑板及门牌（如果墙面净宽不足，说明原因而非强塞）。
3. **游戏真实第一人称视角**：至少 6 组 Seed 的截图，另至少两组有/无道具对比；尽量展示远距离看得见的黑板/公告栏，非只拍出生点。未运行 Unity 必须明确列为未验收，不能用 CPU 透视冒充。
4. 玩家与敌人穿过原地图路线、冲刺、射击、爆头、弹幕、Boss 大招的基本玩法回归没有可观察的功能退化；无 Shader 错误、Z-fighting、明显穿模或视觉遮挡。无法运行 Unity 时在报告标注，不得宣称已通过。
5. 性能以 Unity Profiler/GameView 真实数据为准。记录生成毫秒数、道具数、独立 Mesh、Renderer、材质与纹理数量、资源释放检查。按种类和尺寸制定预算，超过预算必须裁剪而非继续增殖。
6. 人工视觉验收目标：20 个随机 Seed 的第一人称截图中，至少 16 个能够明显看出旧式学校的语言。**这是用户人工确认目标**，不可用“装饰有 N 个”取代。
7. 没有必要时不要修改 Phase 3 PropFactory 的造型。若发现实际渲染方向/挂装尺寸错误，做最小修复并附前后截图，不重开 Phase 3 美术制作。

## 八、交付清单
- GitHub 该分支 commits 和新增/修改文件表；
- 布置算法、确定性 Seed 策略、接口、不同房间的摆放示例；
- 30 Seed 统计与 6 个重点 Seed 可视化（清楚说明 Unity/CPU）；
- 正式 PlayMode 中如何开启/关闭道具与测试，已证实的变化；
- 无碰撞落地家具、视线和玩法安全的测试/限制记录；
- 资源与性能测试、失败回退、未完成的原生 Unity 验证；
- 对下一阶段 Phase 5 可以使用的环境标签，但**不要自动做异常内容**。

直接实施 Phase 4，不只提交设计。完成后停止，不进入 Phase 5。
