# 喵捷鍵 Pawcut

**用貓掌按快捷鍵。** 喵捷鍵讓一隻趴在時鐘上的懶貓 **A羅喵（ErrorMeow）** 住進你的 Windows 桌面：盯著你的滑鼠、幫你看時間、幫你記那些老是忘記的快捷鍵。

[English](README.md)

![A羅喵 打開泡泡選單](docs/preview.gif)

## 特色

- **眼睛跟著滑鼠轉**：滑鼠移到螢幕哪裡，她就看哪裡。
- **會走的時鐘，三種樣式**：經典白、夜空藍、數字鐘，時間直接讀電腦的時鐘。
- **果凍泡泡選單**：點一下貓咪，最常用的 4 個功能會從頭上彈出來，其他的收在「更多…」裡。每顆泡泡都寫著它的快捷鍵，用著用著就記住了。
- **用一個文字檔自訂**：快捷鍵、網址（可指定用 Chrome 開）、程式、檔案、資料夾都可以。
- **長截圖**：框選範圍，她會自動往下捲，拼成一張長圖；固定的標題列和頁尾只會出現一次。
- **錄影成 MP4 或 GIF**：框選範圍（或點一下錄整個螢幕），錄影時範圍框和計時一直看得到，按「**■ 停止**」就結束。會錄到滑鼠游標，不錄聲音。
- **處理你選取的文字**：在任何程式裡選取文字，再點泡泡，她就能用 [AivisSpeech](https://aivis-project.com/)（或 VOICEVOX）朗讀、幫你搜尋或翻譯，或把文字送到本機 API。
- **不用安裝任何東西**：第一次啟動時，Windows 內建的 C# 編譯器會把看得懂的原始碼編成程式。
- **不打擾你**：記得位置和大小、可開機自動啟動、不會跑出螢幕外；Windows 關掉「動畫效果」時，她也會跟著關掉動畫。
- **重視隱私**：不收集任何資料；只會連到你自己寫在選單裡的網址，例如你電腦上的 AivisSpeech。

![三種時鐘樣式：經典白、夜空藍、數字鐘](docs/clock-styles.png)

## 快速開始

需要 Windows 10 或 Windows 11。喵捷鍵使用 Windows 內建的 .NET Framework 4.8，不用另外安裝任何東西。

1. 下載這個專案（**Code → Download ZIP**），**把整個資料夾解壓縮**出來，不要直接在壓縮檔裡執行。
2. 點兩下 **`啟動喵捷鍵.bat`**。
   - 如果 Windows 跳出安全性警告，請按「**執行**」；如果出現「Windows 已保護您的電腦」，請按「**其他資訊 → 仍要執行**」。
   - 會先出現一個黑色小視窗，幾秒內編好程式後自己關掉，A羅喵 就會出現在螢幕右下角。

## 怎麼使用

| 動作 | 結果 |
| --- | --- |
| 移動滑鼠 | 眼睛一直盯著滑鼠 |
| 點一下貓咪（或按右鍵） | 彈出泡泡選單 |
| 按住拖曳 | 移動位置，下次開啟會記得 |
| 時鐘顯示「**已存檔**」時點貓咪 | 打開剛剛的截圖或錄影 |
| 按 Esc 或點旁邊空白處 | 收起泡泡 |
| 泡泡「更多…」 | 其他功能，以及編輯選單、打開截圖資料夾、時鐘樣式、大小、開機時自動啟動、關於、結束 |

## 自訂選單

點「**更多… → 編輯選單…**」，會用記事本打開 `選單.txt`。存檔後再點一次貓咪就是新選單，不用重開。

每一行寫成 `名字 = 要做的事`：

```
截圖          = Win+Shift+S
剪貼簿        = Win+V
YouTube       = https://www.youtube.com
公司網站      = chrome https://www.example.com
我的報告      = "C:\Users\Public\Documents\報告.docx"
小算盤        = calc
---
```

- **最前面 4 行會變成泡泡**，名字建議 2～4 個字；其他的收在「更多…」裡。
- 「要做的事」可以是：
  - **快捷鍵**：用 `+` 把按鍵連起來，例如 `Win+Shift+S`、`Ctrl+Alt+T`
  - **網址**：會用預設瀏覽器打開；前面加 `chrome ` 就指定用 Chrome 打開
  - **程式、檔案或資料夾**：路徑有空格時，用英文雙引號 `"…"` 把路徑包起來
  - **處理選取的文字**（見下一節）
- 單獨一行寫 `---` 會在「更多…」清單裡加分隔線；`#` 開頭的行是說明文字，不會出現在選單上。
- 想恢復預設選單：刪掉 `選單.txt`，下次點貓咪時會重新產生。

可用的按鍵名稱：`Win` `Ctrl` `Alt` `Shift`、`A`～`Z`、`0`～`9`、`F1`～`F24`、`Enter` `Esc` `Tab` `Space`、`Up` `Down` `Left` `Right`、`Home` `End` `PgUp` `PgDn` `Del` `Backspace` `Ins` `PrtSc`、`Mute` `VolumeUp` `VolumeDown` `PlayPause`，以及符號 `. , ; / - = [ ] \ ' `` ` ``。

`Win+L` 是 Windows 不允許程式模擬的按鍵，所以預設選單的「鎖定電腦」改用 `rundll32.exe user32.dll,LockWorkStation`。

### 處理選取文字的功能

先在任何程式裡選取一段文字，再點泡泡。這類泡泡上會寫「**選取後點我**」。

```
朗讀          = 朗讀
朗讀（まい）  = 朗讀 まい
VOICEVOX      = 朗讀 http://127.0.0.1:50021 ずんだもん
搜尋          = https://www.google.com/search?q={選取}
翻譯          = chrome https://translate.google.com/?sl=auto&tl=zh-TW&text={選取}
送到本機 API  = POST http://127.0.0.1:8000/api {"text": "{選取}"}
用 GET 送出   = GET http://127.0.0.1:8000/api?q={選取}
```

- **`朗讀`**（或 `speak`）用 AivisSpeech 朗讀，AivisSpeech 要先開著。
  - 任何和 VOICEVOX 相容的朗讀引擎都可以用。預設網址是 `http://127.0.0.1:10101`，寫上別的網址就改用那個引擎。
  - 聲音可以寫 AivisSpeech 裡看到的名字（例如 `Anneli`、`まい/ノーマル`），也可以寫風格 ID；不寫就用引擎裡的第一個聲音。
  - 長文會一句一句念，按下去很快就開始。念到一半想停，再點一次同一顆泡泡就好，那時泡泡會寫「**點我停止朗讀**」。
- **`{選取}`**（或 `{text}`）寫在網址裡，會換成選取的文字，並自動做網址編碼。
- **`POST 網址 [內容]`** 和 **`GET 網址`** 會在背景呼叫 API，不會打開瀏覽器。
  - 網址裡的 `{選取}` 會做網址編碼。
  - 內容以 `{` 或 `[` 開頭時，`{選取}` 會做 JSON 跳脫，並用 `application/json` 送出。
  - 只寫 `POST 網址`、不寫內容時，會把選取的文字當純文字送出。
  - 只有出錯時才會跳訊息；回傳的內容不會用到。

### 長截圖與錄影

```
長截圖        = 長截圖
錄影          = 錄影
錄成 GIF      = 錄影 gif
```

這三項已經在預設的「更多…」清單裡。

- **`長截圖`**（或 `scrollshot`）：框選會捲動的內容，例如網頁內文。
  - 她會用滑鼠滾輪自動往下捲，再把畫面拼起來；固定的標題列和頁尾只會出現一次。
  - 捲到底就會停；想提早停，按 **Esc**。
  - 存成 PNG，同時複製到剪貼簿，可以直接貼上。
  - 用滑鼠滾輪能捲動的內容都適用。浮在內容上方的元件（例如「回到頂端」按鈕）可能會重複出現。
- **`錄影`**（或 `record`）：框選範圍，或點一下錄整個螢幕。
  - **按範圍旁標籤上的「■ 停止」**，或點一下貓咪，就會停止。
  - 格式：MP4（H.264、每秒 15 張、最長 30 分鐘），用 Windows 內建的 Media Foundation 編碼。
  - 加上 `gif`（`錄影 gif`）就改存成會循環播放的 GIF（每秒 10 張、最長 60 秒），標籤上會顯示還能錄多久。
  - 不錄聲音。
- 處理中，範圍會一直保留你剛剛框選時的藍色框，旁邊的標籤告訴你現在的狀態（錄影時間、「按 Esc 停止」、「儲存中…」）。框和標籤都不會被拍進成品裡。
- 完成後，A羅喵會回到最上層，時鐘顯示「**已存檔**」15 秒，點她就會打開檔案。檔案都存在「**圖片\喵捷鍵**」，隨時可以從「**更多… → 打開截圖資料夾**」打開。
- 在 Windows 10 2004 以後的版本，A羅喵和範圍框會把自己排除在截圖和錄影之外；你看得到，錄出來的畫面裡不會有。更舊的版本則把框畫在範圍外側，一樣不會被錄進去。

文字是這樣抓到的：喵捷鍵會先切回你剛才用的程式、按一下 **Ctrl+C** 把文字讀出來，再把你原本剪貼簿的內容放回去。在終端機裡請記得先選取文字，因為沒選取時按 Ctrl+C 會中斷正在執行的程式。

## 運作方式

- `啟動喵捷鍵.bat` 會用 .NET Framework 4 內建的 C# 編譯器（`csc.exe`），把 `src/` 底下所有 `.cs` 檔編成 `Pawcut.exe` 再啟動。重新執行它就會重新編譯並重啟，改完程式碼也是這樣套用。
- 程式是純 C# 5，用 WinForms 加上逐像素透明的分層視窗，依職責拆成小檔案；只用 .NET Framework 內建的函式庫。
- 繪製順序：眼睛 → 貓（眼睛位置是挖空的）→ 時鐘 → 手掌。照這個順序畫，看起來就像她趴在時鐘上。
- 截圖用 `BitBlt` 加上 `CAPTUREBLT`，選單和彈出視窗也拍得到。長截圖靠比對每一列像素的指紋來對齊、拼接畫面。GIF 由內建的小型編碼器寫出，每張只存有變動的區域；MP4 交給 Media Foundation 的 Sink Writer。
- 資料存在哪裡：
  - 設定：`HKCU\Software\Pawcut`
  - 開機自動啟動：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Pawcut`
  - 選單：程式旁邊的 `選單.txt`

```
Pawcut/
├─ 啟動喵捷鍵.bat     啟動器：編譯＋啟動
├─ 使用說明.txt       給一般使用者的快速說明
├─ src/
│  ├─ Program.cs          程式進入點、版本號
│  ├─ Cat/                桌面上的貓
│  │  ├─ CatWindow.cs     視窗、拖曳、點擊、時鐘上的狀態
│  │  ├─ Clock.cs         鐘面與三種樣式
│  │  └─ Eye.cs           跟著滑鼠轉的眼睛
│  ├─ Menu/               點貓咪後看到的東西
│  │  ├─ CatMenu.cs       決定哪些是泡泡、組出「更多…」清單
│  │  ├─ ArcMenu.cs       果凍泡泡動畫
│  │  └─ MenuFile.cs      讀取 選單.txt、預設選單
│  ├─ Actions/            選單上每一行要做的事
│  │  ├─ Actions.cs       判斷這一行是哪一種功能
│  │  ├─ Hotkey.cs        快捷鍵
│  │  ├─ Launcher.cs      網址、程式、檔案
│  │  ├─ Selection.cs     抓取選取的文字
│  │  ├─ Speech.cs        朗讀（AivisSpeech / VOICEVOX）
│  │  └─ ApiCall.cs       GET / POST 本機 API
│  ├─ Capture/            長截圖與錄影
│  │  ├─ CaptureSession.cs  完整流程：框選 → 處理 → 存檔 → 告訴你
│  │  ├─ RegionPicker.cs  拖曳框選範圍
│  │  ├─ CaptureFrame.cs  處理中的範圍框與狀態標籤
│  │  ├─ ScreenGrab.cs    從螢幕複製像素
│  │  ├─ ScrollShot.cs    自動捲動並收集畫面
│  │  ├─ Stitcher.cs      把畫面拼成一張圖
│  │  ├─ Recorder.cs      錄影的取樣節奏
│  │  ├─ GifWriter.cs     GIF 編碼器
│  │  └─ Mp4Writer.cs     透過 Media Foundation 寫 MP4
│  ├─ Shared/             到處都會用到的小工具
│  │  ├─ Ui.cs            共用顏色、DPI 縮放、訊息框、字型
│  │  └─ LayeredWindow.cs、Native.cs、Settings.cs、Background.cs
│  └─ assets/             cat.png（眼睛挖空）、paws.png（畫在時鐘上）、icon.ico
└─ docs/                  README 用的圖片
```

### 手動編譯

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 /out:Pawcut.exe /win32icon:src\assets\icon.ico /resource:src\assets\cat.png,cat.png /resource:src\assets\paws.png,paws.png /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /recurse:src\*.cs
```

在 `src/` 底下新增的 `.cs` 檔會自動一起編譯，不用改啟動器。

### 想改什麼，去哪裡改

| 想改的 | 位置 |
| --- | --- |
| 時鐘的位置與大小 | `Cat/CatWindow.cs` 的 `new Clock(106, 222, 74)`（中心 x、中心 y、半徑） |
| 時鐘樣式（顏色、指針或數字） | `Cat/Clock.cs` 的 `ClockStyle.All` |
| 共用顏色（藍框、紅、綠） | `Shared/Ui.cs` 最上方 |
| 泡泡數量 | `Menu/CatMenu.cs` 的 `BubbleSlots` |
| 預設選單 | `Menu/MenuFile.cs` 的 `MenuFile.DefaultLines` |
| 泡泡的外觀與彈跳手感 | `Menu/ArcMenu.cs` 最上方，以及 `ArcMenu.Frame()` 裡的彈簧數值 |
| 眼睛轉動範圍 | `Cat/Eye.cs` 最上方 |
| 新增一種功能 | `Actions/Actions.cs` 的 `Actions.Run` 與 `Actions.Hint` |
| 預設朗讀引擎 | `Actions/Speech.cs` 的 `Speech.DefaultEngine` |
| 處理中的範圍框與標籤 | `Capture/CaptureFrame.cs` |
| 處理中、完成後時鐘上的字，「已存檔」顯示多久 | `Capture/CaptureSession.cs` |
| 錄影的每秒張數與時間上限 | `Capture/Recorder.cs` 最上方與 `Recorder.Run` |
| 截圖與錄影的存檔位置 | `Capture/CaptureSession.cs` 的 `CaptureSession.Folder` |

## 移除

1. 在「更多…」取消「開機時自動啟動」，再按「結束」。
2. 刪掉整個資料夾。
3. （可選）刪掉登錄機碼 `HKCU\Software\Pawcut`，裡面存的是位置、大小與時鐘樣式。

## 參與貢獻

歡迎開 Issue 或送 Pull Request。為了讓任何人都能直接執行，請維持：

- 原始碼都放在 `src/`，用 **C# 5** 語法撰寫，確保 Windows 內建的編譯器編得過；不用 namespace，一個檔案只做一件事
- 不加任何外部套件或下載
- 除了使用者自己寫在選單裡的網址，不連任何網路

## 授權

程式碼以 [GNU Affero General Public License v3.0](LICENSE) 授權。

A羅喵（ErrorMeow）的角色圖像（`src/assets/cat.png`、`src/assets/paws.png`、`src/assets/icon.ico` 以及 `docs/` 裡的圖片）版權屬於原作者，**不在** AGPL 授權範圍內。你可以把它們原封不動地隨本專案及其分支一起散布；其他用途請先取得原作者同意。
