# Laser Defender

> A 2018 Unity practice game, remade in 2026 as a browser game: four levels, touch controls, and a look of its own.

**[在瀏覽器裡玩](https://evilryo0309.github.io/demos/laser-defender/)** · [Play in English](https://evilryo0309.github.io/demos/laser-defender/?lang=en) · [作品頁 Work page](https://evilryo0309.github.io/work/laser-defender/) · [自己跑 Run it yourself](#自己跑)

2018 年上 Unity 課時做的太空射擊練習，2026 年重做成瀏覽器遊戲。玩法一樣：左右移動，擊落整隊敵人。畫面、聲音和關卡全部重來。

![擊落敵人，腳下的轉盤往前走，分數寫在盤面上](docs/play.gif)

## 玩法

- 手機：按住發射，左右拖曳移動。
- 電腦：方向鍵或 A、D 移動，按住空白鍵發射。滑鼠也可以。
- 暫停：按右上角的暫停鈕，鍵盤是 Esc 或 P。可以繼續、這關重來，或回到標題。離開網頁再回來也會停在這裡。
- 手機直拿、橫拿都能玩。一關玩到一半轉了手機，遊戲會停下來：轉回去就能接著玩，也可以用新的方向重玩這關。
- 四關：隊形、交錯、俯衝、大轉盤。被擊中三次就結束，再試一次會從同一關開始。
- 原作站著不動就能一直贏。現在停下來，敵人會瞄準你。
- 系統設定「減少動態」時，沒有震動、停格和碎片。

## 和 2018 年的版本差在哪

| | 2018 | 2026 |
| --- | --- | --- |
| Unity | 2020.3.3f1 | 6000.7.1f1 (Unity 6.7 LTS) |
| 在哪裡玩 | Unity 編輯器 | 瀏覽器，手機和電腦 |
| 關卡 | 一波敵人一直重來 | 四關，有結局 |
| 站著不動 | 不會輸 | 會輸 |
| 圖、字型、聲音 | 課程附的檔案 | 程式畫的圖、程式合成的聲音、開放授權的字型 |
| 規則的測試 | 沒有 | 有，不用打開 Unity 編輯器的視窗 |

原作留在這個 repo 的歷史裡，最後一個 commit 是 [`b0a1e58`](https://github.com/evilryo0309/laser-defender/tree/b0a1e58e3d4168cb4fc7fb4150d6a3f6ab7c2b72)。

## 程式怎麼分

| 資料夾 | 內容 | 用到 Unity 嗎 |
| --- | --- | --- |
| `Assets/Kit/Core` | 可以重用的規則：曲線、停格、關卡流程、暫停、分數、圖形、聲音合成 | 沒有 |
| `Assets/Kit/Unity`、`Assets/Kit/Web` | 可以重用的外層：畫圖、觸控、播放、網頁建置 | 有 |
| `Assets/LaserDefender/Rules` | 這個遊戲的規則：飛船、敵人、關卡、一場遊戲 | 沒有 |
| `Assets/LaserDefender/View` | 把規則畫到螢幕上 | 有 |
| `tools` | 測試、建置、自動試玩 | |

沒有用到 Unity 的資料夾在 `.asmdef` 設了 `noEngineReferences`，不小心用到就編譯不過。

### 換一種樣子

畫面全部在一個 `Look` 裡。寫一個新的 `Look`，做成 asset，再到 `LaserDefender.unity` 把它指定給 `Game`。規則、聲音和操作都不用改。現在這個是 `Assets/LaserDefender/View/Dial/DialLook.cs`。

## 自己跑

需要 Unity 6000.7.1f1 加 Web Build Support、Unity CLI (`winget install Unity.CLI`)、Node.js 22 以上和 Chrome。全部在背景執行，不會跳出視窗。

```sh
node tools/unity-web.mjs check .            # 需要的東西都裝好了嗎
node tools/unity-web.mjs test .             # 規則和畫面的測試
node --test "tools/test/*.test.mjs"         # 工具和素材清單的測試
node tools/unity-web.mjs build . ../web     # 做出網頁版
node tools/play.mjs ../web                  # 用觸控玩完第一關，再站著不動直到結束
node tools/play.mjs ../web --keys           # 換成鍵盤再玩一次
node tools/pause.mjs ../web                 # 暫停、離開網頁、轉手機，每個按鈕都按過
```

`../web` 是靜態檔案，放到任何網站的任何子路徑都能玩。網址加 `?lang=en` 會換成英文。

## In English

A 2018 practice game from a Unity course, remade in 2026. The idea is the same: move left and right and shoot down the formation. The art, the sound and the levels are new, it runs in a browser on a phone or a computer, and standing still is no longer safe. A phone works upright or sideways, and the button in the corner, Esc or P pauses the game. The rules live in assemblies that cannot reference Unity, and the look is one asset that can be swapped. Add `?lang=en` to the address to play in English.

## 致謝 Credits

原作是跟著 GameDev.tv 的 [The Complete Unity Developer](http://gdev.tv/cudgithub) 課程做的。課程的授權聲明在 [CREDITS.md](CREDITS.md)，每個素材的來源和授權在 [ASSETS.md](ASSETS.md)。

The original was made while taking [The Complete Unity Developer](http://gdev.tv/cudgithub) by GameDev.tv. The course's licence notice is in [CREDITS.md](CREDITS.md), and the source and licence of every asset is in [ASSETS.md](ASSETS.md).
