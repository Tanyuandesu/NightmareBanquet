# 《他人即地狱》Phase 5.3 / Milestone C：全校舍可探索区域动态实时灯光与阴影

> **本阶段请直接实施可玩代码，不要只提交计划。** 建议交给 ChatGPT Work / GPT-6.1 Sol High（高）。
>
> Repo：`Tanyuandesu/TaninSokuJigoku`；唯一工作分支：`feat/procedural-haunted-school-v1`。
>
> 写此文档前 HEAD 是 `cbf4b424d8b65a2dcb6d844ff1f8e558eba55c36`。动工前查最新 HEAD，完整阅读 `AGENTS.md`、`docs/haunted-school-phase5-3-real-time-shadows.md`、`docs/haunted-school-phase5-3b-actor-shadows.md`、`docs/school-realtime-shadows/actor-shadows.md` 与实际 C# / Shader。所有修改提交当前分支，**不 merge main，不进入 Phase 6**。
>
> **用户已验收** Phase 5.3 A 单灯墙体真实投影，以及 B 的 PixelLab 身体、狼牙棒 Walk/Attack Alpha ShadowCaster 投影，并认可当前视觉表现。Issue #2 已按用户决定作为非阻断历史观察关闭（非“代码已修复”）。**不要重开反复对比同一局部测试，也不要以它作为 C 的阻断项；只处理新阶段真实可复现问题。**

## 一、用户真正要看到的结果

用户正常开始一场游戏，**不需按 F3 或 START PILOT**，从出生点沿走廊走动、转角、进入教室或交叉空间时，眼前会持续出现真正的灯下受光、实体墙影、2D 角色和独立武器动态轮廓投影及柔和阴影。角色与真实灯光保持世界坐标因果，转动摄像机不会使影子跟着乱转。

校舍数十盏视觉灯管仍由 **Phase 5.2 已认可的 Lighting C Dramatic** 维持整体明暗空间节奏；只将**玩家附近、确实有视觉贡献的少量灯**升级为真实 Unity URP Point/Spot Light + Shadow Map。**不允许在全图开几十盏带阴影 Point Light**，也不能只把单灯 Pilot 的位置改为跟随玩家，制造“手电筒效应”。

必须保留 FPS 战斗辨识度：敌人、独立武器、蓝/黄弹、紫弹/Boss 魔炮、红近战弧、受击反馈不能被阴影吞掉。玩家认可的 C Dramatic 氛围不许通过整体调亮或回退到 Baseline 消失。

## 二、现有工程真实接口和集成边界

经过仓库核实：

- `HellSchoolArchitecturePlan.Lamps` 包含每个稳定的 `HellSchoolLampSite { Cell, Center, AlongX, IsCorridor }`；`HellSchoolShadowPilot` 的灯高来自 `lamp.Center - Vector3.up * .065f`，`HellSchoolShadowPilotPlan.Range=4.5f`；建筑比例由 `HellRuntimeProportions.Profile` 统一决定。**灯位必须来自 Lamps，不得凭空用玩家 transform 当灯源。**
- `HellSchoolShadowPilot.Create` 先验证 `PC_RPAsset`、创建一盏 `LightType.Point`、局部墙与门框 ShadowCaster 代理（`ShadowsOnly`），再 `architecture.SetPilotReceiver(receiverShader)`；这是 A/B 的**固定单灯诊断路径**，必须继续保留。
- `HellSchoolArchitecture.SetPilotReceiver(Shader)` 会为三种表面材质复制 receiver materials 并切换已合批 Chunk Renderer 的 `receiveShadows`。**不能同时让正常 C 与 Pilot 各自争抢 `SetPilotReceiver`**。应统一环境受光 Material 生命周期，或进入 Pilot 时暂停 C 并完整恢复。
- `HellSchoolShadowPilotReceiver.shader` 的 `GetAdditionalLight`、`shadowAttenuation` 与 C Dramatic stylized field 合成已经在 A/B 原生证明可用。**多灯会使 `directColor` 求和增亮，请重新规范化/封顶重叠灯贡献**，同时保留阴影和大面积色阶；不能任由覆盖区过曝。
- `HellSchoolActorShadowCaster.TryGet` 当前硬编码 `HellSchoolShadowPilot.Active?.ActorShadows`；`HellStudentSpriteVisual.SubmitShadows` 一次只向一盏灯提交；回退 `HellEnemyPixelVisual` / `HellRusherVisual` / `HellBossVisual` 通过 `SubmitFallback`。正式 C **必须让单个敌人针对不同活动灯的 Shadow Map 分别提交合适的朝灯轮廓**，不能共享一个以玩家镜头为朝向的代理，也不能简单用一个指向最近灯的 Sprite 代理去给其他方向的灯投影。
- `HellSchoolActorShadowCaster` 已有每灯自身 `Dictionary<MeshRenderer,Layer>`、共享 Quad、共享 Shader Material 与 PropertyBlock、`Submit`、`Forget`、`Clear` 资源机制；合理复用/抽象成多灯 provider，不必推翻当前 Alpha ShadowCaster。
- `HellSchoolGeometry` 管理 `Architecture`、`Lighting`、`Dynamic`、`ShadowPilot`、根对象的 Build / Release；`HellGameBootstrap.Update` 每帧知道 `player`、`run`、`school.IsTraining`、`HellGameFlow.IsPlaying`、`HellTunePanel.IsOpen` 等状态。**C 的 active realtime lights 只在正式 Run 存在，Title/Training/Preview 没有 C 灯影。** Restart/地图重新生成必须马上禁用旧 Light/Shadow-only Proxy，不能等待帧末还让旧场景照新地图。
- `HellSchoolDynamicAnomalyView.Clock.Current`、`Clock.Strength` 可得到动态 E1/Hesitation 的 **`HellSchoolDynamicSite.Cell`**，精确匹配 `Lamps.Cell`。Phase 5.1 E1 应同步控制对应实时 Light 的亮度/阴影，不能只控制 C CPU light field；事件仍克制稀少。
- 既有 HLSL `sample` / `point` 保留字红屏和 `MaterialPropertyBlock` 字段构造期例外曾造成 100MB 日志。严禁复发。
- 正式环境运行 Unity **6000.0.61f1、URP 17.0.4、Windows D3D11**。不能只用 Mono 兼容宿主宣称 GPU/性能达标。

## 三、具体架构：局部动态光源调度（而不是全图烘焙或“永远一盏”）

推荐创建 `HellSchoolRealtimeShadowController`（或同等清楚的结构），**与 A/B 的 opt-in `HellSchoolShadowPilot` 分离**。

### C1：可以在正式游戏行走的最小纵切片

1. 直接从地图 Lamps 选出离玩家当前位置合理最近且在可视/同房或走廊区域的合法灯；创建第一盏真实实时投影灯，真实墙/门框 ShadowCaster 与角色动态投影生效。**这个灯固定在世界既有灯管下，不跟随相机移动。**
2. 玩家从一段走廊走到下一段时，能自动换到另一盏实灯。采用可重现的空间排序、最小驻留时间和距离滞回（例如候选比现有灯明显更有贡献才换），避免格子边缘频繁开关与影子瞬移。
3. 环境 Chunk 使用支持 URP Additional Lights Shadows 的 receiver Shader，配合原 C Dramatic 光场。未被活动光源覆盖的区域仍保持 Phase 5.2 的视觉基底。
4. 独立的 C 运行期开关 `Realtime Shadows OFF/HARD/SOFT` 可在 F3 原地对比，OFF 必须只关闭真实局部灯影，**不关闭 C Dramatic**。调试按钮与 A Pilot 的开关互不混淆。
5. C1 先在原生 Unity 里实测玩家跨过两处真实灯位，前后两段都出现真实投射。**C1 没有可见效果，不得直接堆 4 灯+20 敌后声称 C 完成。**

### C2：有预算的重叠灯与无闪跳交接

- 推荐先测 **2 盏有 Shadow Map 的灯**，性能允许再试最多 3，必要时第三盏仅提供无阴影的 Direct Light。Point Light 的六面 Shadow Map 是成本来源，不是免费效果。
- 每 `0.2–0.4` 秒（或玩家跨足够距离）筛选候选灯；只计算附近有限半径。候选优先**同一区域、位于前方/画面可见、较近**，再考虑稳定排序；排序中的随机 tie-break 必须受 Seed 决定，不与战斗 RNG 共用。
- 灯位变更采用 `fade in / fade out` 或保留旧灯直至新灯已渲染，避免瞬间明暗闪动；不要频繁创建/销毁 Light、Material、Mesh、Texture，每灯槽可池化。活动的灯必须保持原位置，不可悄悄挪到玩家身边。
- 局部墙/门框 ShadowCaster 代理从 authoritative map 和 `ArchitecturePlan.Surfaces` 构建，无 Collider，按 lamp/区域缓存或有限重建，更新时不每帧扫描整个 72×72 地图；房间交界不得穿墙漏光或错误把门洞封死。
- 注意真实墙影与已认可的模拟光场叠加；没有光照相位不该因新灯进入而整个场景统一变白，重叠区避免超曝/光污染。
- 如使用脚本调 Additional Light 的渲染距离和 `LightShadows.Soft`，必须检查 URP Quality Asset 启用的 shadow atlas/variant 与每物体附加灯上限，不可默认为任意多灯都能投影。

### C3：所有活动灯下的真实 2D 人物投影与 E1 异常

- `HellSchoolActorShadowCaster` 的每灯资源隔离：一个灯槽一个 Alpha ShadowCaster Manager，来源 Renderer 可以向范围内的多个灯 Manager 分别提交。不能用 `static Active` 只返回一盏试验灯。
- `HellStudentSpriteVisual`、`HellEnemyPixelVisual`、`HellRusherVisual`、`HellBossVisual` 同步 actor/source/Texture/UV、当前 Idle/Walk/Attack、书本开闭、独立狼牙棒/扩音器、Boss 特效图；各灯按自己相对世界位置计算稳定影子姿态。灯变化不影响相机朝向可见角色的动画、角色比例或武器附着点。
- 当一个敌人恰好落在两盏灯交界区域，允许两套**因光源位置不同而方向不同**的阴影，强度由对应灯光分别决定。离开灯范围后应回收代理；死亡隐藏立即取消。
- 玩家旋转相机，角色的同一灯投影世界朝向不应随转头改变。切灯无创建额外 Hitbox / Collider，不影响 AI/LOS/伤害/导航、弹幕可读。
- E1 当前 `HellSchoolDynamicSite.Kind==Hesitation` 且 `Cell` 匹配活动灯时，同步降低真实 `Light.intensity`（和相关阴影贡献），恢复时渐变回原值；若不是活动灯，照旧更新预计算光场，未来进入时状态应一致。动态关掉时不影响基础 C 实灯。
- E2 维持既有诡异阴影行为，不能与真实 ShadowCaster 混淆或突然占满屏幕。不要增加异常触发频率。

### C4：真实压力、Shader 与视觉回归

使用固定 **36、50、72** 地图，正式 Proportion C / Lighting C；至少 30 Seed（每尺寸 10），验证灯位筛选和地图切换；至少 20 次新局/重开/标题/训练切换的 Light、Shadow Proxy、Material、Mesh、Texture 资源生命周期。
- 近战 4、10、20 敌，加 Boss 与弹幕压力；原生 Profiler 记录 CPU/GPU ms、阴影 Atlas 绘制、ShadowCaster DrawCalls、GC Alloc/frame、1% low FPS、内存。**明确实际同时活跃的投影灯数和人物代理数**；不能把 20 个敌人不在灯范围内冒称做了 20 人阴影压力测试。
- **640×360 是最终视觉目标**；另记录开发者常用 GameView 分辨率，以验证性能/画面尺度。若实测不能稳定 60fps，局部降 Shadow atlas 分辨率/活动灯预算优先，而不是取消 user-approved C Dramatic。
- Shader 编译/切换 C OFF/HARD/SOFT、Pilot ON/OFF、10 次 Player 地图重生、Proportion Original/A/C 回归、训练模式、正式 Easy/Normal/Hard、死亡/重开/标题。进入任何模式不得黑屏、洋红/红屏、Console Exception 雪崩。
- Windows Development Build + Editor **真实 URP 17/D3D11 截图**：每个 Seed 同机位 OFF / HARD / SOFT；至少两条不同区域的走廊移动（两盏灯接力），进入教室与转角，角色/独立武器双灯的阴影，E1 正常/变暗/恢复，以及 Frame Debugger 对照。
- Work 主机如果没有 Unity 原生环境，必须提供**可在用户电脑里一键运行的原生 Editor/PlayMode 漫游截图库和 Perf 采样工具**，报告 `not tested on Unity`，不能用 CPU 算法图冒充。

## 四、A/B 的保留和系统冲突解决

1. **保留 Milestone A/B 单灯 Pilot 完整路径**（`Tools/Haunted School/Phase 5.3B Capture student/Bat`，`HARD/ SOFT`，`Shadow-WALL-ONLY` 等），不能删它作为“简化”。
2. 正式动态 C 与测试 Pilot **不能抢占同一套 material receiver**。建议正常 C 时使用正式 receiver；按 F3 `START PILOT` / 原有 Capture 时**临时暂停 C 的活动灯及相应代理**，启用现有 Pilot；`END PILOT` / 测试捕图完成后恢复正式 C，若失败则安全恢复原材质和光照，不留一盏重复灯。
3. 现有 capture 工具会在 `Capture()` 中暂时调用 `geometry.StartShadowPilot()` 并在结束时还原，必须能正确挂起/恢复 C，不能因为测试脚本造成在 Title 或 Training 漏灯。
4. 多灯 ShadowCaster Provider 接口设计时，确保单灯 Pilot 仍可调用原有 `HellSchoolActorShadowCaster.TryGet`，可以做薄适配，但不要仅靠将 `Pilot.Active` 伪造成动态 Controller。
5. 在 F3 明确显示 `RT SHADOWS: OFF/HARD/SOFT` 和 `ACTIVE LIGHTS n/m`，并显示当前 FPS/Proxy count 的诊断选项；不覆盖原本 F3 及战斗按键。
6. 进入 C 正式运行时，建议默认 **SOFT**，允许用户 OFF/HARD 比较；如底层 Pipeline 不支持或 Shader 丢失，退回安全的 C Dramatic 假光照并仅发一次可定位的警告，不要刷屏。

## 五、执行顺序和停点

1. **C1 先交可玩纵切片**：正常正式 Run 中，玩家从第 1 盏灯走到第 2 盏灯，墙体/2D 人物真实投影连续可见；保留 Pilot。原生单次 Unity 手工验收，否则标为未通过。
2. **C2 稳定的两灯交接**：有滞回、不乱开灯、不重叠过曝；记录 Shadow atlas CPU/GPU 消耗。
3. **C3 角色及异常完整整合**：与 B 的 Alpha Shader/武器同步、E1 一致，正常战斗可用。
4. **C4 30 Seed / 20 生命周期 / Windows Build 压测**：性能与视觉证据齐全，交付用户选择是否最终默认 SOFT 及性能预算。未获用户通过不得擅自进入 Phase 6。

## 六、交付格式

提交所有已实装代码到 `feat/procedural-haunted-school-v1`，每个 Checkpoint 提交明确的 Commit；最后列：

- 代码架构与保留 A/B 兼容策略、动态光源实际活动上限、是否创建 Shadow Map 和投影代理；
- C1–C4 的 `PASS/FAIL/UNITY NOT TESTED`，区分 Mono/宿主逻辑与原生 Unity 截图/Profiler/Windows Build；
- 实际截图/视频/固定 Seed、灯位置、玩家路径、实际同时活动 Shadow Map 数量；
- 哪些角色身体/武器已被原生实机证实会投影，哪些仍只是代码接入；
- 性能数字的机器/版本/图形 API/渲染分辨率/帧数据，**不杜撰**；
- 当前未解决 Bug、Visual Fall-back 触发条件、用户本机可以直接执行的最短验收步骤；
- 本阶段结束停在 **Phase 5.3 C 用户验收**，不 merge，不提前开始 Phase 6。

**成功标准：不靠 F3、不靠摄像机跟随灯。玩家沿每张随机学校地图行动时，都能在附近真实的固定灯位下看到合乎空间逻辑的墙体投影、2D 人物动态轮廓影与有区别的实时软影，且正常战斗仍稳定、清楚。**
