# 《他人即地獄》Phase 5.1：克制的動態光影異常與正式遊戲接入

> 實裝建議：**ChatGPT Work / GPT-6.1 Sol High（高）**。本階段以 Unity 即時視覺、Shader 與生命週期工程為主；Phase 5 Astra 已完成靜態制度異常的核心邏輯。
>
> 唯一工作分支：`feat/procedural-haunted-school-v1`；Phase 5 基準提交 `dbe04f9cd09d68824cb3bf52d51edad0b62a6603`。動工前讀取最新 HEAD 與 `AGENTS.md`；不要 merge main，不提前開始 Phase 6。
>
> **直接實裝、測試、提交**，不是只提出提案。

## 1. 設計命題

玩家已認可 Phase 4.1 的空間秩序，希望 Phase 5 進一步有少量恐怖遊戲式的**動態／光影異常**，但不要過多。背景應該在正常狀態佔據絕大多數時間；少數走廊燈光猶豫、光暗沿著牆面偏移或不合理的影子一閃而過，才讓玩家懷疑校舍是否真的靜止。

**不是**把所有燈改為閃爍、紅光警報、忽明忽暗的整圖顯示、快速頻閃、鬼怪剪影亂跑或 jumpscare。

本輪以局部、安靜、低頻、非戰鬥干涉為準。動態異常只是 Phase 5 現有制度性矛盾的環境層，不承擔玩法傷害或引導目標；異常文案仍是暫定素材，不更改世界觀。

## 2. 真實工程限制：不能把 Light 當萬能解法

請首先閱讀並核實：
- `Assets/Scripts/HellSchoolArchitecture.cs`：建築使用獨立 `HellSchoolArchitecture` Shader，表面按 12 格 Chunk 分組並合批；不要在每幀重建整個 Chunk。
- `Assets/Scripts/HellSchoolArchitecturePlan.cs`：`IReadOnlyList<HellSchoolLampSite> Lamps` 有燈位、方向、走廊標記；LampTube/LampHousing 是 `Surfaces` 中與其他塗裝共享材質及合批的表面。
- `Assets/Scripts/HellSchoolGeometry.cs`：統一視覺層及地圖生命周期，C 比例 (牆高 1.5 / 人物 .96 / 眼高 .7)，Original/A 仍可切換。
- `Assets/Scripts/HellSchoolZones.cs` / `HellSchoolOrderedPlacementPlanner.cs`：選擇有意義的 CorridorSegment/Common/Quiet 區域，避開與門框、窗框、黑板、公告欄重疊。
- `Assets/Scripts/HellSchoolInstitutionPlan.cs` / `HellSchoolPropPlacementView.cs`：已有 NORMAL/ANOMALOUS 文字內容切換，正式 PlayMode 預設 Normal；F3 已有 SCHOOL INFO 按鈕。
- `Assets/Scripts/HellGameBootstrap.cs`、`HellTunePanel.cs`、`HellRuntimeProportions.cs`：正式 Run 與訓練、F3、R/T 重建、暫停/標題 UI。
- 現有敵人、彈幕/Boss 特效、Unity URP Camera 的相關實際路徑，確認視覺層的深度順序與戰鬥畫面可讀性。

**建議使用受控的少量局部覆蓋視覺層（燈面獨立覆蓋或局部輕微明暗貼片）**，而不是在 Unlit 預設架構上盲目新增 Unity Point Light 或替每個燈生成獨立 Animator/材質實例。任何 Shader/材質改動需有舊系統回退；不得破壞 Phase 2 建築合批。

## 3. 三種可復用的動態效果（第一版只需要其中兩種完整可用，第三種可在安全時添加）

### E1 燈管「遲疑」 / Fluorescent Hesitation（必做）
選擇有真實 `Lamps` 的局部走廊（或可靠公共區域），一盞燈先緩慢變暗到正常亮度的約 70–85%，停留 0.3–1.2 秒，再平滑恢復。約 2–4 秒內完成。
- 禁止突然全黑、快速高對比頻閃、整條走廊同時失明；不能影響玩家射擊所需的敵人/彈幕亮度。
- 視覺上不能只有燈的裝飾網格變色、旁邊看不出任何關聯；若能低成本實現可加入小片天花/牆面亮度變化，但必須局部、很淡。
- 原來燈管在合批 Mesh 中，請實現可回退的局部覆蓋或適度拆出**僅少量可異常燈位**的專用表面；不要每幀重建合批，也不要把所有燈變成一燈一 Renderer。

### E2 不合時宜的移動陰影 / Misplaced Shadow（必做）
在合格、空置且遠離戰鬥視野的**實牆**表面上，出現一條低對比、沒有來源的長影。沿牆面慢慢移動約 1–2 格，1.5–3.5 秒後淡出。
- 不使用人形或怪物剪影；不可被當成敵人、可射擊對象、可穿過牆面的實物。
- 使用沒有 Collider 的半透明局部網格/深度正確的 Material，貼附真實牆面，不能穿過門/窗/黑板；禁止直接把貼片懸空在走廊中央。
- 不要因為 FPS 玩家回頭造成陰影跟著相機轉，應當綁定世界牆面，而非螢幕 PostProcess。
- 若 Render Pipeline 不適合透明貼片，允許替代為短暫的低對比牆面明暗帶，但要在實際 Unity GameView 中確認可見且不穿模。

### E3 走廊光照的緩慢錯位 / Corridor Drift（選做）
最多 2–3 盞**相鄰且確實存在**的燈按順序發生輕微亮度滯後，形成燈光慢慢向走廊深處移走的錯覺。全程 3–6 秒，最後完全恢復。
- 需沿 Phase 1/4 的真實走廊方向分組；不是隨機對全圖燈逐盞抽獎。
- 一次不超過 3 盞，且不能造成連續高速閃爍。如果 E1 已滿足目標，E3 可不做，不能為湊類別擴大複雜度。

**未實裝的類型不得在最終報告中宣稱完成。** 初版不加入音效，先專注視覺與性能；如音效已有安全可用接口，可留擴充點但不提前製作。

## 4. 動態規則：少、偶然、可重現

- 建議第一版**前 20–35 秒保持正常**，之後只有玩家位於合格走廊/公共區域附近時才允許觸發；每局可 0 次。初期平均 60–120 秒才出現一次候選事件，事件間冷卻至少 75 秒；每局強視覺事件最多 1 次，總動態事件建議 0–3 次（視實際遊戲時長與可用位置而定）。以上參數要可配置、可在 Editor 測試調整。
- **同一時刻最多一個事件**。遇到不合適空間，跳過，不要改成在玩家身邊強行發生。
- 必須有位置感與距離條件：可在玩家視野邊緣、遠處走廊出現；不要讓事件每次都必然正好在玩家準星中央觸發，也不要用玩家的視線方向當唯一決策依據。
- 避免在開局、死亡、標題、結果、暫停/F3、訓練關鍵驗收、Boss 大招明顯前搖與高壓彈幕期啟動。若無穩定安全的戰鬥狀態接口，**不要修改 AI/Boss 程式**，只在「距離玩家/敵方視覺負荷」等可安全判斷條件下抑制觸發；已有事件可平滑結束。
- 事件位置與種類由 map Seed + Zone/Lamp/WallSite + 獨立 salt 決定，不消耗任何 `UnityEngine.Random` 或 gameplay RNG。時間進度是 runtime state machine，使用 gameplay 能暫停的時間源（如受 Time.timeScale 影響的 deltaTime），不依賴系統時鐘與影格數決定“地圖本身的異常類型”。實時觸發與玩家路徑有關，要說明可重現的範圍。
- 視覺安全：**禁止快速頻閃與全屏閃白**，不得加入強烈高對比週期亮暗；主要使用漸變，保留接近原本的場景亮度，非異常區始終正常。提供 Dynamic OFF 以及可選強度 LOW 的可用切換入口，正式模式預設為保守低強度。

## 5. Phase 5 靜態資訊接入、控制模式

- 正式非訓練 Run **預設包含 Phase 5 的稀疏文字/時鐘異常**，使玩家自然遇到這所學校的矛盾；保留 F3 中 NORMAL / ANOMALOUS 比較功能。
- 動態層應有**獨立 ON / OFF**；Normal info 模式應能關閉文字異常，但保留有序的普通公告和鐘。為讓開發者明確對照，Editor 提供 `Force E1/E2`（不須等待）及「正常／動態」同機位截圖測試入口。開發預覽選項不可污染正式 Run 的 Seed RNG。
- 非正式 PlayMode（Title/Training/Gallery）不強制啟用任何異常；診斷切換與正式遊玩出現頻度分離。
- R/T、Original/A/C 切換、標題/正式模式/訓練切換需要重建合法視覺狀態並釋放前次 Overlay；切換 Off/Legacy 裝飾時不得繼續持有一組孤立文字道具或造成空引用。
- 不新增搶佔 F3、F7–10 或 M 的快捷鍵，修改 UI 時請確認所有既有控制可以操作。
- 異常切換不得重置玩家 HP 或戰鬥進度（若既有模式重建整局，必須有明確提示；優先使動態層獨立控制）。

## 6. 技術分層與生命週期

建議：
- `HellSchoolDynamicAnomalyPlan`：從 `HellSchoolArchitecturePlan.Lamps`、Zone/WallFaces/有序 Placement 取候選；記錄 Seed、事件類型、合法地點、參照點、優先級、限制理由。完全可在 CPU 測試，不生成 GameObject。
- `HellSchoolDynamicAnomalyDirector`：單一運行時狀態機，負責附近觸發、事件節流、淡入/淡出、暫停與重建重置；只有少量活躍視覺。
- `HellSchoolDynamicAnomalyView`：負責少量無碰撞幾何/材質、淡出和立即失活、銷毀。若使用 Shader/URP，使用共享材質與 PropertyBlock/有限實例；不要每幀配置 Mesh/Material/Texture/字符串/重建整段學校。
- 若可以更簡潔，也可合併 View/Director，但 Plan、可配置規則、可測試功能不能省略。
- 宿主盡可能從 `HellSchoolGeometry` 或既有場景 owner 創建與釋放，強調新效果不影響已合批的牆、天花與地面材質，以及舊 Phase 5 道具的正常/異常替換。
- Shader 缺失或事件建構失敗必須安全回退到靜態校舍，不得黑屏、無法開局。
- 不允許額外的 Collider、NavMeshObstacle、Light 光源干擾敵人 LOS、真實碰撞或射線，不更改地圖 XZ、Player Camera FOV、眼高、敵人受傷狀態、Boss AI、武器、彈幕判定及戰鬥難度。

## 7. 測試與驗收

### 自動
- 沿用 30 個固定 Seed（36、50、72 各 10），Original/A/C 三比例 + 訓練圖，分析有效燈位與陰影牆面候選、異常密度、位置重合、事件排序、Seed 再現，**候選不足可零事件**。
- 確認正常校舍、Phase 4.1 道具種類/位置、Phase 5 字段内容不因啟用/禁用動態層而改變；原地圖 RNG、碰撞體、NavMesh、敵方攻擊判定不變。
- Unit/宿主測試事件狀態機從 idle→warming→active→fade→idle、取消/重新建圖/暫停/模式切換，和 20 次 Build/Release，不留臨時資源。若缺 Unity Editor，必須註明相容宿主未等於原生。
- 對不同 FrameRate 或 deltaTime 模擬確認淡入/淡出與發生概率/時序不會嚴重依賴影格速度。無每幀 GC 大幅增長。
- 測試 E1/E2 的動態「未啟動/啟動/恢復」狀態，恢復後所有場景亮度、顏色與資源計數回到基準。

### 可視化（必須）
- 至少 6 組同 Seed 的**真實 FPS 同機位**正常/進行中/恢復後畫面，展示 E1 和 E2；若捕圖需進 Editor 手動操作，提供可靠的 Editor Force/Step/Freeze 工具，能不用等待自然事件採到三個狀態。
- 加上 1 個短動態視頻/或連續幀圖，能證明是時間上的變化，而不是三張不同靜態圖。
- CPU 只是規劃輔助圖，不得當成 Unity 原生渲染證據。沒有 Unity 可用時交付可用 Editor 工具、可核對報告並明確未驗證。
- 实际 PlayMode 觀察至少 20 隨機 Seed：玩家是否偶然察覺、是否打斷戰鬥、是否產生暈眩/強閃、距離與遮擋問題。
- 量測生成耗時、每事件 CPU、GC、Renderer/Material、FPS 與重建資源；Unity Profiler 數據必須實測而非推估。
- 用無敵人與高壓 Boss 弹幕兩種情境測試；怪異光影不得犧牲傷害辨識、敵人輪廓或 Boss 技能。

## 8. 交付與停止點

全部改動提交到分支 `feat/procedural-haunted-school-v1`，不 merge main，不進 Phase 6。最後提供：
1. Commit SHA、文件列表、核心事件分層/控制方式；
2. E1/E2（及可選 E3）的正常/異常/回復示例，附清楚的狀態圖、真正可見的畫面；
3. 30 Seed 事件規劃/密度與安全稽核、Unity 宿主/真實 PlayMode 測試區分；
4. 真正的 PlayMode 強制觸發/拍攝/正常自然觸發步驟；
5. 動態默認與 F3/Editor 關閉/切換方式，確認正式 Run 的靜態文字異常默認開啟；
6. 性能、資源釋放、風險、尚未完成項目；
7. 哪些效果要由使用者做藝術驗收，特別是 E2 是否「像不合理的影子而不是 UI Bug」。

真正的成功標準不是在每場戰鬥都看見光影，而是**校舍在大部分時間看似正常，偶爾有一個局部現象讓玩家懷疑剛剛的視覺經驗**。
