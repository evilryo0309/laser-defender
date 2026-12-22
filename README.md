# Laser Defender

> A Unity 2D space shooter practice game in C#, with enemy formations, lasers and a score.

Unity 2D 太空射擊練習專案。2021 年 4 月提交到 GitHub,`.meta` 檔記錄的檔案建立時間是 2018 年 1 月。

## 內容

- 左右方向鍵移動飛船,按住空白鍵連續發射雷射 (`PlayerController.cs`)。
- 敵人依編隊的空位逐一生成,整個編隊左右來回移動。全部被消滅後會重新生成 (`EnemySpawner.cs`)。
- 敵人依機率隨機開火,被擊毀時加分 (`EnemyBehavior.cs`、`ScoreKeeper.cs`)。
- 玩家生命值耗盡後載入 Win Screen 場景。這個場景顯示 "You Lose!" 和分數 (`ScoreDisplay.cs`)。
- 飛出畫面的子彈由 `Shredder.cs` 銷毀。

## 學到的東西

- 用 `Camera.main.ViewportToWorldPoint` 算出畫面邊界,限制飛船和編隊的移動範圍。
- 用 `InvokeRepeating` 和 `CancelInvoke` 做連發。
- 用 `Time.deltaTime` 乘上射速,得到每一幀的開火機率。
- 用 Gizmos 在編輯器內畫出編隊範圍和站位。

## 技術

Unity 2020.3.3f1、C#、Unity UI。

## 執行方式

1. 用 Unity 2020.3.3f1 開啟專案資料夾。
2. 開啟 `Assets/_Scenes/Start Menu.unity`。
3. 按 Play。

場景順序為 Start Menu、Game、Win Screen。
