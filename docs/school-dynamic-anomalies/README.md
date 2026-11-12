# Phase 5.1 动态校舍

实现 E1 灯管迟疑和 E2 移动暗影。E3 保留为后续艺术讨论项。本次素材仍为暂定。

正式非训练 Run 启动、R/T 和比例重建后，Phase 5 静态异常默认启用。Title 恢复普通信息，Training 与 Gallery 不强制启用。F3 保留 SCHOOL INFO 正常／异常切换，新增 DYNAMIC LOW／OFF，均原位操作。原有比例和布置模式重建仍沿用原来的 RESET BATTLE 提示。

## 可见行为与技术边界

| 效果 | 正常 | 进行中 | 恢复 |
|---|---|---|---|
| E1 | 原合批灯管和天花 | 一盏真实灯管渐暗至 78%，同灯位周围不足一格的天花最多变暗 5.5%。平滑下降约 0.96 秒、停留约 1.12 秒、平滑恢复约 1.12 秒 | Overlay 隐藏，原灯和天花保持原值 |
| E2 | 实墙原色 | 上墙面宽 2.7 格的合法包络内，一条非人形暗带缓慢移动约 2 格，最大暗化 10.5%，3.2 秒淡入、移动、淡出 | Overlay 隐藏 |

选择 CorridorSegment／Common 内实际灯位及连续三格实墙，排除阴影完整运动包络内的门窗、黑板、公告及所有已摆道具。每类最多三个候选，同类候选相距至少四格。候选代表可重用地点，实际每局最多三次事件，任何时刻只运行一个事件。候选为低强度效果，没有额外的“强事件”。

覆盖使用独立的 URP 乘色 Shader，Geometry+10 队列，ZTest LEqual、ZWrite Off。Opaque 敌人与场景深度遮挡贴片，Transparent 敌人与弹幕随后绘制。覆盖固定在世界坐标，实际效果与敌人 Shader 队列组合仍须原生验收。它不改原建筑材质，不拆原 Chunk，不加入 Light、Collider、NavMeshObstacle 或动画器。

每图一个额外 Mesh／Material／Renderer，未显示时 Renderer 所在物件失活。E1 最多 12 顶点、E2 四顶点。仅切换地点时上传网格，每帧只计算状态与设置三个材质参数。原有校舍颜色与亮度从未写入，因此关闭与恢复不依赖反向恢复颜色。

## 状态与自然触发

```mermaid
stateDiagram-v2
    [*] --> Warming
    Warming --> Idle: 游戏时间达到 30 秒
    Idle --> Active: 候选时刻与安全条件满足
    Active --> Idle: 3.2 秒结束
    Active --> Fade: 射击或战斗负荷上升
    Fade --> Idle: 0.6 秒柔和结束
    Active --> Idle: OFF 或重建
```

默认第一次候选检查在游戏时间 120–150 秒，之后每隔 90–120 秒检查一次。玩家需要距候选 4–12 格，目标与前方点积不大于 .90，允许在周边或身后发生。没有合适地点时跳过，事件数量可为零。

只有正式 Run、游戏进行中、非 F3、Boss 存活数为零、敌人数不超过二、弹数少于四且无 Boss 魔炮、左键未按住时才允许开始。已启动事件遇到射击或负荷上升会用 0.6 秒结束。暂停冻结进度，死亡／结果清空，重建释放资源。保守门槛可能让短局或持续高压局完全看不到事件。

事件种类、位置和间隔 hash 独立于游戏 RNG。触发的实际时刻取决于玩家路径、安全门槛和暂停。不同操作录像不承诺在同一秒发生。公开 HellSchoolDynamicSettings 可配置门槛；Editor Lab 可在范围内调整 warmup 和 interval。时钟重建会清空次数和等待状态，OFF／ON 不补发漏掉的事件。

## 原生验证与六组同位捕图

当前宿主没有 Unity Editor。原生编译、Shader 编译、六组 FPS 截图、短视频、20 Seed 游玩观察、GPU、FPS、GC Alloc 和 Boss 高压画面验收尚未执行。

1. Unity 打开 SampleScene，进入正式非训练 Run，保持 Ordered 和 C。确认 F3 SCHOOL INFO 初始为 ANOMALOUS、DYNAMIC 为 LOW。切换后检查 HP 与当前战斗继续。
2. 打开 Tools → Haunted School → Phase 5.1 dynamic lab。选择 Site 0，Force Hesitation 或 Shadow。工具会冻结在效果中段。Step／Freeze 可精确显示进度 0、.5、1。Restore baseline 结束预览，Resume natural clock 恢复自然计时。预览绕过战斗门槛，只用于开发验证。
3. Aim at selected site 将玩家移到候选旁并朝向它。位置不合格时保留现位并警告。可手动找更远的机位再拍照。关闭 F3，保持 Game 视图活跃、鼠标静止。
4. Capture baseline / sequence / restored 连续读取实际 GameView，临时暂停游戏后，依次在 0–1 进度采样十一张 PNG。00 为正常、05 为进行中、10 为恢复后，其余帧组成 3.2 秒时间采样。工具核对同位置、同朝向、同 FOV，最后清空覆盖并恢复时间。输出 Artifacts/SchoolDynamic/PlayMode，附 Seed、位置与镜头记录。
5. 六个建议 Seed 如下。用 F3 指定 MapSize 与 Seed，再 APPLY SAME。每个 Seed 分别 Force E1／E2 并捕一组，合计十二条序列。具体候选见 sites.csv，Lab 的 Site 序号按每类的最终排序。
6. 另测无敌人测试范围的强制预览，以及正式 Boss 高压场景。确认自然触发被抑制，用开发强制预览检查敌人、弹幕和魔炮轮廓未被压暗。测试 R/T、回标题、训练、Off/Legacy、Original/A/C 之后的状态及停止 PlayMode 的资源释放。

| 大小 | Seed |
|---|---|
| 36 | 672368043 |
| 36 | 1150508477 |
| 50 | 3235421126 |
| 50 | 317089695 |
| 72 | 840118659 |
| 72 | 607727843 |

Shader 或网格失败时会禁用动态层，保留静态学校。实机审查应特别检查 E2 像移动阴影还是像渲染错误，E1 的周边变化是否过淡，以及像素分辨率、雾和不同朝向带来的可见距离。

## 自动测试与性能

执行 Tools/SchoolDynamic/run.sh、Tools/SchoolPlacement/run_host.sh、Tools/SchoolPlacement/RuntimeHost/run.sh。依赖 Mono mcs 与 mono，使用项目外的 Unity API 兼容宿主。CSV 时间包含宿主实现开销。

| 项目 | 已执行结果 |
|---|---|
| 固定 30 Seed × C/Reference/A 加训练图 | 93 组计划重建确定、目标来源合法、同类间距合格、地图 RNG state 与静态信息保持一致 |
| C 比例 30 Seed | 总计 89 个 E1 候选、87 个 E2 候选。每类每图 1–3 个，30 图均有两类候选 |
| 训练图 × 三比例 | 零候选 |
| Build／Force／OFF／Release | 每组 20 次，共 1,860 轮，Mesh／Material 回到创建前数量，无新增 Collider |
| 状态机 | 15／30／60／144 FPS 各模拟十分钟，共 13,894,200 次 Tick。事件不超过三次，范围内模拟路径均到达三次；首个事件时刻在四种帧率间相差小于 0.3 秒；检查暂停、负荷取消、淡出、OFF、重置 |
| 正式几何工厂兼容宿主 | 原 186 组 Ordered／Legacy × 比例／地图回归通过。另检查动态仅在非训练 Ordered 创建；缺动态 Shader 保留静态信息 |
| Phase 4.1 和 Phase 5 既有宿主回归 | 通过。动态层不改布局或静态字段 |
| C 比例计划耗时 | 本次 30 图平均 5.023 ms，最高 17.273 ms，含首次 JIT 影响 |
| Tick 宿主时间 | 约 1015 ms / 13,894,200 次，包含测试断言；只说明纯状态机开销，不代表 Unity 每事件耗时 |
| 原生性能 | 待测。最多新增一个 Renderer、一个 Material、一个 Mesh；没有新增 Texture。没有运行时逐帧 Mesh 上传或资源创建代码 |

[audit.csv](audit.csv) 包含灯位与候选数量、拒绝数、耗时、顶点上限。[sites.csv](sites.csv) 包含类型、Zone、格位、世界位置、Seed 优先级。整体实际艺术验收仍待上述原生观察与捕图完成。
