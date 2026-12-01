# Phase 3 程序化学校资源库交付报告

**本阶段新增的道具仅在独立 Gallery 中展示，正式 FPS / 训练地图没有摆放道具。** C 默认与 F3 Original/A/C 运行时开关沿用 Phase 2.2，没有修改相机、命中框、武器、AI、导航、生成器或战斗参数。没有开始 Phase 4。

基线提交：`067678f3c4860a7c76ac6e72cc42af8aa2a553e7`。所有新增资源为本项目程序几何，无外部付费/版权素材。

## 素材与统一规格

共 12 类、每类 3 个有明显结构或尺寸差异的变体，合计 36 款。木色、灰绿金属、米色纸面/陶瓷和少量安全红统一分色；无异常文字、动画或音效。下表为 CSV 中 C 配置的真实几何包围尺寸（世界单位），不是现实米制。组合类展示 Repeat=2/3/4，Spacing=.02。

| 类型 | 识别轮廓与变体 0/1/2 | C 测得 W×H×D 范围 | 锚点 | 三角形范围 |
|---|---|---|---|---|
| 黑板 `Blackboard` | 绿/黑板面、粉笔槽、擦痕；宽度与粉笔数量变化 | 1.050–1.350 × 0.420 × 0.063 | Wall | 120–144 |
| 教师桌 `TeacherDesk` | 金属腿、木桌面、挡板；1/2/3 抽屉 | 0.480–0.640 × 0.420 × 0.300 | Floor | 96–144 |
| 学生课桌 `StudentDesk` | 细腿、桌斗；加书包钩、横撑及宽度变化 | 0.280–0.330 × 0.340 × 0.230 | Floor | 84–108 |
| 椅子 `Chair` | 木座背板、细腿；背板装饰/横撑及高度变化 | 0.200 × 0.388–0.438 × 0.220 | Floor | 96–108 |
| 门牌 `RoomPlate` | 左类型色块、右编号占位分离；1/2/3 条编号与宽度 | 0.220–0.290 × 0.090 × 0.026 | Wall | 48–72 |
| 公告栏 `Noticeboard` | 木框、纸张、钉点；3/4/5 张纸与宽度 | 0.580–0.780 × 0.380 × 0.030 | Wall | 96–144 |
| 储物柜 `Lockers` | 柜门、把手和通风孔；1/2/3 层及重复数量 | 0.360–0.740 × 0.670–0.830 × 0.208 | Floor | 168–912 |
| 挂钟 `Clock` | 24 边圆轮廓、12 刻度、双针；直径及时间变化 | 0.180–0.230 × 0.180–0.230 × 0.018 | Wall | 220–220 |
| 广播扬声器 `Speaker` | 壁挂木盒、暗栅格；6/8/10 格与尺寸变化 | 0.150–0.200 × 0.200 × 0.083 | Wall | 96–156 |
| 消防箱 `FireCabinet` | 低饱和安全红、内窗和把手；宽度与标记数量 | 0.220–0.260 × 0.320 × 0.063 | Wall | 60–84 |
| 洗手台 `Washbasin` | 浅色台体、重复水盆与龙头；前板分层及数量 | 0.480–0.980 × 0.396 × 0.260 | Floor | 120–240 |
| 挂钩架 `HookRack` | 木轨、弯钩；长挂柄及高度/数量变化 | 0.220–0.460 × 0.102–0.213 × 0.052 | Wall | 84–204 |

黑板、课桌、木背椅、学校多层柜的组合承担主要学校识别；门牌与广播器提供辅助提示。小物件在总览远景中较小，Gallery 可拉近看结构。门牌当前为类型色块与几何编号占位，尚未实现字体排版。黑板/公告栏/门牌的 ContentArea 提供可替换内容区域尺寸，尚不实现内容系统。

`HellSchoolPropParameters`：Kind、Variant(0..2)、Seed、Width/Height/DepthScale(.5..1.5)、Repeat(1..8)、Spacing(0..0.2)、Accent、ClockMinutes(0..719)、Profile。柜体、盆体、挂钩支持重复与中心间距；其它类型忽略 Repeat/Spacing。Spacing 为未应用轴向缩放时的模块间距，模块节距 = 单模块宽 + Spacing；台体/挂钩轨道本身连续。Seed 只影响细微整体色差，绝不调用 UnityEngine.Random。

`HellSchoolPropCatalog.Describe(p)` / `HellSchoolPropFactory.Build(p).Description` 均提供包含把手、粉笔槽、龙头的实测尺寸。Describe 会生成一次 CPU 几何，批量调用方应复用 Build 的 Description。返回的顶点/索引/顶点色对外只读。每件模型底部归零；Floor 原点为底面中心，Wall 原点为背面底部中心、背面 z=0，正面 local -Z。

放置契约：Footprint=(Width,Depth)、Facing=-Z；Wall 的墙面外法向应对齐 Facing。墙面净宽至少 Width，高度原点必须处于 MountMin..MountMax，最高点与天花板保留 .025。墙面挂装默认最低 .55（低墙会降低）；与门窗边界保留 DoorWindowGap=.10。SafeClearance 为正前方额外净空：Wall=.12、Floor=.28；MaximumDensityPerSquareUnit 分别 1/2。PreferredRoomType 和 VisualSafetyRisk 一并导出。密度、净空是保守元数据，并非已验证的关卡布置规则，必须由未来布置系统进一步按交通与视线约束收紧。

尺度规则：C 为参考尺寸；其它 Profile 的所有道具轴向尺寸乘 CharacterScale/.96。Original（CSV 中名为 Reference）和 A 的物件因此为 C 的 1.04167 倍；相机和墙高分别取对应 Profile 的 EyeHeight/WallHeight。超出实际天花板或挂装范围的参数会拒绝，不静默裁剪。

## Gallery 与导出

1. 打开 Unity 项目，退出 PlayMode，等待脚本与 Shader 导入。
2. 菜单 `Tools > Haunted School > Asset Gallery (Phase 3)`。
3. 选择类别，同屏从左至右为变体 0/1/2。切换 C / Original / A；Distance 1.2–5、Yaw -35°..35°。默认距离 3.1、Yaw 8°、水平 FOV 72°，默认 C 眼高 .70、墙高 1.50。
4. 选择 Classroom / Corridor / Utility corner 可看独立模拟墙地上的四类组合，展览不保存到游戏场景。
5. `Export prop gallery images` 或窗口导出按钮生成 12 张类别图和 3 张角落图到 `Artifacts/SchoolProps`。这些文件由 Unity PreviewRenderUtility 原生渲染；本次环境没有执行该按钮。
6. `Validate prop catalog` 或窗口校验按钮输出 108 行规格 CSV、C 几何三角形 CSV，并执行参数/确定性/释放检查；只能在 EditMode、没有存活 PropInstance 时运行。

Shader 为 URP 顶点色、不透明、背面剔除、关闭投影的统一风格化明暗；不依赖外部灯光/PBR，不使用 UV 或纹理，减少像素纹理的远景闪烁。这里的明暗是固定法线分色，不能据此确认与最终场景灯光的融合。

## 图片与复现

**以下所有已提交 PNG 是 CPU 几何辅助预览，不是 Unity 截图，也不是 PlayMode 验收。** 直接读取 Factory 导出的三角形与颜色进行透视、深度、背面剔除和近似同 Shader 明暗。固定 Seed=1、C、水平 FOV72、距离3.1、Yaw8。没有模拟 URP 色彩空间、后处理、雾与原生 GPU 栅格化。

![12 类 × 3 变体 CPU 总览](school-props/overview.png)

![教室角 CPU](school-props/Classroom.png)
![走廊角 CPU](school-props/Corridor.png)
![设施角 CPU](school-props/Utility.png)

12 张独立类别图位于 `docs/school-props/{Kind}.png`，同目录包含 108 行 `specifications.csv`。CPU 检视中桌椅、黑板、柜门与盆体轮廓可区分，脚部按包围盒归零；钟面刻度、小门牌和挂钩仍需原生低解析游戏画面验收。

没有 Unity 时可安装 Mono，执行 `bash Tools/SchoolProps/run_host.sh`，其输出 CSV 位于 `Artifacts/SchoolPropsHost`。CompatibilityHost.cs 明确是假 Unity API，仅验证实际生产几何代码和资源所有权逻辑；它不会验证 Shader、Unity API 二进制兼容或原生对象生命周期。

CPU 预览复现：安装 Python numpy、Pillow，运行：

```sh
python Tools/SchoolProps/render_preview.py --source Artifacts/SchoolPropsHost --output Artifacts/SchoolPropsCPU
```

也可以将 source 换为 Unity 校验产生的 `Artifacts/SchoolProps`。工具会生成 12+3 图片及总览，不修改游戏素材。

## 已执行检查与性能

| 检查 | 本次结果与证据范围 |
|---|---|
| Mono C# 编译 | 新 Prop/Gallery 代码 + 既有 ScaleProfile/WorldScale，warnaserror，通过；使用假 Unity API |
| C/Original/A ×12×3 | 108 组；同参数顶点、索引、颜色完全一致；非退化面、尺寸、挂装范围及单件 Renderer/零 Collider 断言通过 |
| 可见变体 | 逐类对比相邻变体几何/颜色，三款均不同；CPU 图片人工检查 |
| 边界参数 | 48 组 Repeat=1/8、Seed=0/uint.MaxValue、Spacing=0/.2、白色 Accent、包含最大层数构建通过 |
| 非法参数 | 8 组：非法变体/重复数/NaN/Infinity/零缩放/时刻/null Profile/Original 超高柜体，均正确拒绝 |
| 重建释放 | 100 轮全库创建/Dispose，共3,600件；双重 Dispose；同轮材质共享、引用计数、命名 Mesh/Material/GameObject 计数回到基线；均为兼容宿主计数 |
| 图片导出 | CPU 12 类别 +3 角落 +1 总览完成 |
| Unity 编译、URP Shader、Gallery 原生截图 | **未执行**；不能声称通过 |
| PlayMode/F3 回归、GPU/FPS/原生内存 Profiler | **未执行**；提交范围不包含已有游戏代码修改 |

C 展示的单件为 96–1,824 顶点、48–912 三角形、1 Mesh、1 Renderer。36 款合计 11,568 顶点、5,676 三角形（不含展墙/地）。所有同时存活物件共享 1 个 Material，纹理数量和显存纹理预算为 0。没有每桌脚 Renderer，也没有几何无限缓存；每件持有自身 Mesh 并由 Dispose 释放。任意参数复用的 Mesh 缓存尚未实现，避免变体键空间导致长期缓存增长。

此次兼容宿主 108 行 CPU Build 耗时最小 0.015 ms、中位 0.050 ms、最大 1.465 ms（CSV 实测，包含 JIT/GC/调度波动）。只测 CPU Build，不含 Unity Mesh 上传、Shader 编译或渲染，不可外推游戏 FPS。校验对展示款设置 10,000 顶点上限；Repeat=8 不等于表内展示预算，扩大阵列时应重新检查。

## 后续调用契约与审查重点

```csharp
var p = new HellSchoolPropParameters {
    Kind = HellSchoolPropKind.StudentDesk, Variant = 1, Seed = 42,
    Profile = HellRuntimeProportions.Profile
};
var description = HellSchoolPropCatalog.Describe(p); // 查询真实外包围尺寸
// 未来布置器在这里验证墙面/地面、视线、通行和门窗净空。
var instance = HellSchoolPropInstance.Create(p, exhibitionRoot);
// 调用方持有 instance，在移除/重建时明确 instance.Dispose()。
```

上例只是库调用方法；未将调用注入 Bootstrap、ArchitecturePlan 或地图。不要只 Destroy Root 后遗忘 Dispose，否则原生 Mesh/共享材质引用无法及时释放。外部 Transform 缩放会改变占用范围，布局方应通过参数缩放而不是任意缩放 Root；切换 Profile 后要由调用方重新构建已有实例，本库不订阅运行时切换事件。

审查重点：URP17 的 Shader/PreviewRenderUtility 原生支持；小物件远景辨识度与色彩空间；挂装背面方向和实测占用尺寸；调用方对 IDisposable 的所有权；未来大件无碰撞却不透明的视觉遮挡风险。现在柜子/桌子不能遮弹、不能阻挡导航，布置器必须远离战斗与逃跑路径，不能暗示可用作掩体。本阶段元数据不会自动解决这些风险。

## 新增文件

- `Assets/Scripts/HellSchoolPropCatalog.cs`：类别、参数、实测描述与约束。
- `Assets/Scripts/HellSchoolPropFactory.cs`：12 类确定性低多边形生成器。
- `Assets/Scripts/HellSchoolPropInstance.cs`：无碰撞实例、共享材质与资源释放。
- `Assets/Resources/HellSchoolProps.shader`：URP 顶点色 Shader。
- `Assets/Editor/HellSchoolPropGallery.cs`：图库、原生导出与验证菜单。
- 上述 Unity 文件各自的 `.meta`。
- `Tools/SchoolProps/CompatibilityHost.cs`、`run_host.sh`、`render_preview.py`：可复现宿主检查与 CPU 预览。
- `docs/school-prop-library-report.md`、`docs/school-props/`：报告、CSV、16 张 PNG。

所有改动仅新增以上 Phase 3 文件；main 未合并。原生 Unity 验收仍需在可运行 Editor 的机器按 Gallery 步骤进行。
