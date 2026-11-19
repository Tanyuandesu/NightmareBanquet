# Phase 5.3 B：修复 SOFT 墙影回归 + 补齐 B3 / B4

工作分支：`feat/procedural-haunted-school-v1`。推荐 GPT-6.1 Sol High 在 ChatGPT Work 执行。

## 前置事实与范围

- 先读 `AGENTS.md`、`docs/haunted-school-phase5-3-real-time-shadows.md`、`docs/haunted-school-phase5-3b-actor-shadows.md`、`docs/school-realtime-shadows/actor-shadows.md`、[Issue #2](https://github.com/Tanyuandesu/TaninSokuJigoku/issues/2)。
- 用户已经提供原生 Unity 6.0.61f1/D3D11 实机截图：PixelLab 2D Body+Bat Alpha ShadowCaster 在 HARD 和 SOFT 存在，WALK/ATTACK 改变轮廓。**不能推翻这一成功结果**。
- 当前硬问题：同 Seed 同机位的 `HARD` 大面积墙影在 `SOFT` 中几乎消失。必须排查 GPU/URP 与 Shadow Map，不许只调暗全景、不许 AO/椭圆暗斑冒充。
- 检测版本以最新 HEAD 为准。`cbbde88fa94ae9a6b3f0beb5fb41990ae5fb9e3b` 新增两张 `HARD-WALL-ONLY.png` / `SOFT-WALL-ONLY.png` 的隔离诊断，它们是在**同一机位仅停用角色投影代理**的情况下生成（此诊断本身尚未在原生 Unity 实测）。
- 基础 Lighting C Dramatic、校舍比例 C、原有地图/AI/判定/子弹/武器/角色动画与 A 单灯阴影试验保持不变。
- 严格只在 Phase 5.3 B 工作，**不开始 C 的多灯调度，也不进入 Phase 6，不 merge main**。

## Checkpoint 1：立即定位并修复 Issue #2

1. 先要求/运行 Windows D3D11 50 格 Seed `2594799375` 的 `Tools → Haunted School → Phase 5.3B Capture student → Bat`，取得 `OFF/HARD/SOFT` + `HARD-WALL-ONLY/SOFT-WALL-ONLY`，保存 `pose.txt` 与 Frame Debugger Shadow Map 捕获；若执行环境没有 Unity，**不得猜测断言哪个 Shader/Bias 必定是根因**。
2. 对比墙体 caster 是否在 HARD 和 SOFT 都被写入 Additional Light Shadowmap、是否变了 shadow atlas 面、精度、Soft keywords、lightData、ShadowStrength、阴影采样函数。再比较关闭角色 caster 后墙影是否恢复，以区分 Actor 交互与纯 URP 软阴影问题。
3. 采用最小改动修复实因：禁止大范围更改 C Dramatic 基础亮度，禁止用全局暗化掩盖。保留角色的 alpha clip 轮廓、走/攻变化、武器关联及原先 A 的墙体投影。
4. 重新以固定 Seed、固定机位分别导出 OFF/HARD/SOFT。需要 HARD/SOFT 的同一墙体遮挡区域都存在投影，SOFT 仅在边缘更柔和。之前 Issue #2 的 `x=700,y=520` 处差异是重现线索，修复不以单像素相等作为唯一判据；用视觉区域/屏幕位置与 Frame Debugger 结合。
5. 第二组回归：原 A 的 50格 Seed `3256626108`，保证 Phase 5.3 A 没坏。若无 Unity 原生环境，只可提交待验证修复和本地复现工具，不得宣称 Issue #2 已关闭。

## Checkpoint 2：B3 真实角色覆盖

- 用现有 `HellSchoolActorShadowCaster` 的真实 ShadowCaster Pass，不另写软阴影假贴片。
- 测 PixelLab A-E 的真实身体与武器：Bat、Megaphone、Grimoire（Open/Closed Book）、Fists（只一个身体代理）、RedPen（无独立不可见武器代理）、Boss（含魔炮动作）。
- 测 `HellEnemyPixelVisual`、`HellRusherVisual`、`HellBossVisual`：攻/逃/受击/死亡和现有程序像素纹理中的 alpha 变化。若实际 alpha 轮廓不变，不能声称已有轮廓变化；区分动画变色与轮廓变化。
- 补可重复 Editor GameView 截图工具：每种角色至少一个固定机位展示、普通战斗里 4/10/20 名敌人时的真实投影；截图和 Frame Debugger 可同时确认相应代理，不能只是日志里有名字。
- 检查贴片方向：人物走动、攻击、玩家转向、灯位相对方位、死亡时代理与主体一致；无 Collider、不会改变射线、头/身 Hitbox、Boss 弹幕/攻击。

## Checkpoint 3：B4 稳定性、性能和交付

- 30 Seed (36/50/72 各 10)、Original/A/C 比例，20 次 PlayMode 重建/返回标题/训练/重新开始/关闭 Pilot 的代理/Renderer/Light/Material/Mesh 生命周期，错误/泄漏统计。
- 真实性能：Editor 或 Windows Player、同机位、相同 Seed、OFF/HARD/SOFT 分档，各收集预热后 300 帧 CPU/GPU ms、DrawCalls、GC Alloc/frame、Additional Lights Shadowmap 代价；尽可能覆盖 4/10/20 名敌人（如灯位附近人数不够，必须记录实际活动 ShadowCaster 人数，不能冒称20人测试）。
- Unity D3D11 Shader 0 编译错误、普通战斗 0 例外刷屏，不能复发 `sample`/`point` HLSL 保留字和 `MaterialPropertyBlock` 构造期 UnityException。
- 真实 FPS 画面的角色影子不能被 C Dramatic 光场覆盖、不能吞掉蓝/黄弹、紫弹、Boss 魔炮或红色近战弧辨识。
- 若工具环境不能原生启动 Unity，则提交原生测试菜单、日志裁剪方法、清楚的“待本机验证”矩阵，不伪造通过。

## 完成报告

每个 Checkpoint 列出 commit SHA、代码路径、根因证据、已修与未修、真实 Unity 版本/管线/图形 API、截图目录和性能原始来源。没有真实证据的项目标为未测。Issue #2 仅在墙影 SOFT 实机回归通过后关闭。

**停在 B 的用户实机验收**。由用户明确确认后，再开始 Phase 5.3 C 的全校舍活动实时灯。
