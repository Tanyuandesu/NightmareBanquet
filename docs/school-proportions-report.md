# 校舍比例测试 · Phase 2 插队任务

## 当前状态与边界

本次交付可切换的独立艺术测试窗和 30 Seed × A/B/C 的几何检查，尚未选定最终比例。正式游戏继续使用现有调用入口；新比例只能通过 CreateProportionPreview 进入隔离的测试视图，所有预览 Collider 在创建时立即禁用并销毁。

实际依赖表明，直接提高玩家相机或缩放敌人根对象会改变射击/命中或 AI 物理配置。测试使用真实 StudentA 素材作固定人物参照，并可叠加原命中框、固定弹幕高度和源码中的像素发射锚点。它不实例化战斗 AI，也不对测试人物发射具有伤害的弹丸。B/C 的视觉效果和命中错位风险会一并显示；本轮没有把这些测试值接入正式战斗。

本环境没有 Unity Editor。C# 逻辑在 Mono 兼容宿主编译并执行，本文对比图是 CPU 透视诊断，使用实际建筑四边形和实际角色 PNG。Unity 原生截图、完整脚本/Shader 编译、动画与射击 PlayMode 验收尚未执行。

## 实际垂直参数依赖

| 源码 | 当前值与依赖 | 调整风险 |
|---|---|---|
| HellWorldScale | Cell=1，墙高=1，眼高=.5，玩家胶囊高=.88、半径=.2，水平 FOV=72° | 同时承担几何与玩法基准，不能把 WallHeight/CameraEyeHeight 当纯美术旋钮 |
| HellSchoolGeometry | 墙盒中心 y=.5、厚高=1；天花板下表面 y=1，地板上表面 y=0 | 整体缩放根对象会改变 XZ 与碰撞；仅抬视觉墙顶又会与实际墙盒高度分离 |
| HellSchoolArchitecturePlan / Architecture | 天花板=.999，灯具中心=.975；腰线=.367–.405，窗中心=.70，门框最高约=.9975 | 高度常量分散在多种构件，统一乘 Y 会把腰线、门窗和灯管一起拉长 |
| HellPlayerMotor | 相机局部 y=.5，控制器高=.88、中心=.44；near=.03，视场角由固定水平 72°按画幅换算 | 相机的 Transform 被射击逻辑直接读取；抬相机同时改变射线原点 |
| HellStudentSpriteVisual | CanvasWorldHeight=1.21；VisibleWorldHeight=.86；身体中心 y=.5；Boss 视觉乘 .90 | 124px 画布含透明边。身体、武器层、书、手部偏移与近景钳制需要共同处理 |
| StudentA 实际 idle 南向源帧 | 非透明边界 (45,18)–(79,106)，可见高 88/124×1.21≈.85871；原脚底 y≈.07065 | 原来存在约 .071 的离地偏移。直接以中心缩小会使脚进一步升高 |
| HellRusherVisual / HellEnemyPixelVisual | 普通画布高=.86、中心=.5172；Warden 回退高=.9804、中心=.519608 | Warden 回退 quad 顶部约 1.0098，已略超过当前墙高；不能缩放同时装有命中框的 pivot |
| HellBossVisual | 回退高 .774；PixelLab Boss 的画布乘 .90、中心仍在 .5 | 不同显示路径的离地量不同，不能只改一个 Sprite 常量代表全角色池 |
| 头身命中框 | 普通躯干中心 .46、高 .40 → .26–.66；头中心 .78、高 .22 → .67–.89；不同种类宽度不同 | 它们与旧显示 pivot 相连，缩放 actor/pivot 会改变伤害判定 |
| HellWeaponController | Revolver/Shotgun 从 motor.View.transform.position 和 forward 追踪；后坐力先于追踪 | C 的眼高若直接用于实际 View，平视射击原点会升高 .20；相同屏幕目标的命中结果可能变化 |
| HellEnemyProjectileField / ProjectileVisualFactory | 逻辑弹位为 XZ 平面，常规显示 y=.5；魔炮显示也在 .50 | 修改高度与改变 XZ 判定是不同路径，不能把显示偏移误用到弹体位置或发射方向 |
| HellStudentSpriteVisual.TryGetPrefectFingertip | 发射锚来自源图 (80,50)，叠加画布尺度、朝向和身体中心；Rail 以 VisualOffset 跟随 | 单改 bodyQuad 会使武器/指尖/弹幕起点脱节。测试锚点跟随同一源坐标变换；尚未逐攻击帧人工核对该原始锚是否准确 |
| 近战/警告与 Boss 异常 FX | 部分近战弧和头顶条来自 Sprite 屏幕边界；狙击线/魔炮还有独立 .50/.66 高度；Boss 异常读取 quad | 应分别检查局部附着、屏幕投影和固定世界高度，不应统一缩放战斗根对象 |
| HellRevolverView | 枪体为按屏幕像素绘制的 HUD | 建筑变高不会自然改变 HUD 枪体大小 |

## 三组参数和比较约定

| 组 | 建筑高度 | 人物尺度 | 视点高度 | 门框高度倍率 | 效果与代价 |
|---|---:|---:|---:|---:|---|
| A | 1.60 | 1.00 | .50 | 1.10 | 增加头顶余量，人物与照准参考高度保持原尺度；原视点仍偏低，抬头射击时还需核对视觉墙顶与逻辑墙高 |
| B | 1.00 | .94 | .50 | 1.00 | 可直接判断“人物偏大”占多少原因；缩小仅 6%，头顶余量改善有限，原命中框相对人物更大 |
| C | 1.50 | .96 | .70 | 1.06 | 增加层高并提高观察高度，人物与建筑更接近正常站立关系；实际相机射线、头身判定和固定弹幕高度的依赖最多 |

按可见角色高度对应 1.7m 作设计参照，A/B/C 的层高分别约为 3.17m / 2.11m / 3.09m。这是用于比较的换算假设。没有据此认定任何一组是最终学校尺度。

每个 Seed 的 XZ 观察位置、yaw、pitch=0、人物位置、水平 FOV=72°和画幅完全相同。C 的相机 Y 按该组定义变化；如果相机三维位置也完全相同，就无法同时比较“提高视点”。

各组（包括测试窗 Reference）统一按实际 alpha 下边缘锚到 y=.001，排除透明画布边距引起的漂浮。这个统一测试接地处理未修改正式 Sprite。测试窗 Reference 因此是“原尺寸 + 统一接地”的参照。

几何高度分开处理：上墙从原腰线上缘 .405 延长至目标顶面；腰线、下护墙、踢脚线和地板保持原尺寸；天花与灯具平移；窗框平移层高增量的 1/4；门框按自己的高度倍率改变。所有 XZ、UV、门位和部件数量相同。

## 测试结果和待验收项

- 沿用原 30 个 Seed，每个 A/B/C 生成并检查一次，再重建检查相同结果，另加固定训练图，共 93 条配置记录。
- 每个配置逐四边形核对 XZ 与 UV 相同，地板高度相同，门位数与表面数相同，顶面到达目标高度；B 的建筑所有顶点与基准完全一致。
- 所有预览中的 Collider 数为 0，脚底误差小于 0.000001；源像素发射锚点与同一 quad 上的像素变换一致。
- 同 Seed 各组的观察 XZ、yaw、目标位置完全相同。原 Phase 1.1/Phase 2 验证器也复跑通过，正式路径仍保留原碰撞盒，墙格/出生点/DDA 与前一阶段基线一致。
- Mono 6.12 warnings-as-errors 编译通过，包含新增 Editor 窗口与导出器的 API 兼容检查。兼容宿主不会运行 Unity 物理、NavMesh、Shader 编译、PreviewRenderUtility 或动画。
- 固定原头框上沿 .89 与接地后素材顶部的距离分别约为 A .0303 / B .0818 / C .0646。此指标只是上边界差异，不能替代逐像素头部覆盖检查。它揭示 B/C 直接用于现有命中框的风险。
- C 的渲染视点与原射击原点相差 .20。在距离 3、960×540、水平 72°时，两条同向射线的投影偏差约 44 像素。不能将艺术预览中的 C 相机直接替换正式 View 并声称战斗等价。
- 其余角色皮肤、回退显示、Boss、逐攻击帧、近景钳制、抬头射击与 HUD 仍需在 Unity 中验证。本轮通过的是比例测试的隔离和几何一致性。

[完整 30 Seed × 三组与训练图数据](school-proportions/30-seed-profiles.csv)

## 同机位三组画面

六组均使用同一套参数，人物位于相机前方约 3 个单位的无遮挡直线上。人物来自仓库中的 StudentA 实际贴图；没有运行 AI 或伤害逻辑。CPU 诊断不能确认原生材质过滤、色彩空间、动画与最终游戏效果。


**36 / 672368043**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-36-672368043.png)



**50 / 3235421126**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-50-3235421126.png)



**36 / 1150508477**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-36-1150508477.png)



**50 / 317089695**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-50-317089695.png)



**72 / 840118659**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-72-840118659.png)



**72 / 607727843**，左 A、中 B、右 C。



![A/B/C 同 Seed 同 XZ 同 FOV 的 CPU 比例诊断](school-proportions/comparison-72-607727843.png)



## 在 Unity 使用

- 打开 **Tools → Haunted School → Proportion lab A B C**。输入尺寸与 Seed，点击 **Rebuild / capture current test**。Reference/A/B/C 按钮可直接切换；勾选 **Original damage-box reference** 观察原头身框与当前素材。
- **Validate proportions A B C (30 seeds)** 写出 93 条配置记录与六个重点 Seed 的几何/机位数据。批处理入口为 `TaninSokuJigoku.HellSchoolScaleTestExporter.ExportBatch`。
- **Capture proportions A B C (six seeds)** 用 Unity 原生 PreviewRenderUtility 导出 18 张艺术画面及 18 张参照叠加图。批处理入口为 `TaninSokuJigoku.HellSchoolScaleTestExporter.CaptureComparisons`；需要图形设备。
- 输出在项目根目录 `Artifacts/SchoolProportions/`。测试窗没有连接地图重启、F3 参数、实际 Camera 或 actor 根对象；关闭窗口释放截图与预览资源。

## 代码与审查重点

新增 HellSchoolScaleProfile、HellSchoolScaleLab 和 HellSchoolScaleTestExporter；在建筑计划增加显式预览比例参数，在 HellSchoolGeometry 增加 CreateProportionPreview 无碰撞入口。原 Create(map) 默认值不变。对应 Unity meta 完整。

优先审查预览开关是否只有显式测试调用能进入、所有 XZ/UV 是否保持、上墙与顶棚是否连续、门框净宽是否相同，以及素材 alpha 接地与源坐标锚点是否共用同一变换。最终采纳前需要处理选中方案涉及的射击投影与视觉命中对齐；本次没有确定最终采用 A/B/C。

