# Phase 5.3C 全校舍实时灯光与阴影

## 实装

- 正式 Run 默认使用 **RT SHADOWS SOFT**。F3 可在当前 Seed 和机位切换 OFF、HARD、SOFT。OFF 保留 C Dramatic 光场。标题、训练、预览不分配正式灯槽。打开 A/B Pilot 会暂停正式灯槽，结束后恢复。
- 最多两盏来自现有灯管的 URP Point Light。每 0.25 秒按玩家周围 7 单位内的视线和距离排序，已用灯位获得 0.75 单位的滞回。灯槽至少驻留 0.65 秒，亮度在 0.42 秒内渐变。最多一次让一盏已点亮的灯退出，槽位完全熄灭后才允许换位置。正常范围为 4.5 单位。
- 每槽有独立的 URP Shadow Rendering Layer。墙体与门框的代理来自地图网格和建筑表面数据。角色及武器按真实灯位分别提交 Alpha Clip 代理，沿用现有动画帧与武器贴片。两灯各投自己的轮廓。基础 C 光场维持角色与武器可读性，实时灯的重叠贡献在建筑材质里归一化并封顶。
- E1 按格子匹配灯位，以现有异常包络最多降低 22% 强度。实时阴影随该灯贡献减弱并恢复。E2 沿用原效果。地图、比赛流程及角色资源没有改动。

## 检查结果

|项|兼容宿主|Unity 6000.0.61f1 / URP 17.0.4 / D3D11|
|---|---|---|
|C1 正式灯位交接与 Pilot 隔离|PASS|未执行|
|C2 双槽上限、真实灯位固定及渐变调度|PASS|阴影图、连续画面和重叠亮度未执行|
|C3 双层角色提交、代理复用及 E1 强度恢复|PASS|PixelLab、回退敌人、Rusher、Boss、独立武器实机未执行|
|C4 30 Seed、20 次资源释放|PASS，36／50／72 各 10 Seed，两个灯位一图，另测训练隔离与 OFF 保留 C|Editor 与 Windows Development Build 编译、Shader 变体、GameView、Profiler、完整场景切换未执行|

运行 `bash Tools/SchoolPlacement/RuntimeHost/run.sh`。宿主需要 `mcs` 与 `mono`。沿用 `HellSchoolAnalysisExporter.BuildTestMaps()` 的 30 Seed 与训练地图，并保留 186 项既有视图工厂组合检查。资源检查覆盖池化 Light、角色代理、Material、Mesh 与 Texture 的释放。宿主模拟 Unity 对象生命周期，不提交 GPU 指令。

## 本机验收

1. 用 Windows D3D11 开启 `SampleScene`，选择 **BEGIN**。先保持 F3 关闭，从出生处沿走廊移动、转角、过门洞。确认多个固定灯管依次亮起，墙影落在地面，灯不随镜头转动。随后在 F3 看 **ACTIVE LIGHTS**、**SHADOW PROXIES** 和 FPS。
2. 首测 Size `50`、Seed `3256626108`。在 F3 输入 Seed，点击 **SAME**，保持比例 C 和 Lighting C。退出 F3，运行 **Tools → Haunted School → Phase 5.3C Capture realtime roam**，保持 GameView 聚焦且避免输入。工具冻结战斗，沿连通格子更新正式灯槽，在三个同机位截取 OFF／HARD／SOFT，并记录沿途 SOFT 帧。输出目录为 `Artifacts/SchoolRealtimeShadows/<size>-<seed>-<timestamp>/`，其中 `frames.txt` 记录实际灯位、强度、代理数及机位。二次采集前换到其他区域。自动漫游按格移动，连续交接、教室门洞、视野外转角请用 WASD 复核。
3. 两盏灯同时活动时观察角色走路和攻击，再原地转头。两条影子的方向应分别由灯的位置决定。覆盖 PixelLab 身体与狼牙棒、扩音器、书本开闭、回退敌人、Rusher 和 Boss。用 Frame Debugger 确认 **Additional Lights Shadow** 绘制、每盏灯对应的角色体／武器 Caster 及照明对象。确认敌人弹幕、近战弧、武器和 Boss 魔炮依然清楚。
4. E1 对照可用现有 **Phase 5.1 dynamic lab**，Force / Freeze Hesitation 后移动到对应灯位附近，先让正式灯槽稳定。用 Progress 0／.5／1 拍正常、变暗和恢复。F3 的动态异常开关可验证关掉后正常照明仍在。检查相邻灯强度不受 E1 影响。
5. 依次执行 OFF／HARD／SOFT、Pilot START／END、Original／A／C、Easy／Normal／Hard、死亡／同 Seed 重开／返回标题／训练。至少做 20 次切换，待帧末销毁后比较 Profiler 的 Light、Mesh、Material、Texture 和代理数。缺失或不受支持的 URP/Shader 会保留基础光场并记录警告，查看 Console 确认诊断原因。

## 性能采样

- 在固定 GameView 分辨率（先 640×360，再用常用分辨率）和同 Seed 下，分别选择 OFF、HARD、SOFT。关闭 F3 后运行 **Phase 5.3C Sample live performance (300 frames)**。工具先等 60 帧，再写出 300 帧 CSV。记录带 CPU/GPU 数据的帧、Draw／SetPass、GC、内存、实际活动灯与代理数、敌人、Boss、弹幕和魔炮。采样期间保持模式和局面，CSV 的 `NA` 表示 Unity 未提供计数。帧时间与渲染计数可能由 Unity 在不同帧返回。
- 用 F3 的敌人上限设置分别测试约 4、10、20 敌，并另测 Boss／弹幕压力。按 CSV 中的实际灯数与代理数报告负载，敌人数不能直接换算为投影人数。1% low 定义为最慢 3 帧平均帧时间换算的 FPS。点灯最多两盏，每盏最多六个阴影面。配置审阅确认 PC 使用 2048 Additional Lights Shadow Atlas、Forward+、附加灯上限 4；实际软影、atlas 预算与绘制由 Frame Debugger／CPU 和 GPU Profiler 验证。
- 在 Windows **Development Build** 连接 Profiler 复测相同负载。检查 Additional Lights Shadow pass 的 CPU/GPU 时间、阴影 Draw Calls、Atlas 是否降分辨率，以及相同 VSync／帧率限制条件下的 1% low。当前没有 Unity 原生性能数据，实时灯预算保持两盏。
