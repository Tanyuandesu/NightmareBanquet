# Phase 5.3 Milestone B 角色投影

B 复用用户已验收的单盏实时 Point Light 与 URP 附加灯阴影图。启动 A Pilot 后，HARD 和 SOFT 会启用灯范围内的角色投影。OFF 立即清除角色代理。正常开局仍是 C Dramatic。原有 A 捕图只拍墙体，结束后恢复原来的角色投影设置。

## B1、B2 · 本机一键截图

1. 用 Windows Unity 6.0.61f1、URP 17.0.4、D3D11 打开 SampleScene，按 BEGIN 进入非训练战斗。将地图设为 **50 格、Seed 3256626108**，使用 Proportion C，GameView 建议固定 640×360。选点验证已确认会使用 A 的灯格 **(14,42)**。
2. 从 **Tools → Haunted School → Phase 5.3B Capture student → Bat** 开始。F3 可保持打开。工具冻结游戏、临时隐藏设置面板，并使用正式 PixelLab 视觉组件建立一名展示学生。展示对象无血量、AI 或 Collider。也可选择 **Grimoire、Fists、Megaphone**。保持 GameView 活跃、鼠标静止。
3. 在 **Artifacts/SchoolActorShadows/地图大小-Seed-时间** 查看 **OFF、HARD、SOFT**，三帧均为同一学生的 Idle，灯、墙体代理、镜头位置和 FOV 一致。检查 HARD 是否出现贴地的人形和独立武器轮廓，SOFT 是否出现同一轮廓的柔边，OFF 时是否消失。
4. **WALK-2、WALK-6** 分别取行走帧，后者让学生沿地面移动 0.23 格。**ATTACK-2、ATTACK-5** 固定站位，取两段攻击姿势。若武器缺少专用攻击身体图，记录中会注明，展示则沿用原有武器摆动。
5. **pose.txt** 记录环境、灯位、角色位置、Atlas、UV、代理数，以及原地转动镜头 90°、180° 时的代理位置与世界旋转。工具核对转镜头前后的代理记录，再返回固定机位。转向时人物会离开画面，转头验证输出代理数据，PNG 用于同机位比较。
6. 捕图失败时查看 Unity Console 和输出目录中的 console.txt。在 Frame Debugger 的 **Additional Lights Shadowmap**，确认 HARD/SOFT 下有 **Actor alpha shadow** 的 ShadowCaster 绘制。工具结束时移除展示角色并恢复灯档、机位、时间和 F3 状态。

## B3 · 战斗角色

| 角色 | 投影内容 |
|---|---|
| PixelLab 学生 A–E 与同脚本皮肤 | 身体当前动画节奏。Idle/Walk 使用灯视角八向 UV，攻击使用现有 South 图集 |
| Bat 与 Megaphone | 按可见性启用。复用当前帧与握点计算，按灯视角重新取八向武器格 |
| Grimoire | 现有开闭书本纹理、悬浮高度与形状 |
| Fists、RedPen、PixelLab Boss | 身体及其原有动作图。不可见的独立武器层不会投影 |
| 回退 Shooter、Prefect、Warden、Rusher、Boss | 使用正在播放的像素纹理。如果原像素画只改变颜色，该帧的 alpha 轮廓也会保持相同 |

正式敌人可在非训练战斗中用 **F3 → START WALL SHADOW PILOT → MOVE TO WALL SHADOW TEST VIEW → SOFT** 验证。关 F3 后引敌人走到灯附近。对于回退敌人与 Boss，Frame Debugger 的代理名称可与 Hierarchy 的原敌人对应。角色离开灯范围、死亡或视觉停用后移除代理。**END PILOT**、返标题、重开和退出 Play Mode 清理整套代理。

角色与阴影使用独立的 Renderer。Pilot 共享一张 Quad Mesh 和一个材质，活跃的角色层用 PropertyBlock 传当前纹理与 UV。PropertyBlock 在 Pilot 初始化时创建。像素纹理由角色视觉持有。新 Shader 只有 ShadowCaster Pass，使用与墙体相同的 punctual light bias 和 clamping，以 0.5 alpha 阈值写入阴影图。投影卡片在水平面朝向灯，距离直接从实际 Light 取。若灯刚好在正上方，PixelLab 用角色世界面向作为后备。

## B4 · 已执行的检查与实机待测

| 项目 | 当前结果 |
|---|---|
| 灯位与镜头选点 | 30 Seed × Original/A/C 的 90 组墙体选点通过，60 组找到一键角色捕图机位。指定验收 Seed 有角色机位 |
| 代理和回归 | 宿主 20 轮通过。检查灯距裁剪、镜像 UV、换帧复用、主动移除、OFF 移除、缺 Shader 时墙影试验保持可用，以及资源计数回到基准。既有 186 组校舍宿主检查通过 |
| B1、B2 GPU | Windows D3D11 的 Shader 编译、Soft/Hard 实际画面和动作轮廓待上述菜单验收 |
| B3 GPU | 各武器及回退敌人、Boss 的实际投影待验收 |
| B4 GPU | 原生 20 轮清理、Windows Development Build、单灯 4/10/20 角色的 CPU/GPU/DrawCalls/GC 尚未测量 |

Tools/SchoolShadows/run.sh 复核选点，Tools/SchoolPlacement/RuntimeHost/run.sh 复核宿主生命周期。日志里的 Shader 缺失是故障注入。

测性能时固定 Seed 与分辨率，预热后在同机位为 OFF、HARD、SOFT 各记录 300 帧。在实际 4、10、20 名角色均位于试验灯范围内时打点，Frame Debugger 里的代理层数另记。若进灯范围内的人数不到目标，记录实际人数。核对渲染线程、Additional Lights Shadowmap GPU 时间、DrawCalls 和 GC Alloc。20 轮返标题、训练、重开可观察 Hierarchy 中的 School shadow pilot 和 Memory Profiler 的共享 Quad/材质。此阶段仍是一盏灯。
