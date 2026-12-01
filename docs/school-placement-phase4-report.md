# Phase 4：空间语义驱动的正式游戏道具层

基线：d47f8a10268d1b87c6d39aee29582932ca46192b。保留 Phase 1–3 和 C 基准（H1.50、人物.96、眼高.70），不改地图、导航、AI、战斗参数或角色资源。没有进入 Phase 5。

## 正式游戏入口

HellSchoolGeometry.Create 在实体地图与 Phase 2 Architecture 创建之后，读取相同地图/建筑 Profile，创建独立 PlacementPlan 和 PlacementView。正式 Run、R/T 重建、训练与比例切换均走既有 Geometry 生命周期。CreateProportionPreview 不加道具，Phase 3 Gallery 不改。

默认 WallOnly。左下 `DECOR WallOnly (数量)` 按钮可以在 Off/WallOnly 间切换；按 ESC 解锁鼠标后点击。按钮明确标注 SAME SEED / RESET BATTLE，沿用 ApplyProportionTest 的比较机位恢复逻辑，以相同 Seed 重启，重置敌人/血量/弹药/战斗进度。Original/A/C 现有按钮不变，地图重建时装饰尺寸、位置和资源同步重建。数量为0时请检查 Console，可能已安全回退。

Release 先 Dispose 所有道具，再释放建筑和地图根对象。构建失败通过 PropInstance / PlacementView 回滚半成品；Geometry 捕获规划或装饰 Shader 异常，记录 Error 并保留无装饰地图，不让道具 Shader 故障阻断整局。

## 布置规则

- 只在分析器真实 WallFaces 上生成候选，连续背衬必须属于同一区域。宽物件检查相邻切向墙格，保留角落余量。
- 黑板仅供 IsClassroomCandidate 且非 IsComplex 的区域，每区最多一件。RoomPlate 限可靠 DoorSite 同区域、相同墙法向、曼哈顿距离≤3格的实体墙。
- 局部横/纵跨度≥5、另一轴≤2才称长走廊，不依赖 IsTraffic 单标签。走廊用公告栏/广播器/钟；交叉口优先钟、消防箱、广播器。复合/待定区仅公共学校标志，不强造教室。
- 公共标志候选总是存在，无教室/门位地图自然回退到公告栏、广播器、钟的组合。不能保证任意极端自定义地图一定有可用墙，候选不足宁可留空。
- 每轮规划按 kind/variant 缓存实测 Description 和顶点数，最多涉及有限款式；含粉笔槽等突出部分。保持 Phase 3 造型不变，无昂贵 Mesh 在每次墙候选尝试中重建。
- 从建筑真实 Surface 的四角算 WindowFrame/FrostedPane/DoorFrame/LampHousing/LampTube 外包围，物件与其保持 .10 世界单位间距。物件间至少 .12 的 AABB 间距及2.4单位中心距离。挂装背面距网格墙面 .007，避免和距墙面 .002 的建筑面共面；模型正面朝开放格。
- 相机眼高附近挂装，满足每个道具 MountMin/Max 与天花板约束。36/50/72 默认总预算36/48/64，每区域6、每类12、总顶点24000。Density(0..2)、MaximumProps、MaximumPerRegion、MaximumPerKind、MaximumVertices 可由代码配置；超过预算拒绝而不是继续增殖。
- 使用独立 hash(seed,region,wallCell,kind,normal,salt)，候选固定排序，无 UnityEngine.Random 或游戏随机流调用。相同地图/配置输出完全一致。Profile 变化可能因墙高和窗位适配产生不同取舍，这是正常行为。

本次只开放 Off/WallOnly，**不实现落地家具实验**。Phase 3 落地家具依然无碰撞，穿模和射穿风险没有被修复；本阶段避免将其放进正式战斗路径。壁挂浅浮雕仍须原生检查极近墙面时的视觉穿插、贴墙弹道和细节可读性。

## 已执行检查与未验收事项

本环境无 Unity Editor。以下结果是 Mono + 假 Unity API 兼容宿主检查，绝不是 Unity 原生编译、运行或渲染结果。

- 固定原30 Seeds（36/50/72各10）+训练图，Original/C/A共93组合。逐组合重规划，完整物件 kind/variant/Seed/region/pose 指纹一致。
- 实墙背衬、Y范围、教室证据、物件间包围盒、建筑窗/门/灯包围盒间距断言通过。
- 每组合20次 PlacementView 创建/释放，计数回零；无新增 Collider；重复 Dispose 可用。该结果不能证明 Unity 原生内存无泄漏。
- 另用既有 Phase 2.2 兼容宿主运行93次实际 HellSchoolGeometry.Create，新增断言确认每次正式入口均创建非空 Decorations、没有道具 Collider，Release后所有权计数归零；Off入口不创建道具。原垂直碰撞高、XZ、头身映射等宿主回归通过。
- **Unity 原生 C# / Shader 编译、真实截图、GameView遮挡、Profiler、原生释放、Boss/射击/冲刺/敌人路线回归均未执行。** 不能将宿主回归当作玩法验收。
- 20个随机Seed至少16个被人工认作旧学校的目标尚未验收，需要用户在实际截图上确认。

## 30 Seed 结果与性能

[完整93行CSV](school-placement/audit.csv)，含训练及三配置。planMs仅为Mono CPU规划时间，不含分析/建筑生成、Mesh上传及绘制，含JIT/GC/宿主调度波动；不是 Unity 性能。

| 地图 | C道具数量范围 | 平均 | 规划中位ms | 最大ms | 最大顶点 |
|---|---|---|---|---|---|
| 36 | 36–36 | 36.0 | 1.835 | 25.216 | 12000 |
| 50 | 40–48 | 46.8 | 2.877 | 7.525 | 14136 |
| 72 | 49–64 | 55.1 | 5.398 | 9.202 | 17256 |

每道具1 Mesh/Renderer；同时共享1 Material，0纹理。默认最多64 Renderer、24000顶点，不含建筑。Geometry.DecorationBuildMilliseconds 供实际 Unity 读取装饰规划+实例化成本；View.Count/VertexCount 与 Unity Profiler 可核对。尚无真实 FPS、GPU耗时或原生显存数据。

| Size/Seed | 道具 | 黑板 | 门牌 |
|---|---|---|---|
| 36/1908776287 | 36 | 2 | 4 |
| 36/3796174271 | 36 | 2 | 1 |
| 36/4159992305 | 36 | 3 | 0 |
| 36/1150508477 | 36 | 1 | 0 |
| 36/1483504453 | 36 | 4 | 1 |
| 36/672368043 | 36 | 0 | 0 |
| 36/1968272180 | 36 | 3 | 2 |
| 36/1348277520 | 36 | 2 | 3 |
| 36/3441081158 | 36 | 1 | 1 |
| 36/2796210413 | 36 | 2 | 0 |
| 50/3785358400 | 48 | 5 | 4 |
| 50/2502877390 | 48 | 2 | 2 |
| 50/474753180 | 45 | 1 | 2 |
| 50/779709637 | 48 | 3 | 2 |
| 50/3235421126 | 40 | 0 | 0 |
| 50/317089695 | 48 | 2 | 0 |
| 50/184078831 | 48 | 1 | 1 |
| 50/2037198181 | 48 | 1 | 2 |
| 50/2051476960 | 47 | 3 | 1 |
| 50/1076344095 | 48 | 4 | 3 |
| 72/607727843 | 64 | 12 | 12 |
| 72/3704617479 | 54 | 5 | 1 |
| 72/1235008246 | 49 | 3 | 3 |
| 72/1556150079 | 53 | 4 | 1 |
| 72/502563981 | 50 | 3 | 2 |
| 72/2921199537 | 60 | 8 | 4 |
| 72/2630916504 | 55 | 4 | 3 |
| 72/1169011962 | 60 | 6 | 6 |
| 72/2385038841 | 53 | 3 | 2 |
| 72/840118659 | 53 | 3 | 2 |

## 六个重点 Seed

- 36/672368043、50/3235421126：均无黑板/门牌，用公共学校标志补学校语汇，不伪造入口。
- 36/1150508477：黑板只来自单独合格区，大片待定区仍使用公共标志。
- 50/317089695、72/840118659：复合区域不会放黑板；其它独立可靠小区域允许黑板，不能把“整张图有复合区”误解成整图不得有教室。
- 72/607727843：12个黑板、12个门牌；受每类别上限限制，未装饰每个可用教室。因窗口/灯具、连续墙宽、间距或预算拒绝的数量见各 `-rejections.txt`，没有强塞。

以下六张均是 **CPU俯视规划叠加，不是游戏截图**；绿为黑板，橙为其它标志。CSV提供每件区域ID、姿态和理由，SVG可悬停查看类型。

![CPU 36-672368043](school-placement/36-672368043.png)

![CPU 50-3235421126](school-placement/50-3235421126.png)

![CPU 36-1150508477](school-placement/36-1150508477.png)

![CPU 50-317089695](school-placement/50-317089695.png)

![CPU 72-840118659](school-placement/72-840118659.png)

![CPU 72-607727843](school-placement/72-607727843.png)

## Unity 验证、截图及可复现工具

1. 打开指定分支，在正式Run或训练中确认左下 WallOnly 数量非零且能看到道具。F3指定重点Seed和地图尺寸；切换比例进行同Seed重建。
2. EditMode 菜单 `Tools > Haunted School > Phase 4 audit 30 seeds` 重新生成原生对象检查、CSV、31张SVG及规划机位，输出 `Artifacts/SchoolPlacement`。不要在有存活 Gallery 物件时运行隔离测试。
3. 菜单 `Phase 4 capture current PlayMode GameView`：保存真实运行GameView PNG与Seed、Profile、模式、玩家机位、相机旋转/FOV、Unity版本JSON。截图为排队捕获，需让游戏继续渲染至少一帧。
4. 菜单 `Phase 4 capture six reproducible PlayMode views`：当前地图选择6个对道具有直线视线的机位，暂停时间推进，逐机位采集真实GameView，然后恢复玩家姿态与时间。每个重点Seed分别运行，足够得到至少6组Seed截图。该菜单尚未在原生Editor执行，首轮请确认暂停状态、截图落盘与恢复行为。
5. 每Seed的 `-cameras.csv` 提供至多6个坐标/朝向，FOV保持原72水平。至少两组在同机位比较 Off/WallOnly，切换会重启战斗。捕获前关闭暂停/标题遮罩，确认PNG内容与JSON匹配。
6. 用Unity Profiler记录上述Seed的装饰构建时间、Renderer/Mesh/Material/纹理与20次重建后计数；实际移动、冲刺、爆头、弹幕、Boss回归及20Seed人工辨识仍待完成。

无Unity复现：安装Mono后 `bash Tools/SchoolPlacement/run_host.sh`；输出到 Artifacts/SchoolPlacementHost。Python Pillow工具 `python Tools/SchoolPlacement/render_overlays.py` 生成六张CPU叠加。CompatibilityHost.cs 是假Unity API，不可用于声称Shader或原生生命周期通过。

## 文件与审查重点

修改：HellSchoolGeometry.cs（创建/释放/安全回退）、HellGameBootstrap.cs（非占键调试按钮）。新增：HellSchoolPropPlacementPlan.cs（配置、只读布局、规划器）、HellSchoolPropPlacementView.cs（实例所有权）、HellSchoolPlacementDiagnostics.cs、HellSchoolPlacementCapture.cs 及对应meta；Tools/SchoolPlacement；本报告与docs/school-placement。

重点审查：实际URP渲染和浅浮雕深度偏移；角落/窗框/门框外包围保守程度；RoomPlate的门位邻近规则；屏幕空间标志大小及GUI按钮位置；批量截图暂停/恢复；无碰撞视觉层在贴墙战斗中的表现；Profiler实测与原生资源释放。功能主题尚简洁，不包含书写内容、异常房号或动态事件。Phase 5 可读取 RegionId、Kind、Reason 和可靠教室/门位来源，不能把普通公共标志当作正式教室证据。
