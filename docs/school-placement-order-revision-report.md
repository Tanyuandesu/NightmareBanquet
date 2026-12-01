# Phase 4.1 校舍环境秩序修正

基线 `142e0688dbde1b165800c693fa516cb347c2734f`，对照算法来自 Phase 4 `c2e5faaab6ddccefa45c7af97c3847e4e5702d7a`。本次只修正装饰组织；不修改地图拓扑、导航、AI、战斗、角色或 C 比例，不进入 Phase 5。

**正式 PlayMode 默认 OrderedWallOnly。真实 Unity 编译、GameView 截图、Profiler 和人工视觉验收本次未执行。** 以下 PNG 均为清楚标注的 CPU 分组图，不是实际游戏截图。

## 从逐墙抽签改成空间功能计划

决策顺序现在为：原网格/空间证据 → Zone分组 → Anchor功能计划 → 合法墙面评分 → 约束筛选 → 局部外观变化。预算仍为原来的36/48/64与24000顶点上限，不作为填满目标。

### Zone 分组

- Classroom：只收 IsClassroomCandidate 且非 IsComplex 的真实区域，不为黑板造房间。每间一块黑板，有可靠DoorSites才申请一块门牌。
- CorridorSegment：实测横/纵直通跨度≥5且另一轴宽≤2的格子按方向四连通合并，跨越旧 Region 边界；相邻小 Region 不再各抽一套物件。短残段可以存在但不申请信息站。
- Common：交叉/连接证据形成的局部公共片段，沿开放格最短步行距离≤6的相近片段合并，共享主地标。大复合区不因为 IsCrossing 就整区冒充公共节点。
- Quiet：剩余开放格按连通性保留为待定/留白空间。只允许全图最大合适待定区申请一个中性公告标志，其余不被强行赋予用途。

所有开放格恰好属于一个Zone；Zone/Region可多对多。ID按首格(y,x)排序，保留原RegionId不变。分组与当前Profile无关；没有假造新墙或门。

### Anchor 功能先于 Hash

教室：TeachingBoard + 可选DoorIdentity。公共节点：PublicLandmark（一个钟；已有钟覆盖近处则信息栏）。走廊长度≥5申请一个CorridorInformation；≥12可配Broadcast。没有长走廊时，主通行段可申请一个全校共享广播点；并非每个短段都放广播器。全图主要公共节点/最长服务通道申请一个FireService，不按墙抽消防箱。Quiet最多一个QuietInformation。

每个Anchor在查询具体墙之前已确定 Kind、目标格、所属Zone与理由；失败就记录Outcome，不换一堆随机类别补数。钟/广播/消防另按实际开放格最短步行距离分别保留20/18/24格服务间距；距离不足拒绝，无法通过 MaximumPerKind=12 逃过组织规则。

### 合理位置与外观变化

教学黑板先选择较长的整段墙、再靠近空间中心；其它Anchor先靠近自己的功能目标，连续墙长作为次级依据。门牌额外检查同区域可靠门位、相同法向及邻近距离。只有几何分数相同才用独立位置Hash破同分，不让Hash决定用途。

继续使用 Phase 3 的 measured bounds（含粉笔槽突出部分），避让实际建筑窗/门框/灯具外包围，保持.10净空、物件.12包围间距和2.4中心间距，正面朝开放格，挂高服从Profile和天花板。按有限款式缓存几何描述和顶点数。

外观种子单独由(mapSeed,ZoneId,AnchorId,appearanceSalt)导出，位置由另外的salt处理；不会因选了另一面墙就重新抽区域用途。材质微差仍通过原PropParameters.Seed，不调用游戏或Unity Random。

### 可追溯数据

Plan包含只读 Zones、Anchors、Items、拒绝计数。PlacedProp新增 ZoneId、ZoneRole、AnchorId、AnchorRole、SelectionReason，保留RegionId、Cell、Normal、Position、实测外包围、Profile和原Reason。Anchor记录Planned Kind、Target、Outcome和逐锚点拒绝原因计数；因此“计划过但没有合适墙”和“没有该功能计划”可以区分。

Legacy模式保留原逐墙算法，增加同一Zone分组的**事后归属标签**用于对比；这不表示旧版曾有功能锚点。Geometry与View的拥有/释放、异常回退保持原路径，默认不走Legacy。

## 30 Seed 对比数据

- [audit.csv](school-placement-order/audit.csv)：30+训练 × Original/C/A × Legacy/Ordered，共186行，含全部12类数量、四类Zone数量、留白、拒绝Anchor、顶点与兼容宿主耗时。
- [zones.csv](school-placement-order/zones.csv)：C配置下31图×两算法逐Zone用途、原RegionIds、长度、数量和逐类物件。
- [anchors.csv](school-placement-order/anchors.csv)：C配置下全部功能意图、目标和成功/拒绝结果。
- 六个重点Seed另有逐件CSV、旧新版机位CSV及拒绝计数。分组图由同一地图、同一平面视角和比例绘制。

以下统计排除训练，只取C的30图。

| 地图 | 旧版均值/范围 | 新版均值/范围 | 新版规划中位ms | 新版最大ms |
|---|---|---|---|---|
| 36 | 36.0 / 36–36 | 10.2 / 5–16 | 0.974 | 10.738 |
| 50 | 46.8 / 40–48 | 15.6 / 9–25 | 1.397 | 2.202 |
| 72 | 55.1 / 49–64 | 28.1 / 21–44 | 3.264 | 4.042 |

| 类别 | 旧版30图 | 新版30图 |
|---|---|---|
| Blackboard | 93 | 93 |
| RoomPlate | 65 | 48 |
| Noticeboard | 305 | 234 |
| Clock | 356 | 75 |
| Speaker | 357 | 62 |
| FireCabinet | 203 | 27 |

两算法均在同一组 1555 个Zone上对照：Classroom 96、CorridorSegment 830、Common 121、Quiet 508。空白Zone由 820 增至 1149。按下述功能约束判定的违规Zone由 433 降至0。

这里“用途违规”是机器规则：教室混入非黑板/门牌或主物件重复；走廊混入钟/教室标志或信息栏/广播重复；公共节点有多个主地标或教室标志；Quiet不是0–1普通公告栏。它不是用户主观的“不知所云”评分；空白Zone/blankCells也只是分组占用指标，不代表画面留白面积或可见性。

### 30图逐Seed（类别顺序：黑板/门牌/公告/钟/广播/消防）

| Size/Seed | 旧总量 → 新总量 | 旧类别 | 新类别 |
|---|---|---|---|
| 36/1908776287 | 36 → 12 | 2/4/5/12/12/1 | 2/2/5/1/1/1 |
| 36/3796174271 | 36 → 11 | 2/1/7/12/12/2 | 2/1/4/2/1/1 |
| 36/4159992305 | 36 → 13 | 3/0/7/12/12/2 | 3/1/5/2/1/1 |
| 36/1150508477 | 36 → 7 | 1/0/10/12/12/1 | 1/0/3/2/1/0 |
| 36/1483504453 | 36 → 10 | 4/1/6/12/12/1 | 4/1/2/2/1/0 |
| 36/672368043 | 36 → 5 | 0/0/6/12/12/6 | 0/0/3/0/1/1 |
| 36/1968272180 | 36 → 16 | 3/2/5/12/9/5 | 3/1/7/3/1/1 |
| 36/1348277520 | 36 → 10 | 2/3/5/8/12/6 | 2/2/3/1/1/1 |
| 36/3441081158 | 36 → 8 | 1/1/6/12/12/4 | 1/1/3/1/1/1 |
| 36/2796210413 | 36 → 10 | 2/0/8/12/12/2 | 2/1/4/1/1/1 |
| 50/3785358400 | 48 → 23 | 5/4/12/12/12/3 | 5/2/12/2/1/1 |
| 50/2502877390 | 48 → 15 | 2/2/12/12/12/8 | 2/1/8/2/1/1 |
| 50/474753180 | 45 → 9 | 1/2/12/12/12/6 | 1/1/3/2/1/1 |
| 50/779709637 | 48 → 15 | 3/2/12/12/12/7 | 3/1/7/2/1/1 |
| 50/3235421126 | 40 → 16 | 0/0/12/12/12/4 | 0/0/9/4/2/1 |
| 50/317089695 | 48 → 14 | 2/0/12/12/12/10 | 2/0/9/2/1/0 |
| 50/184078831 | 48 → 9 | 1/1/12/12/12/10 | 1/1/3/2/1/1 |
| 50/2037198181 | 48 → 14 | 1/2/12/12/12/9 | 1/1/8/2/1/1 |
| 50/2051476960 | 47 → 16 | 3/1/12/12/12/7 | 3/1/7/3/1/1 |
| 50/1076344095 | 48 → 25 | 4/3/12/12/12/5 | 4/1/12/4/3/1 |
| 72/607727843 | 64 → 44 | 12/12/12/12/12/4 | 12/10/12/5/4/1 |
| 72/3704617479 | 54 → 25 | 5/1/12/12/12/12 | 5/1/12/2/4/1 |
| 72/1235008246 | 49 → 21 | 3/3/12/12/12/7 | 3/2/11/2/2/1 |
| 72/1556150079 | 53 → 26 | 4/1/12/12/12/12 | 4/2/12/1/6/1 |
| 72/502563981 | 50 → 29 | 3/2/12/12/12/9 | 3/2/12/5/6/1 |
| 72/2921199537 | 60 → 34 | 8/4/12/12/12/12 | 8/3/12/5/5/1 |
| 72/2630916504 | 55 → 26 | 4/3/12/12/12/12 | 4/3/12/4/2/1 |
| 72/1169011962 | 60 → 26 | 6/6/12/12/12/12 | 6/4/10/4/1/1 |
| 72/2385038841 | 53 → 23 | 3/2/12/12/12/12 | 3/1/12/3/3/1 |
| 72/840118659 | 53 → 27 | 3/2/12/12/12/12 | 3/1/12/4/6/1 |

### 六个重点Seed解释

- 36/672368043：从每种服务标志各自抽签，改为Z6/Z27的信息站、Z6的共享广播、Z5的服务站、Z2的一处中性信息。公共节点钟找不到兼容墙，记录失败，不用十二个钟补数。总量只有5，低于软目标，是真实拓扑与墙约束的结果；**可能过空，需要人工验收**。
- 50/3235421126：仍无教室；按走廊信息、公共节点和有限广播组织，不生成假黑板/门牌。
- 36/1150508477：独立可靠教室保留一块黑板，其余大待定区域不被解释成教室。
- 50/317089695、72/840118659：复合区Quiet与局部走廊分开；没有向复合区添加教室用途。独立可靠小教室继续存在。
- 72/607727843：大量可靠教室仍保留12块黑板，门牌按每教室0–1及几何条件分配，而非每面门旁墙反复抽牌。全图44件高于建议软区间38，但每件有明确Anchor，没有为达区间删除可靠核心特征。

![36-672368043 CPU旧新对比](school-placement-order/36-672368043-comparison.png)

![50-3235421126 CPU旧新对比](school-placement-order/50-3235421126-comparison.png)

![36-1150508477 CPU旧新对比](school-placement-order/36-1150508477-comparison.png)

![50-317089695 CPU旧新对比](school-placement-order/50-317089695-comparison.png)

![72-840118659 CPU旧新对比](school-placement-order/72-840118659-comparison.png)

![72-607727843 CPU旧新对比](school-placement-order/72-607727843-comparison.png)

## 自动检查：已执行及边界

本机无Unity Editor。以下为真实生产C#源代码在Mono+明确标注的假Unity API宿主中执行，不能称作Unity原生编译或渲染。

0. Mono warnaserror通过；另将Runtime核心与Editor审计分别编译为两个程序集，确认审计只使用公开Runtime接口。这仍不等于Unity原生API编译。
1. 31图 × 三Profile × 两算法，186组：布局、Zone、Anchor及Outcome完整指纹重复一致，分组覆盖所有开放格且不重叠。
2. 黑板必须来自原始可靠、非复杂教室；每个道具都能回溯唯一Zone/Anchor/原WallFace。建筑窗/门/灯净空、物件间外包围和Y范围检查通过，无道具Collider。
3. Ordered中钟/广播/消防实际步行网络间距检查通过，逐Zone功能约束全部通过。
4. 各Ordered配置把 MaximumProps 改成0，Zones与Anchor用途指纹不变、落地为0；这直接验证“功能计划先于密度/预算”。训练图相同拓扑换Seed=0/1，Zone及Anchor核心用途相同；Hash仅影响几何同分与外观，几何障碍改变仍可能造成不同落地结果。
5. 规划前后反射校验原Map私有Mulberry32状态不变；新规划/分组没有UnityEngine.Random、战斗调用或地图写入。此检查不是对真实AI随机状态的完整动态观测。
6. 每组20次Build/Dispose，共3720轮View、116,800件实例，宿主所有权计数归零。假API会即时销毁对象，**不能据此断言Unity延迟销毁/原生内存无泄漏**。
7. 正式 HellSchoolGeometry.Create 路径186次（31图×三比例×Ordered/Legacy）均创建非空层，双重Release计数归零；Off不创建道具。沿用原宿主垂直墙高、XZ、头身映射等断言。模拟缺失道具Shader时按预期输出Error并保留建筑、回退无装饰，计数不泄漏。
8. Legacy的93组总量、黑板、门牌、顶点数精确重现已归档Phase 4 CSV；没有把“对照版”悄悄改少。

性能：上述ms只测兼容宿主CPU规划（含Zone分析与有限Mesh描述缓存），不含地图/建筑生成、Unity上传/Shader/GPU。共享1材质、0纹理、每件1Mesh/Renderer；新C最大11056顶点，原上限24000保留。R/T、Original/A/C的生命周期通过同一Geometry路径，**实际热键操作、GPU/FPS、射击/冲刺/敌人导航/Boss/音画回归未原生执行**。

复现：`bash Tools/SchoolPlacement/run_host.sh` 输出 Artifacts/SchoolPlacementOrderHost；`bash Tools/SchoolPlacement/RuntimeHost/run.sh` 重放正式工厂兼容检查及Shader失败模拟；`python Tools/SchoolPlacement/render_order_comparison.py` 生成六张CPU对照图。需Mono、Python Pillow。Unity菜单 `Tools > Haunted School > Phase 4.1 ordered vs legacy audit 30 seeds` 输出同样CSV和所有旧新SVG；请在EditMode隔离运行。

## 正式PlayMode与同机位人工验收

1. 启动正式Run或训练。默认 `DECOR OrderedWallOnly (数量)`，按钮上移至左下倒数第三行，与右下比例信息分行。按ESC解锁鼠标后点击，循环Ordered → Legacy → Off → Ordered；**每次同Seed重建并重置战斗，保留玩家比较机位**。C与F3 Original/A/C不变。
2. 用F3指定六个重点Seed与尺寸，在同Profile、同眼高和FOV下比较。不能用旧版从一处看、新版从另一处看。
3. Editor菜单 `Phase 4.1 capture paired legacy-ordered GameViews (resets battle)` 从Ordered/Legacy的可见墙面目标联合选6个机位。每个机位先Legacy再Ordered，调用正式重建路径并暂停时间推进，输出12张真实GameView与机位/FOV/Seed/模式JSON，然后恢复原模式、机位、时间；战斗进度已重置。工具本次未在原生Unity执行，首次需核实截图落盘、切换后数据及暂停恢复。
4. 六个Seed分别运行，足够取得六组旧新FPS对比；个别图不足6个可见机位时，工具明确报错，可在同一固定机位用已有 `capture current PlayMode GameView` 菜单逐对采集。输出目录仍为Artifacts/SchoolPlacement/UnityPlayMode。
5. 手动测试R/T、三比例及退出PlayMode20次，查看Profiler资源是否回落、Console无Shader错误，再实测射击/爆头/弹幕/冲刺/Boss可读性。没有落地家具或新增碰撞掩盖问题。

逐张评分请回答：这是学校还是随机公告展示墙？同走廊物件是否为同一用途服务？哪里有合理留白与记忆点？道具是否妨碍看见敌人、子弹和Boss特效？20 Seed中至少16张能辨识旧学校并明显减少“不知所云”组合，是**尚未执行的用户人工目标**。零用途违规和数量下降不能代替这项验收。

## 结构性局限与审查重点

原地图没有真实建筑设计意图；局部方向分组无法恢复已不存在的教室隔墙，Quiet可能很大、短走廊可能很多。公共片段合并只看≤6开放格步行距离，不是完整楼层交通规划。广播与消防使用朴素服务规则；未实现真实校舍法规或疏散系统。全局安全上限仍可能截掉后排Anchor，Outcome会记录。

部分地图较空，黑板受窗位和碰撞净空限制未必居于最漂亮的教学正面；长宽比与最短距离不等于视觉构图。分组颜色和ZoneID是调试图，不是游戏可见涂色。实际小物件辨识度、贴墙穿插、GUI位置、成对截图机位/时间恢复、Unity原生释放与性能均需审查。未增加文字、声音、异常校规或恐怖事件。

Phase 5可消费ZoneRole、AnchorRole、SelectionReason及真实Placement，不应把Quiet普通告示变成教室证据；本次没有实现任何异常内容。

## 文件变更

- 修改 HellSchoolPropPlacementPlan.cs：公共数据与模式；HellSchoolGeometry.cs：模式路由；HellGameBootstrap.cs：默认Ordered/Legacy/Off与按钮。
- 新增 HellSchoolZones.cs：空间分组/步行距离；HellSchoolOrderedPlacementPlanner.cs：功能Anchor、几何择位；HellSchoolLegacyPlacementPlanner.cs：冻结旧算法对照。附新文件meta。
- 修改 HellSchoolPlacementDiagnostics.cs、HellSchoolPlacementCapture.cs：逐类/逐Zone/Anchor审计及同机位原生采图工具。
- Tools/SchoolPlacement：宿主适配、复现脚本、RuntimeHost与对比图导出。
- docs/school-placement-order及本报告：186组CSV、C逐Zone/Anchor、六组旧新图与逐件资料。旧Phase 4报告/图片保留。
