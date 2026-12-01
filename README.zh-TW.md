# 喵捷鍵 Pawcut

**用貓掌按快捷鍵。** 喵捷鍵讓一隻趴在時鐘上的懶貓 **A羅喵（ErrorMeow）** 住進你的 Windows 桌面：盯著你的滑鼠、幫你看時間、幫你記那些老是忘記的快捷鍵。

[English](README.md)

![A羅喵 打開泡泡選單](docs/preview.gif)

## 特色

- **眼睛跟著滑鼠轉**：滑鼠移到螢幕哪裡，她就看哪裡。
- **會走的時鐘，三種樣式**：經典白、夜空藍、數字鐘，時間直接讀電腦的時鐘。
- **果凍泡泡選單**：點一下貓咪，最常用的 4 個功能會從頭上彈出來，其他的收在「更多…」裡。每顆泡泡都寫著它的快捷鍵，用著用著就記住了。
- **用一個文字檔自訂**：快捷鍵、網址（可指定用 Chrome 開）、程式、檔案、資料夾都可以。
- **不用安裝任何東西**：第一次啟動時，Windows 內建的 C# 編譯器會把唯一一個看得懂的原始碼檔編成程式。
- **不打擾你**：記得位置和大小、可開機自動啟動、不會跑出螢幕外；Windows 關掉「動畫效果」時，她也會跟著關掉動畫。
- **重視隱私**：不連網路、不收集任何資料。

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
| 按 Esc 或點旁邊空白處 | 收起泡泡 |
| 泡泡「更多…」 | 其他功能，以及編輯選單、時鐘樣式、大小、開機時自動啟動、關於、結束 |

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
- 單獨一行寫 `---` 會在「更多…」清單裡加分隔線；`#` 開頭的行是說明文字，不會出現在選單上。
- 想恢復預設選單：刪掉 `選單.txt`，下次點貓咪時會重新產生。

可用的按鍵名稱：`Win` `Ctrl` `Alt` `Shift`、`A`～`Z`、`0`～`9`、`F1`～`F24`、`Enter` `Esc` `Tab` `Space`、`Up` `Down` `Left` `Right`、`Home` `End` `PgUp` `PgDn` `Del` `Backspace` `Ins` `PrtSc`、`Mute` `VolumeUp` `VolumeDown` `PlayPause`，以及符號 `. , ; / - = [ ] \ ' `` ` ``。

`Win+L` 是 Windows 不允許程式模擬的按鍵，所以預設選單的「鎖定電腦」改用 `rundll32.exe user32.dll,LockWorkStation`。

## 運作方式

- `啟動喵捷鍵.bat` 會用 .NET Framework 4 內建的 C# 編譯器（`csc.exe`），把 `src/Pawcut.cs` 編成 `Pawcut.exe` 再啟動。重新執行它就會重新編譯並重啟，改完程式碼也是這樣套用。
- 整個程式只有一個 C# 5 檔案，用 WinForms 加上逐像素透明的分層視窗，沒有任何外部套件。
- 繪製順序：眼睛 → 貓（眼睛位置是挖空的）→ 時鐘 → 手掌。照這個順序畫，看起來就像她趴在時鐘上。
- 資料存在哪裡：
  - 設定：`HKCU\Software\Pawcut`
  - 開機自動啟動：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Pawcut`
  - 選單：程式旁邊的 `選單.txt`

```
Pawcut/
├─ 啟動喵捷鍵.bat     啟動器：編譯＋啟動
├─ 使用說明.txt       給一般使用者的快速說明
├─ src/
│  ├─ Pawcut.cs       整個程式
│  ├─ cat.png         貓咪圖層（眼睛挖空）
│  ├─ paws.png        手掌圖層（畫在時鐘上面）
│  └─ icon.ico
└─ docs/              README 用的圖片
```

### 手動編譯

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 /out:Pawcut.exe /win32icon:src\icon.ico /resource:src\cat.png,cat.png /resource:src\paws.png,paws.png /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\Pawcut.cs
```

### 想改什麼，去哪裡改

| 想改的 | `src/Pawcut.cs` 裡的位置 |
| --- | --- |
| 時鐘的位置與大小 | `new Clock(106, 222, 74)`（中心 x、中心 y、半徑） |
| 時鐘樣式（顏色、指針或數字） | `ClockStyle.All` |
| 泡泡數量 | `BubbleSlots` |
| 預設選單 | `MenuFile.DefaultLines` |
| 泡泡的顏色與彈跳手感 | `ArcMenu` 最上方，以及 `ArcMenu.Frame()` 裡的彈簧數值 |
| 眼睛轉動範圍 | `Eye` 最上方 |

## 移除

1. 在「更多…」取消「開機時自動啟動」，再按「結束」。
2. 刪掉整個資料夾。
3. （可選）刪掉登錄機碼 `HKCU\Software\Pawcut`，裡面存的是位置、大小與時鐘樣式。

## 授權

程式碼以 [GNU Affero General Public License v3.0](LICENSE) 授權。

A羅喵（ErrorMeow）的角色圖像（`src/cat.png`、`src/paws.png`、`src/icon.ico` 以及 `docs/` 裡的圖片）版權屬於原作者，**不在** AGPL 授權範圍內。你可以把它們原封不動地隨本專案及其分支一起散布；其他用途請先取得原作者同意。
