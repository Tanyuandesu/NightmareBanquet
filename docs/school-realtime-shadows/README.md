# Phase 5.3 Milestone A 单灯投影试验

实装了可选择启动的 URP 3D 单灯试验。它从现有校舍挑一处真实灯位和可同时看到受光面、遮挡面的 FPS 机位。试验使用实时 Point Light、实体墙和门框的 ShadowCaster 代理，以及地板、墙、门框的 URP 附加光接收材质。正式照明依然从 C Dramatic 启动，实时阴影试验默认未启动。

本提交缺少指定的 Windows Unity 6.0.61f1、URP 17.0.4、D3D11 原生环境。墙体的实际投影、软边和 Shader 编译均待原生确认。任务书要求 A 取得原生证据后才进入 B，本提交停在 A，B 的角色轮廓、C 的移动灯池和 E1 联动、D 的原生性能矩阵均未开展。

## 真实渲染路径

- 单个实时 Point Light 固定在已有灯管下方 0.065 格，范围 4.5 格。初始亮度 2.4，阴影强度 0.92，Depth Bias 0.025，Normal Bias 0.12。使用 URP 的现有附加灯图集配置，场景中最多有一个由试验创建的点光源。点光源最多需要六个立方体面，实际图集占用需通过 Frame Debugger 确认。
- 仅为局部墙格与门框构建一个独立合批网格。墙面采用已有墙格边界和当前比例墙高，门框直接取建筑表面。网格仅有 ShadowCaster Pass，以 ShadowsOnly 渲染，无 Collider。原校舍墙面仍负责可见外观和现有物理。
- 接收 Shader 保留原校舍三套纹理、UV、法线系数和雾。Forward+ 附加灯循环使用 URP 光源的距离衰减与阴影衰减，在灯影响范围内降低一部分烘制照明贡献并加入实时直射。保留 C Dramatic 的底光和远处氛围。当前软边来自 URP 对真实阴影图的过滤。
- OFF 保留同一实时灯的直射光，只关闭它的投影。HARD 与 SOFT 切换同一光源的阴影模式。END PILOT 关闭灯和代理，恢复试验前的校舍材质。回标题、切地图、切比例和退出游戏随既有生命周期清理试验资源。
- 普通游戏启动时不装载试验 Shader。Shader 缺失、不支持、没有合适灯位或当前 URP 资产不支持每像素附加光与软阴影时，保留原画面。编译中的具体错误仍需原生工具确认。本提交保留已修复的共享光场 HLSL 和 ActorLighting Awake 路径。

## 原生验收步骤

1. 在 Windows 以 D3D11 启动本项目的 Unity 6.0.61f1，打开 SampleScene。运行非训练战斗，保持 Proportion C 和 Lighting C Dramatic。F3 可用 36 格与 Seed 672368043 作为首个核对点。GameView 建议使用 640×360。
2. 在正式战斗中从编辑器菜单运行 **Tools → Haunted School → Phase 5.3 Capture wall shadow pilot**。该命令自动设置测试机位和灯位，冻结模拟，依次渲染 OFF、HARD、SOFT。F3 已打开也可运行，工具会暂时隐藏面板，完成后还原并保留待应用参数。捕图期间保持 GameView 活跃，鼠标静止。它检查三帧的机位、地图、FOV、分辨率与异常进度一致，并检查新 Shader 的已报告编译错误和捕获期间的错误日志。
3. 输出位于 **Artifacts/SchoolShadowPilot/地图大小-Seed-时间**，包含 OFF.png、HARD.png、SOFT.png 与 pose.txt。pose.txt 记录 Unity 版本、图形后端、管线、实际摄像机数据、灯位、墙体代理面数和两处地面取样。取样用于辅助定位，敌人、HUD 或其他遮挡可能影响单像素数值。出现错误时检查 console.txt 和 Unity Console。捕获结束恢复设置与玩家机位。
4. 检查 OFF 下转角两侧的实时受光，HARD 下实体墙在地面切出的阴影，SOFT 下同一边缘的过滤差异。在 Frame Debugger 的 Additional Lights Shadowmap 中定位 School fixture realtime point light 和 Local grid and doorframe shadow casters。若只见旧光场的明暗差，A 尚未通过。
5. 在 Windows Development Build 用 D3D11 运行相同 Seed。F3 底部依次选择 **START WALL SHADOW PILOT** 和 **MOVE TO WALL SHADOW TEST VIEW**，再用同一排 OFF、HARD、SOFT 切换。关闭 F3 后持同一机位观察。**END PILOT** 可恢复原画面。核对 Player.log 和 Player Frame Debugger，尤其检查硬／软 Shader variant 和 ShadowCaster 绘制。

## 已执行与未执行的验证

| 范围 | 状态 |
|---|---|
| 30 固定 Seed × Original/A/C 共 90 组 | Mono 宿主通过。90 组均可重复选择到真实灯位和合格机位。墙格射线区分同一画面内的受光点和遮挡点 |
| 20 轮试验创建、切档、停止、缺 Shader 回退及地图释放 | Unity API 兼容宿主通过。每轮一个 Light，Collider 数一致，Light、Mesh、Material、Texture 数回到基准 |
| 既有校舍运行入口回归 | 兼容宿主 186 组通过 |
| A 实际 GPU 证据 | 待 Windows D3D11 原生编译、OFF/HARD/SOFT 截图和帧调试器核对 |
| B 角色与武器投影 | 待 A 验收后实施。此版本的敌人沿用 Phase 5.2 受光 |
| C 全图局部灯调度与 E1 联动 | 待 B |
| D Unity GPU/CPU、DrawCalls、显存、GC、FPS 和 1% low | 未实测。单灯资源预算属于设计配置 |

宿主选点检查可运行 Tools/SchoolShadows/run.sh。生命周期检查在 Tools/SchoolPlacement/RuntimeHost/run.sh。逐图灯位和机位见 [siting.csv](siting.csv)。

URP 附加灯循环、ShadowCaster 与软阴影配置参考 [Unity 6 附加灯 Shader 文档](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/use-built-in-shader-methods-additional-lights-fplus.html)、[Unity 6 自定义 Shader 阴影文档](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/use-built-in-shader-methods-shadows.html)与 [Unity 6 URP Light 文档](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/light-component.html)。
