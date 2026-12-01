# 《他人即地狱》Phase 5.3 / Milestone B：2D 角色真实轮廓投影（Actor Silhouette Shadow Casting）

> **本阶段要求直接实施可玩代码，并由用户用 Unity 实机验收；不要只出建议或 CPU 假截图。**
>
> 推荐：GPT-6.1 Sol High / ChatGPT Work。
>
> Repo `Tanyuandesu/TaninSokuJigoku`，branch `feat/procedural-haunted-school-v1`。动工前核对最新 HEAD、完整阅读 `AGENTS.md`、`docs/haunted-school-phase5-3-real-time-shadows.md`、`docs/school-realtime-shadows/README.md` 及下面列出的真实角色脚本。
>
> **上一阶段 A 的用户验收事实**：Windows Unity `6000.0.61f1` / D3D11 / `PC_RPAsset` 已导出 `OFF/HARD/SOFT` 三张同机位截图；50 格地图 Seed `3256626108`，灯位 cell (14,42)，局部墙体投影清晰可见；取样 OFF 阴影点亮度 .341、HARD .154、SOFT .161。用户已确认只有试验灯附近可见更生动的阴影，这是 A 刻意的单灯局部范围，**不要把 B 当作全图实时灯调度**。
>
> 本次 **B 只完成 2D 角色真实动态 ShadowCaster（在已通过的单灯 A Pilot 里）**；并确保可由用户重复验收。B 验收前不开始 C 的全校舍灯源调度、不开始 Phase 6、不 merge main。

## 1. 目标（不可用圆斑假装）

在已有 `HellSchoolShadowPilot` 的**实际 Unity Point Light + URP Additional Light Shadow Map** 路径中：

1. 一名 PixelLab 学生（优先现有正常战斗角色）在地面投出具有**透明裁剪轮廓**的真实阴影，灯光改变位置、开关或阴影模式能改变结果；OFF 应消失，HARD/SOFT 有边缘差异。
2. 角色从 Idle → Walk → Attack 时，影子响应**当前真实动画帧与轮廓**，不能沿用固定站立形状。轮廓根据 alpha，而非方形 quad。
3. 相机水平旋转 90°/180°，不改变影子代理的世界朝向；影子不随玩家镜头摆动。但 8 向 PixelLab 图集的**可见正面与光源视角关系**要有稳定规则，避免简单复用 camera-facing 姿态导致投影抖动。可以用相对于光源的独立动画方向取样，保持攻击南向现有逻辑，必要时明确限制与截图证明。
4. 角色脚步与移动有连续投影；影子的锚点、比例与**正式校舍 Proportion C** 一致，不能浮空、下沉或相距一格；射线/Hitbox/AI/伤害、Sprite 动画、独立武器握点不变。
5. PixelLab **身体与独立武器贴片**的 ShadowCaster 都要与可见主体同步：Bat、Megaphone、Grimoire 等武器检查；Fists、RedPen、Boss 不应凭空投出无形武器贴片影子。
6. 兼容有回退的非 PixelLab：`HellEnemyPixelVisual`、`HellRusherVisual`、`HellBossVisual`。若 B 起步时先做 PixelLab 的纵切片，可以先提交阶段性的可测结果，但**不能将仅一名角色的实验叫作 B 完成**。
7. 敌人死亡/不可见、物件 Disable、切地图/返标题和结束 Pilot 时影子立刻移除；不留下 ShadowCaster 在隐藏地图里，不用额外 Collider，不改变 NavMesh 和游戏玩法。

## 2. 仓库源码中的已核实接口（动手前仍需再确认实时版本）

- `Assets/Scripts/HellSchoolShadowPilot.cs`：Milestone A 的实时 `LightType.Point`，`HellSchoolShadowMode Off/Hard/Soft`，地方墙/门框代理与 `ShadowsOnly` 材质，`StartShadowPilot/StopShadowPilot` 生命周期。
- `Assets/Scripts/HellSchoolGeometry.cs`：`ShadowPilot` 实例与开始/停止，返回标题/Restart/销毁时要配合清理；当前只有单灯 test。
- `Assets/Resources/HellSchoolShadowPilotCaster.shader`：目前只适用不透明墙体，`ShadowCaster` pass 不进行 alpha clip；**人物一定要新增独立 alpha-cutout ShadowCaster Shader，不能直接把这个墙体 Shader 贴到透明人物上**。
- `Assets/Scripts/HellStudentSpriteVisual.cs`：
  - `CreateLayer` 产生 `bodyMesh/bodyQuad/bodyMaterial/bodyRenderer` 与 `weaponMesh/weaponQuad/weaponMaterial/weaponRenderer`，URP Unlit AlphaTest；动画切帧使用 `ShowCell(mesh, row, col, rows)` 写 `mesh.uv`。
  - `LateUpdate` 先让 `billboard.rotation` 朝向玩家相机，再更新 `displayedBodyAtlas`、body/weapon 当前帧 UV，`SetAttackMotion` 更新独立武器的握点与局部变换，之后 `HellEnemyScaleAnchor` 应用比例。
  - `TryGetAnomalyFrame(out Texture2D atlas, out Transform quad, out Vector4 rect, out Vector2 pixels)` 仅提供**当前屏幕可见身体帧**快照（不能直接作为光源视角正确性的充分证据），可用于数据入口但要处理光源/镜头的分离。
  - 角色死亡时 `bodyRenderer.enabled=false` 和 `weaponRenderer.enabled=false`，阴影必须同步消失。
- `HellEnemyPixelVisual`、`HellRusherVisual`、`HellBossVisual`：按各自程序生成人物像素 `Texture2D`、AlphaTest quad、在 `LateUpdate` 朝向玩家后 `Redraw` 写像素；可沿用材质的当前 Texture 内容，但在 Shadow Proxy 上**不能加额外物理、不能触发视觉初始化/伤害判定**。
- `HellSchoolActorLighting.cs` 已修复 MonoBehaviour native Object 的时序问题：`MaterialPropertyBlock` **必须在 Awake/Start/明确合法生命周期建立**，不能字段初始化；B 不可复发 100 MB Editor.log。
- `Assets/Editor/HellSchoolShadowPilotCapture.cs` A 的 D3D11 GameView 截图管道（OFF/HARD/SOFT 与 pose.txt），可以扩展为 B 的有角色同机位对照与动画分帧，不要破坏 A 的原有菜单。
- 正式基础照明 **C Dramatic** 与比例 **Proportion C** 继续默认开启。A 的单灯 Pilot 仍然是**可选测试**，B 不提前默认给所有场景加灯。

## 3. 推荐实装结构（可按原生验证选择等价的正确实现）

### 3.1 共用 Shadow-only 角色代理

- 新增可复用 `HellSchoolActorShadowCaster` 等轻量组件：为每名已在视野/灯内的敌人创建**影子专用 Renderer/Shader Material**；它只向 URP Additional Light Shadow Map 的 `ShadowCaster` pass 写入像素透明轮廓，`ShadowCastingMode.ShadowsOnly`、无颜色 Pass/Collider/Hitbox/AI/导航组件。
- 优先使用 GPU alpha-test `clip(alpha - cutoff)` 与 **真实当前帧 UV/纹理**；Shader 要满足 URP 17 / D3D11 正确的 point-light shadow bias、punctual-light 坐标和 `_CASTING_PUNCTUAL_LIGHT_SHADOW` 变体，必要时复用 A 成功的 `ApplyShadowBias` 和 `ApplyShadowClamping`。
- 材质/网格生命周期明晰：共享 Shader，避免为每帧/每人新建不必要的材质和 Mesh；每帧不能分配 Texture2D、Material、Mesh、Color32 大数组；尽量用已有 atlas 或共享 Mesh 的 UV 拷贝缓存更新。只有更新纹理/帧/灯位时才提交必要属性/数据。
- 建议不让 Proxy 直接挂在相机朝向的 `billboard` Transform 之下。挂到 actor/root 的独立子对象，世界朝向朝**真实选中的灯位**或固定计算的 actor-light 相对方向，姿态不被 Camera Rotation 控制。为保持武器运动，适度复制可见层对人物根的 localPosition/scale/rotation + 当前 UV/Texture，同时**移除 camera-facing 根的世界旋转影响**。
- 使用 `MaterialPropertyBlock` 时不要与 `HellSchoolActorLighting` 覆盖可见层颜色混淆；影子不受 HitFlash/BossBlink 可见颜色影响（以 alpha 轮廓为准）。
- 性能：仅在 Pilot 活跃、对应真实 Light 附近且角色仍活着时启用（按距离/可见性裁剪）。A 原有一灯预算不变。

### 3.2 Sprite 8 向、武器姿势与 fallback

- PixelLab 要对 `Idle/Walk/Attack` 分别验证影子 UV 帧。注意 `bodyMesh.uv` 被 `ShowCell` **按帧修改**，且部分攻击切换到不同 atlas（如 `FingerAttackSouth`）；必须同步纹理与 UV，不可只复制初始化时材质贴图。
- 武器 overlay 使用独立图集或书本开闭图，可能改变 `weaponQuad.localPosition`/`localRotation`/`localScale`，必须同步当前 transform 与纹理。看不见的武器（`weaponRenderer.enabled=false`）不准投影。
- Fallback/Rusher/Boss 的程序纹理每次攻击可能通过 `SetPixels32/Apply` 重绘，影子采样应读其实际共享 texture，不因旧缓存不更新。
- 当 actor/weapon 不可见或死去，关闭 ShadowsOnly Proxy；防止图层/culling mask 或 Renderer Enabled 设置造成透明四边形/隐藏敌人轮廓残留。
- 影子投射 proxy 应不会被正常前向/深度渲染，不产生射线交互、不作为普通可见对象绘制；必要时通过独立 Layer 与光源 Culling Mask 限定，这不能破坏现有 Point Light 对环境的照射。

## 4. 实施停点（严格）

**B1: 最小真实人物阴影（单 PixelLab）**
- 使用 A Pilot 的 50 / Seed 3256626108 灯位 (14,42)，把一名 PixelLab 现有角色放在合法可见格内或 Editor-only Stand-in（不得引入正式战斗判定）。
- 真正 3D URP Shadow Map: OFF 没有角色投影，HARD 有清晰 alpha 人形，SOFT 有柔边；**同时保留墙体既有影子**。
- GPU Frame Debugger 能看到角色 ShadowCaster draw；阴影只在实灯范围有效。
- 固定同镜头、同位置、同灯光截图，并包含角色身体实图。若未获得实际 Unity 原生证据，报告“未测”，不准宣称 B1 已通过。

**B2: 动画与镜头独立**
- Idle/Walk/Attack（至少三类）必须有轮廓区别。相机旋转 90°/180° 影子位置/主轴稳定，不出现相机驱动的异常旋转。
- 同一 Pose 下开/关实际灯影能改变地面角色影子，但不影响可见人物身体、武器动画。
- 禁止仅几何人物方块的影子，禁止圆斑暗贴片。

**B3: 所有角色/独立武器接入**
- 包含 PixelLab（至少实测书本、狼牙棒、拳头各一个）、Fallback shooter、Rusher、Boss。
- 死亡/隐藏/状态变更/切地图/返标题/退出 Play Mode 时即时消除代理；不影响战斗判定、爆头、射击、魔炮与 Boss 技能。

**B4: 资源与 Unity 验收**
- 30 Seed geometry/光源筛选适配、20 次创建/停止/restart/训练/返回标题，无影子对象/贴图/材质/mesh 累积。
- Windows Unity 6 / URP 17 / D3D11：**0 Shader / C# 编译错误，0 例外刷屏**；老 A 捕图仍通过，新增 B 捕图（角色 OFF/HARD/SOFT、Idle/Walk/Attack、镜头旋转）全部在 Unity GameView 可直接生成，输出 seed/FOV/灯位/帧信息。
- 同机位对照至少 2 次不同动画帧，附 Profiler 单灯 + 4/10/20 个角色 ShadowCaster 的 GPU/CPU/DrawCalls/GC（若环境无 Unity，必须写“未测”，交付用户本机的易用测试入口）。不允许 CPU/Mono 数值替代 Unity 照片或性能结果。

## 5. 需要刻意避免的回归

- 不重构 `HellSchoolShadowPilotReceiver.shader` 的 A 受光与墙影，除非有原生错误证据，必要修改应最小化。
- 不更改 `HellMapGenerator`、导航、敌 AI、刷怪、Boss、武器伤害、Hitbox、输入/菜单、角色身高比例、握点、美术资产或术语，不进入 C 的多灯调度。
- A 的 OFF/HARD/SOFT 工作不受影响；若 ShadowCaster Shader 出错，不使正常 C Dramatic 场景红屏，保持试验独立可卸载。
- 发生 Shader 编译报错，**不得报告成功**；在本机修正后重新跑 OFF/HARD/SOFT。尽量使用 HLSL 上已知合法的变量命名，留意上一轮 `sample`/`point` 保留词事件。

## 6. 最终交付

- 代码直接提交到当前分支（无需用户再次授权），列清 Commit SHA、源码改动及为何不会改变战斗。
- B1–B4 分项报告：通过/失败/待原生实测，附真实 Unity GameView 截图与 Frame Debugger 证据，或给出用户本机可立即执行的 Capture 按钮。
- 明确已经支持哪些 PixelLab/回退/Boss 的身体与武器阴影，哪些仍没有，诚实区分“可创建代理”与“真实影子已通过实机验收”。
- **停在 B 的可玩真实阴影用户验收处**；用户验收通过后再进入 C 全校舍活动灯覆盖。

成功标准：**同一盏真实灯下，2D 敌人的像素轮廓影子真实投在地面上，并伴随动作变化，但绝不因玩家转头而把阴影扭曲。**
