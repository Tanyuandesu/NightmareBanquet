# 退魔盛宴 / Nightmare Banquet · 品牌與影片基準

## 统一名称

| 场景 | 公开名称 |
| --- | --- |
| 繁體中文正式名 | **退魔盛宴** |
| 简体中文 | **退魔盛宴** |
| English / Windows Build / recommended GitHub repository slug | **Nightmare Banquet** / `NightmareBanquet` |
| 日本語作品展示名 | **退魔の饗宴（たいまのきょうえん）** |
| 艺术计划归属 | **遠東瘋人院 / Far East Madhouse** |
| 宣傳語 | **向心魔開火。** |
| English trailer line | **FACE YOUR NIGHTMARE.** |
| Japanese trailer line / in-game slogan | **心の闇を撃ち抜け。** |

在正式宣傳、新影片與作品集封面中，統一使用 `退魔盛宴` / `Nightmare Banquet`。`他人即地獄` / `Hell Is Other People` 是原型舊名；`破魘` / `Break the Nightmare` 是短暫使用過的過渡名稱，僅保留於開發歷史。C# 命名空间 `TaninSokuJigoku`、源码文件名和 Unity GUID 不需要为了视觉品牌改动。

## 玩家向作品简介

### 繁體中文

在程序生成的異常校舍中，黑影徘徊，規則自行滋長。玩家持槍與不明人形和心中夢魘展開一場荒誕的退魔盛宴。究竟是你獵殺夢魘，還是夢魘正在享用你？《退魔盛宴》是一款復古風格第一人稱射擊遊戲，隸屬《遠東瘋人院》系列。

### 日本語（作品集與影片說明）

『退魔の饗宴（Nightmare Banquet）』は、プロシージャル生成された異常な校舎を舞台にしたレトロスタイルのFPSです。敵は生徒ではなく、姿の定まらない黒い人影や悪夢の象徴として描かれます。プレイヤーは限られた手段で恐怖と向き合い、戦い続けます。個人作品集「Far East Madhouse」の一作品です。

### English

**Nightmare Banquet** is a retro first-person shooter set inside an anomalous, procedurally generated school. Its enemies are faceless shadow apparitions, not students. Face a relentless banquet of fear and resistance as you fight through shifting corridors and confront your inner nightmares. Part of **Far East Madhouse**.

## 游戏 UI 和技术边界

- 日本語標題畫面正式展示：`退魔の饗宴` + `NIGHTMARE BANQUET`；口號：`心の闇を撃ち抜け。`。繁體中文正式名稱仍為 `退魔盛宴`。
- 保留角色当前 alpha 轮廓、动作 UV、独立武器叠层和身体/武器真实动态阴影。Boss 保留现有紫色轮廓。
- 不重做地图、AI、命中框、武器数值、子弹、菜单流程和任何角色动画状态机。
- 日語標題含有 `饗`、口號含有 `闇`、`撃` 等漢字：Unity UI 優先使用作業系統的日語字體，逐字確認字形支持；如找不到合適字體，使用英文回退而非顯示方塊。仍需在 Unity Windows/D3D11 GameView 驗收。
- Unity 项目目录和 namespace 可以继续使用旧技术标识。**仓库更名应保留 Git 历史及所有分支，不要重建或强制推送。**

## 宣传片（适合近期日本求职作品集）

**推荐总长 45–65 秒**，画面以 16:9、1080p 优先；游戏像素美术保持像素清晰而非模糊拉伸。

| 时间点 | 视频内容 | 屏幕文字 |
| --- | --- | --- |
| 0–4 秒 | 日語新標題 / 暗校舍 | `退魔の饗宴 / NIGHTMARE BANQUET` |
| 4–12 秒 | 校舍走廊/门洞/程序生成布局，呈现空间氛围 | `A SCHOOL WITH NO CERTAIN RULES` |
| 12–25 秒 | 普通黑影敌人的走路、攻击和玩家回击，重点避开人类制服外观 | `FACE THE SHADOWS` |
| 25–38 秒 | 左轮、霰弹枪、闪避与敌人弹幕，快节奏但每段镜头应可读 | `RETRO FPS / DYNAMIC COMBAT` |
| 38–50 秒 | 紫色轮廓 Boss、魔炮与异常灯光/墙影，表现特色 | `CONFRONT THE NIGHTMARE` |
| 50–60 秒 | 新標題 / `Far East Madhouse` / GitHub or portfolio URL | `退魔の饗宴 / NIGHTMARE BANQUET` |

**录制建议：** 最好提供一段无解说、无第三方音乐版权问题的完整录屏或数段命名清楚的原始片段；场景切换间保留 2 秒左右余量。优先录到黑影敌人轮廓清楚、紫色 Boss、两种武器与正常游戏中的校舍灯影；尽量收起 F3/Profiler/Scene/Game 工具 UI。录屏里出现旧标题则把片段用于玩法镜头，不用作开场 Logo。正式剪辑素材以上传文件实际内容为准，不能用测试展示片段冒充正常游玩成果。

## GitHub rename checklist

仓库现名 `Tanyuandesu/TaninSokuJigoku`，擬更名為 `Tanyuandesu/NightmareBanquet`。在 GitHub 网页仓库 **Settings → General → Repository name** 修改后：

1. 更新公开作品说明书、履历书、视频说明与网站中的 GitHub URL（通常旧 URL 会重定向，但应尽快替换）。
2. 本地 `git remote set-url origin https://github.com/Tanyuandesu/NightmareBanquet.git`。
3. 检查 Work 连接与 PR 所引用的仓库全名；不要变更 `main` 的内容或合并当前分支。
4. 如有任何固定仓库名的 CI、GitHub Pages 或其他外链，再逐项迁移。

命名更新与 Nightmare Shader 的视觉验收是两项独立条件。改名完成不代表黑影美术已原生测试通过。
