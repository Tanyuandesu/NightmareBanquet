# 《他人即地狱》Phase 5.3：真实实时灯光、投射阴影与 2D 角色落地软阴影

> **用户明确改正原计划：下一步不是 Phase 6 性能收尾，而是把 Phase 5.2 未实现的三项真正实现。**
>
> 推荐执行：**ChatGPT Work / GPT-6.1 Sol High（高）**。
>
> 仓库：`Tanyuandesu/TaninSokuJigoku`；唯一工作分支：`feat/procedural-haunted-school-v1`。
>
> 本文写入前 HEAD 为 `ed048864f24f063ad2a933f49410a56046e113ed`。动手前核对当前分支最新 HEAD，先完整阅读 `AGENTS.md`、本任务书、相关源代码；不要覆盖已完成的热修。仅向该分支提交，不合并 main，**本轮不得开始 Phase 6**。

## 0. 用户的三条硬要求：必须实现，而非模拟图示

1. **真正的投射阴影**：物体及建筑能阻挡实际灯光，影子落在地面、墙面等接收表面，并随真实光源/遮挡体变化。不能用 AO 假阴影、静态渐变暗斑或单纯的屏幕暗化充数。
2. **2D 角色在地面投下阴影**：PixelLab 学生、回退精灵、Rusher、Boss 移动/攻击/转身时有与实时灯位相关的投影。至少实现能反映身体外轮廓与姿势的 alpha-clipped 阴影，不以固定黑色椭圆或始终跟着相机旋转的贴片假装真实阴影。独立武器按轮廓与性能权衡纳入，尤其验证拳头、狼牙棒、扩音器、魔法书。
3. **真正的实时灯光及柔和阴影**：真实 Light 影响墙/地/顶与角色/道具；在局部可见的灯下，光源位置、亮度、方向与投影边缘有关联；可切换硬/软阴影清晰比较，E1 灯管失常时发光灯管、实际光照与阴影共同变化。

验收必须在 **Unity 6.0.61f1 / URP 17.0.4 / Windows D3D11** 原生 Editor GameView 及 Windows Build 中显示真实效果。宿主模拟仅支持有限逻辑验证，不能用来宣称真实 GPU 阴影完成。

## 1. 当前确切现状（已从仓库核实）

- `Assets/Settings/PC_RPAsset.asset` 中 `m_MainLightShadowsSupported: 1`、`m_AdditionalLightsShadowSupported` 对应实际字段 `m_AdditionalLightShadowsSupported: 1`、`m_SoftShadowsSupported: 1`；`m_AdditionalLightsRenderingMode: 1`、每物体最多 4 附加灯。**这只是 URP Asset 支持开关，不代表项目目前真的渲染了阴影**；检查运行时所用 Pipeline Asset、Quality 覆盖、Shader variant stripping 与 Player 编译。
- `Assets/Settings/PC_Renderer.asset` 是 **3D Universal Renderer**（而非 2D Renderer），虽已有 SSAO Feature，但它不能替代投射阴影。**不要使用专门针对 2D Renderer 的 `ShadowCaster2D` 来声称成功。**
- `HellSchoolArchitecture.cs` 的每个 Chunk Renderer 当前 `shadowCastingMode=Off`、`receiveShadows=false`；`HellSchoolPropInstance` 同样关闭投射与接收。
- `HellSchoolArchitectureLighting.shader` / `HellSchoolPropsLighting.shader` 是 `SRPDefaultUnlit`，基于 `HellSchoolLighting.hlsl` 的 CPU 烘焙二维 RGBA 光场，不接收实际 URP Light/Shadow Map。并未实现 URP 的 `ShadowCaster` Pass。
- `HellStudentSpriteVisual.CreateLayer` 使用 `Universal Render Pipeline/Unlit` + AlphaTest，绑定现有 `HellSchoolActorLighting` 用 PropertyBlock 改色。其他 `HellEnemyPixelVisual`、`HellRusherVisual`、`HellBossVisual` 的可见层亦需检查是否需要独立 ShadowCaster。角色是面向相机的 **3D billboard Mesh**，非标准 2D Renderer。
- `HellSchoolArchitecturePlan.Lamps` 给出学校灯位、方向、所属格子，可用来从**已经存在的灯**决定真正的灯源；`HellMapGenerator` authoritative wall/grid 与 Geometry 中的碰撞 Cube、Architecture Plan.Surfaces 可为影子遮挡依据。
- 用户已选择四档中第 4 个按钮 `C Dramatic`。该模式已由 commit `1e2c8155` 设置为正式默认。**不能用无阴影的 Baseline 或整体调亮替代用户选择。**
- 曾在本机出现 Shader 编译红屏及 100 MB 日志：HLSL `sample` / `point` 保留字（`40458182` / `402d47c` 修复），ActorLighting 字段初始化 `new MaterialPropertyBlock()` 导致每帧大量异常（`2310253` 修复）。后续绝不能复发。

## 2. 实施方案：有预算的真正 3D URP 实时灯光 + 阴影

**必须有真正运行中的 Unity `Light` (Spot 或 Point，按测量选更合适的方式)，实时阴影 Map 或 URP 等效 GPU Shadow Map。** 允许与 Phase 5.2 的预计算光场混用形成风格化混合方案，但混合后的可见阴影必须真实响应光源及遮挡体，不能最后退化成贴片。

### 2.1 灯源池与位置

- 优先将已有 `HellSchoolArchitecturePlan.Lamps` 映射为**有限个活动的局部 realtime lights**。禁止 72x72 地图每一盏灯永久携带一张 Shadow Map。
- 可先测试同时 1–2 盏带阴影局部灯，再在 36/50/72 与 4/10/20 敌人条件下依据 Profiler 提升上限（建议初版同时不超过 4 盏投影灯、近视范围启用，具体数值需实测）。其他灯继续由用户认可的 C Dramatic 预计算光场维持常态基础氛围。
- 要求真实灯光与物理灯管视觉中心对应，优先点亮玩家所在房间/近处走廊段及画面实际看得到的灯；用距离+可见性+轻度滞回选择，避免玩家在格边界走动时频繁跳灯、硬阴影闪现。活动灯不能跟随玩家相机位置，而应留在世界里的既有灯位。
- 切换活动灯时渐变强度但不改变世界坐标；软阴影的体积、方向与地面光池对应。需要避免预计算光场 + 真实光源双倍叠加造成过曝，设计明确合成权重：`ambient/style baseline + local real direct + shadow attenuation`。
- E1 动态灯异常应直接驱动对应实际 Light 强度与局部照度，不可仅压暗一个贴片。E2 可以维持现有不合理的独立移动阴影，但需解释与真实阴影层不同。

### 2.2 建筑遮挡体 / shadow caster

- 墙体、门框、真实的学校结构应有与实际建筑网格对齐的 ShadowCaster。不得使用不透明的整片外墙把灯光错误挡在其背后，需核对正反面/Quad 绕序、深度与细薄墙的偏差。
- 现有墙体主要是若干**视觉四边形**，不是封闭实体。优先采用**独立的、可合批的、无 Collider 的 ShadowCaster-only 代理几何**来代表实墙/墙厚；代理要严格遵照 authoritative map wall grid / 建筑 Surface，允许对明显会漏光的区块合并构面，不能新生成可碰撞墙或改变寻路。
- 禁止把全部 `SchoolChunk` 设为 Cast Shadows On 却没有相应 `ShadowCaster` Pass 和光照/接收器；必须验证真实 Shadow Map 中可见几何。
- 通过墙/地/顶的接收材质明确接收真实阴影：可以扩展现有 URP 自定义 School Shader 以支持 URP Additional Lights Shadows + SoftShadows，或构建受控材质分层。保持 Paint Atlas、Linoleum、天花纹理、Fog、低解析色调、Chunk batching。
- 对可接收阴影的地面、墙面、楼角进行视觉诊断，证明阴影不是纯 SSAO。尤其注意灯靠近天花板下侧，房间顶面可能挡住 Spot Light 的照明范围。
- 属性和是否受光/投影要区分：非碰撞壁挂物可视情况 CastShadow=Off，却仍能 ReceiveShadows；不要用墙体阴影增加虚假物理交互。

### 2.3 2D 角色像素轮廓 ShadowCaster（核心交付）

- **最低可接受**：在实际灯光下，至少一名 PixelLab 角色及一个回退角色使用 alpha-clipped 动画剪影写入真实 Shadow Map，并在对应地板被看见，随角色位置移动，攻/闲动作轮廓变化。
- 正式完成需要覆盖 PixelLab 学生 A–E（8 向）、Rusher/射手回退、Boss，以及独立武器 Overlay 对应的阴影。要优先保住现有分色、面向相机、握点、攻击 Pose 和 Shader Alpha Clip。
- 当前 Billboard 朝向摄像机，直接拿可见 Quad 投射阴影会在转镜头时把影子一起旋转。请实现**独立影子投射 Proxy**或经证明稳定的世界坐标受光轮廓姿态机制：影子投射姿态依据实际光源和角色朝向/动画，而不是仅由玩家 Camera 控制；其透明裁剪使用当前有效帧 UV/Texture、形体比例，与可见层状态同步。
- 阴影代理必须**只参与 ShadowCaster Pass、不出现在 Color Pass**，不得成为额外显示的敌人、可射击对象或带 Collider/导航/物理的实体。不能新增假的命中框或干扰敌人渲染深度。
- 独立武器书本/狼牙棒可根据实际性能选择单独 proxy 或轮廓合成，但**必须真实跟随出手动作**；不要用一张固定形状的圆斑代替人物动态剪影。
- 对 Boss 可增加独立更清楚的轮廓，但别让阴影抢过紫色弹幕/魔炮警告；远距离至少保留简单接触软阴影辅助（可选），但真正的投射不能缺席。
- 角色相关 MaterialPropertyBlock 不覆盖现有受击 tint、透明边缘、武器动作贴图更新，也不能用 native 物件字段初始化引起旧异常。

### 2.4 柔和阴影必须是显式可验证的 GPU 结果

- 使用 URP PC Asset 支持的 Soft Shadows，并确保 Shader variants 不被 Strip；需要在 Custom Shader 引入 URP Lighting/shadow sampling、主光/附加光 shadow keywords，AlphaTest 阴影通道正确。
- 有 `RealTime Shadows = Off / Hard / Soft` 对照开关，**固定同 Seed、同相机与灯位**，三种模式应明显有差异。软阴影应有可见半影与适当柔度；用 PC/Windows Build 的同位截图验证。
- 不在整张地图大范围开启所有灯的阴影以获取画面效果；接受非常有限的实时可见阴影投射，其他区域由已认可的 C Dramatic 基础光影维持。**不要把 Soft 实现成在目标贴一张永久模糊的黑贴片。**
- 灯有活动预算、Shadow Distance、bias/normalBias、resolution tier、shadow strength 等可调整参数；关注 shadow acne、peter panning、穿墙漏光、地面漂浮阴影。

## 3. 强制执行顺序：先拿到最小真效果，再扩展

### Milestone A：一个真实灯光、一片真实墙体阴影

先在原地图里选定一处可信灯位，在正式 PlayMode：
1. 放一个 Unity `Light`（Spot/Point）并让该光源通过真实 Shader 照亮地面、墙和门框；
2. 把地图真实墙/遮挡 proxy 接入 URP ShadowCaster；
3. 让墙影落在真实地板，并因灯位/阴影开关变化而改变。
4. 实际 Unity GameView 有「阴影 OFF / HARD / SOFT」同位截图；无此证据不得进入 Milestone B。
5. D3D11 Shader 0 compile errors，正式 Run 不再红紫屏；不能用 CPU 示意图冒充。

### Milestone B：一名 2D 敌人的真实投影

在同一区域放一名已有 PixelLab 2D 敌人：
1. 身体与影子同频移动；
2. 有至少 Idle/Walk/Attack 两类动作轮廓影响投影；
3. 镜头转动时影子**不跟着摄像机整体转**；
4. 与真实灯位方向/强度/距离对应，关闭 Shadow 时消失；
5. Shadow proxy 不挡玩家的射线/子弹、不影响 AI/NavMesh/伤害/碰撞；
6. 最少三组真实 GameView「本体/影子/变化」对照。
7. 无此证据不得宣称“2D 角色落地真实阴影已完成”。

### Milestone C：扩展到随机校舍与全部人物

- 可移动、按距离/可见性挑选活动投影灯；不同 Room/Corridor 中不穿墙。
- 影子移动真实受光：范围内可见、范围外淡出；相邻活跃光源边界不会频繁跳闪。
- 跟随 PixelLab 不同角色/武器类型及 Boss，保持战斗反馈。
- Phase 5.1 E1 灯光失常实际影响投影/灯池/2D 受光。照明默认保持 C Dramatic；动态异常仍极稀少。

### Milestone D：实机性能与稳定性

- 先测一灯、两灯、最多四灯，确定性能和能接受的 shadow caster 数量；严禁先全图启用再反向削弱美术。
- `36 / 50 / 72` 三种地图尺寸 × 正式 4/10/20 敌 × 无阴影/硬阴影/软阴影，在相同 Seed/FOV/分辨率下用真实 Unity Profiler、Frame Debugger 或 Windows Build 测 CPU/GPU ms、SetPass/DrawCalls、shadow atlas、GC Alloc、显存/内存增量以及平均 FPS/1% low。输出可复测方法。
- 640×360 实际显示作为艺术/性能主目标，Windows D3D11 玩家端也要测，不能用 EditMode CPU 算法时间宣称 FPS。
- 正式 30 Seed（36/50/72各10）几何与灯位安全测试、20 次 R/T/返回标题/训练/比例切换的创建释放，无旧 Light、Shadow Proxy、Mesh、Material 残留；默认 Lighting C 不回退，也不能覆盖 Phase 4.1 道具、Phase 5 静态异常、Phase 5.1 动态异常。
- 错误回归：Shader 保留字/ShadowCaster Pass/variant、ActorLighting Awake、PropertyBlock 及 PixelLab UV/alpha test；**不得让 Unity Console 再刷到 100 MB**。
- 若无 Unity Editor 原生环境，提供用户可一键运行的 Editor 纵切片测试工具、真实执行步骤与准确未测清单；**不得宣称已经实现并通过真实投射阴影的视觉验收**。

## 4. 对照档与用户操作

- F3 / Editor Lab 保留原 Lighting `Baseline/A/B/C`、Proportion C、Dynamic LOW/OFF、SCHOOL INFO 和 Decor 模式，添加**独立的实时阴影开关**，建议 `Realtime Shadows OFF/HARD/SOFT`；避免 4 级 Lighting 与 Shadow Mode 混淆。
- 用户选择的正式场景默认 **Lighting C Dramatic + Realtime Shadow Soft**，但仅在 Milestone A/B 真实跑通且有安全回退时作为正式功能启用；开发测试初期可以默认 OFF 确保可玩。
- 灯强度变化应在角色脚下影子、墙体结构影子与地板光池形成因果。Shadow OFF 后，空间基础模拟光场仍然存在，不得黑屏。
- 不修改现有世界观文案、不改地图拓扑 XZ、MapGenerator、导航、敌方刷新/HP、角色 hitbox、武器弹道/伤害/动画帧、Boss 行为及 UI 其他按键。
- 正式输出仅承认原生 Unity 视频/截图有说服力；开发 CPU 光场分布图不可替代。

## 5. 交付

全部修改提交到现有 `feat/procedural-haunted-school-v1`，不 merge main，不开 Phase 6：

1. Commit SHA、文件变动、关键 URP/Shader Pass/光源/Proxy 架构；
2. Milestone A、B、C、D 的通过/失败/未测情况与实机证据；
3. 同机位「OFF/HARD/SOFT」与「角色 idle/walk/attack 真实影子」截图或短视频；从实际 GameView 导出；
4. 渲染管线 Shader、Soft Shadow 在 Editor 与 Windows Player 中可运行的证据，零阻断错误；
5. 30 Seed/20轮资源生命周期/不同敌人数量的性能数据及回归；
6. 动态异动 E1 与真实光场联动的正常/异动/恢复画面；
7. 公开真实局限：局部灯光预算、哪些角色无法实时影子、光照/阴影回退条件，禁止把没完成的部分宣称完成；
8. 用户能直接运行并切换阴影模式的准确操作说明；
9. **停止在可玩、可切换、供用户实际验收真实阴影的状态**。只有用户接受后才继续 Phase 6。

### 参考：Unity 官方技术接口（根据本工程 URP 17 核实）

- [Unity 6 URP Custom Shaders shadows](https://docs.unity.cn/6000.2/Documentation/Manual/urp/use-built-in-shader-methods-shadows.html)（示例包含 `_ADDITIONAL_LIGHT_SHADOWS`、`Lighting.hlsl`，并明确需要 `ShadowCaster` Pass）。
- [Unity 6 URP Asset shadow settings](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/urp-reference/universalrp-asset)。
- [Unity 6 URP Light component](https://docs.unity.cn/6000.0/Documentation/Manual/urp/light-component.html)。

谨记：**真正的成功不是 Console 0 错误，也不是光影数值有变化，而是实体遮光、2D 人物轮廓阴影与实时软边投射肉眼成立。**
