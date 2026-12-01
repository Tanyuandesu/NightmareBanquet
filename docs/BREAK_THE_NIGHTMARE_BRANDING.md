# 破魘 / Break the Nightmare · 品牌与视频基准

## 统一名称

| 场景 | 公开名称 |
| --- | --- |
| 繁體中文正式名 | **破魘** |
| 简体中文 | **破魇** |
| English / Windows Build / recommended GitHub repository slug | **Break the Nightmare** / `BreakTheNightmare` |
| 日本語作品展示名 | **悪夢を撃ち抜け** |
| 艺术计划归属 | **遠東瘋人院 / Far East Madhouse** |
| 宣傳語 | **向心魔開火。** |
| English trailer line | **FACE YOUR NIGHTMARE.** |
| Japanese trailer line | **心の悪夢に立ち向かえ。** |

在正式宣传和新视频封面中不再使用 `他人即地獄` / `Hell Is Other People` 作为游戏现名。它是旧项目名称，可以在开发历史中写作 *formerly known as*。C# 命名空间 `TaninSokuJigoku`、源码文件名和 Unity GUID 不需要为了视觉品牌改动。

## 玩家向作品简介

### 繁體中文

在程序生成的異常校舍中，黑影徘徊，規則自行滋長。你無法確定它們究竟是誰，只能持槍直面盤踞於心中的夢魘。《破魘》是一款復古風格第一人稱射擊遊戲，隸屬《遠東瘋人院》系列。

### 日本語（作品集與影片說明）

『悪夢を撃ち抜け（Break the Nightmare）』は、プロシージャル生成された異常な校舎を舞台にしたレトロスタイルのFPSです。敵は生徒ではなく、姿の定まらない黒い人影や悪夢の象徴として描かれます。プレイヤーは限られた手段で恐怖と向き合い、戦い続けます。個人作品集「Far East Madhouse」の一作品です。

### English

**Break the Nightmare** is a retro first-person shooter set inside an anomalous, procedurally generated school. Its enemies are faceless shadow apparitions, not students. Fight through shifting corridors, confront your inner nightmares, and survive the rules of a place that refuses to make sense. Part of **Far East Madhouse**.

## 游戏 UI 和技术边界

- 标题画面正式展示：`破魘` + `BREAK THE NIGHTMARE`。
- 保留角色当前 alpha 轮廓、动作 UV、独立武器叠层和身体/武器真实动态阴影。Boss 保留现有紫色轮廓。
- 不重做地图、AI、命中框、武器数值、子弹、菜单流程和任何角色动画状态机。
- 中文标题中的 `魘` 必须在 Unity Windows/D3D11 GameView 实测字形渲染；如 Unity 默认字体缺字，暂时以英文标题为可读回退，再处理字体资源。不能把字体方块当作验收完成。
- Unity 项目目录和 namespace 可以继续使用旧技术标识。**仓库更名应保留 Git 历史及所有分支，不要重建或强制推送。**

## 宣传片（适合近期日本求职作品集）

**推荐总长 45–65 秒**，画面以 16:9、1080p 优先；游戏像素美术保持像素清晰而非模糊拉伸。

| 时间点 | 视频内容 | 屏幕文字 |
| --- | --- | --- |
| 0–4 秒 | 新标题 / 暗校舍 | `破魘 / BREAK THE NIGHTMARE` |
| 4–12 秒 | 校舍走廊/门洞/程序生成布局，呈现空间氛围 | `A SCHOOL WITH NO CERTAIN RULES` |
| 12–25 秒 | 普通黑影敌人的走路、攻击和玩家回击，重点避开人类制服外观 | `FACE THE SHADOWS` |
| 25–38 秒 | 左轮、霰弹枪、闪避与敌人弹幕，快节奏但每段镜头应可读 | `RETRO FPS / DYNAMIC COMBAT` |
| 38–50 秒 | 紫色轮廓 Boss、魔炮与异常灯光/墙影，表现特色 | `CONFRONT THE NIGHTMARE` |
| 50–60 秒 | 新标题 / `Far East Madhouse` / GitHub or portfolio URL | `BREAK THE NIGHTMARE` |

**录制建议：** 最好提供一段无解说、无第三方音乐版权问题的完整录屏或数段命名清楚的原始片段；场景切换间保留 2 秒左右余量。优先录到黑影敌人轮廓清楚、紫色 Boss、两种武器与正常游戏中的校舍灯影；尽量收起 F3/Profiler/Scene/Game 工具 UI。录屏里出现旧标题则把片段用于玩法镜头，不用作开场 Logo。正式剪辑素材以上传文件实际内容为准，不能用测试展示片段冒充正常游玩成果。

## GitHub rename checklist

仓库现名 `Tanyuandesu/TaninSokuJigoku`，拟更名为 `Tanyuandesu/BreakTheNightmare`。在 GitHub 网页仓库 **Settings → General → Repository name** 修改后：

1. 更新公开作品说明书、履历书、视频说明与网站中的 GitHub URL（通常旧 URL 会重定向，但应尽快替换）。
2. 本地 `git remote set-url origin https://github.com/Tanyuandesu/BreakTheNightmare.git`。
3. 检查 Work 连接与 PR 所引用的仓库全名；不要变更 `main` 的内容或合并当前分支。
4. 如有任何固定仓库名的 CI、GitHub Pages 或其他外链，再逐项迁移。

命名更新与 Nightmare Shader 的视觉验收是两项独立条件。改名完成不代表黑影美术已原生测试通过。
