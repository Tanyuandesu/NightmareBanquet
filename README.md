# 退魔の饗宴 | NIGHTMARE BANQUET

**心の闇を撃ち抜け。**  
Unity / C# で個人制作した、プロシージャル生成型のレトロFPSです。異常な校舎を探索しながら、人の形をした黒い影や悪夢の化身と戦います。「遠東瘋人院 / Far East Madhouse」作品群の一作です。

**[▶ プレイ動画を見る（Google Drive／約78秒）](https://drive.google.com/file/d/1CSmcG6NMhmipoDMO5PzoMOxfd76ytI9f/view?usp=drive_link)**

**作品名：** 退魔の饗宴（たいまのきょうえん）／Nightmare Banquet  
**ジャンル：** レトロスタイル・ファーストパーソンシューティング  
**開発環境：** Unity 6000.0.61f1 / C# / Universal Render Pipeline (URP)  
**開発形態：** 個人制作

## ゲームの特徴

- **プロシージャル生成の校舎：** Seed に基づいて部屋・廊下・接続経路を構築し、探索のたびに異なる空間を生成。マップには教室や廊下に関する情報、装飾、空間配置ルールを組み込んでいます。
- **独自の戦闘システム：** リボルバーとショットガン、回避アクション、近距離ダメージによる回復などを組み合わせた持久戦。
- **個性の異なる敵AI：** 接近型・射撃型・狙撃型・弾幕型に加え、突進・回避・特殊攻撃を行うボスが登場。
- **悪夢を表現する敵のビジュアル：** アニメーションの輪郭を活かした黒い人影、寒色の縁取り、ボス固有の紫色のシルエット。
- **異常な校舎の演出：** 施設の痕跡や不規則な環境表現、照明・影の表現を実装し、視覚的な雰囲気を構築。

## 動画の見どころ

短い作品紹介動画では、最初に**部屋・廊下の自動生成結果と実際の探索**を重点的に紹介し、その後に通常戦闘、敵AI、ボス戦を示しています。映像は生成された校舎の探索例であり、録画中にマップを逐次生成している演出ではありません。

## 起動方法

1. Unity **6000.0.61f1** でプロジェクトを開きます。
2. `Assets/Scenes/SampleScene.unity` を開いて Play を押します。
3. タイトル画面「**退魔の饗宴 / NIGHTMARE BANQUET**」で難易度を選び、**BEGIN** でゲームを開始します。

ワールドは実行時に自動構築されるため、手動の Scene 設定や Prefab の配置は不要です。

**操作：** WASD 移動、マウスで視点・照準、左クリックで射撃、右クリック／ホイールで武器切替、Esc で一時停止。F3 は調整・確認用の設定画面です。

## プロジェクト構成

| パス | 内容 |
| --- | --- |
| `Assets/Scripts/` | ゲームプレイ、敵AI、マップ生成、UI、照明など |
| `Assets/Resources/HellNightmareEnemy.shader` | 黒影の描画用 Shader |
| `Assets/Scenes/SampleScene.unity` | 実行時にゲーム世界を構築する起点 |
| `docs/NIGHTMARE_BANQUET_BRANDING.md` | 名称・作品紹介文・動画向けの表記基準 |
| `Tools/` | 自動生成・環境構築などの検証用ツール |

**備考：** プレイヤー向けの名称と内部コード識別子は別に管理しています。シルエット描画には既存のアニメーション素材を再利用しており、技術上のリソース名・Unity GUID は保持しています。

---

**English:** *Nightmare Banquet* is a retro FPS set in a procedurally generated, anomalous school. Explore connected rooms and corridors, fight faceless shadow apparitions, and confront a violet-marked nightmare boss. Built with Unity and C# as part of **Far East Madhouse**.
