# 素材清單 Assets

遊戲裡每一個不是程式碼的檔案都在這裡。`tools/test/assets.test.mjs` 會檢查這張表：少列、多列，或混進 2018 年原作的檔案，測試就不會過。

Every file in the game that is not code. `tools/test/assets.test.mjs` fails when a file is missing here, or when a file of the 2018 original comes back.

| 檔案 File | 用途 Use | 來源 Source | 授權 Licence |
| --- | --- | --- | --- |
| `Assets/LaserDefender/Fonts/Anybody-ExtraBold.ttf` | 英文標題 | [Anybody](https://github.com/google/fonts/tree/main/ofl/anybody)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/LaserDefender/Fonts/OFL-anybody.txt) |
| `Assets/LaserDefender/Fonts/AnybodyWide-ExtraBold.ttf` | 分數和遊戲名稱 | [Anybody](https://github.com/google/fonts/tree/main/ofl/anybody)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/LaserDefender/Fonts/OFL-anybody.txt) |
| `Assets/LaserDefender/Fonts/NotoSerifTC-Black.ttf` | 中文標題 | [Noto Serif TC](https://github.com/google/fonts/tree/main/ofl/notoseriftc)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/LaserDefender/Fonts/OFL-notoseriftc.txt) |
| `Assets/LaserDefender/Fonts/NotoSansTC-Regular.ttf` | 小字 | [Noto Sans TC](https://github.com/google/fonts/tree/main/ofl/notosanstc)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/LaserDefender/Fonts/OFL-notosanstc.txt) |
| `Assets/LaserDefender/Fonts/OFL-anybody.txt` | Anybody 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/LaserDefender/Fonts/OFL-notoseriftc.txt` | Noto Serif TC 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/LaserDefender/Fonts/OFL-notosanstc.txt` | Noto Sans TC 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/LaserDefender/LaserDefender.unity` | 遊戲場景 | Ian Ho 自製 | Ian Ho |
| `Assets/LaserDefender/View/Dial/DialLook.asset` | 轉盤樣式的字型設定 | Ian Ho 自製 | Ian Ho |
| `Assets/Kit/Unity/Paint.shader` | 畫圖形和字 | Ian Ho 自製 | Ian Ho |
| `Assets/WebGLTemplates/FullPage/index.html` | 網頁外框、載入圓環、分頁圖示 | Ian Ho 自製 | Ian Ho |
| `docs/play.gif` | README 的遊戲畫面 | 用 `tools/play.mjs` 從網頁版錄下 | Ian Ho |
| `docs/style/STYLE.md` | 三種畫面風格和風格表 | Ian Ho 自製 | Ian Ho |
| `docs/style/sheet.png` | 轉盤的風格表 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/1-dial.png` | 轉盤的樣張 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/1-dial.gif` | 轉盤的動態樣張 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/2-letters.png` | 字母的樣張 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/2-letters.gif` | 字母的動態樣張 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/3-paper.png` | 摺紙的樣張 | Ian Ho 自製，用程式畫 | Ian Ho |
| `docs/style/3-paper.gif` | 摺紙的動態樣張 | Ian Ho 自製，用程式畫 | Ian Ho |

飛船、敵人、星球、爆炸都是程式畫的圖形，在 `Assets/LaserDefender/View/Dial/DialLook.cs` 和 `Assets/Kit/Unity/Dial.cs`。音效和音樂在開始時由程式合成，音符寫在 `Assets/LaserDefender/Rules/Sounds.cs`。這兩類沒有素材檔。

The ship, the enemies, the planet and the bursts are drawn by code. The sounds and the music are synthesised by code when the game starts. Neither has a file.
