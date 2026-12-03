# Pawcut (喵捷鍵)

**Shortcuts, with paws.** Pawcut puts **ErrorMeow (A羅喵)**, a lazy cat napping on a clock, on your Windows desktop. She watches your mouse, tells the time, and remembers the shortcuts you keep forgetting.

[繁體中文說明](README.zh-TW.md)

![ErrorMeow opening her bubble menu](docs/preview.gif)

## Features

- **Eyes follow your mouse**, wherever it is on the screen.
- **A live clock with three styles**: Classic, Night and Digital. The time always comes from your computer's clock.
- **A jelly bubble menu**: click the cat and your four favorite actions pop out of her head. Everything else sits under "More…". Each bubble shows its keyboard shortcut, so you learn it just by using it.
- **Customizable with a plain text file**: keyboard shortcuts, websites (optionally in Chrome), programs, files and folders.
- **Scrolling screenshots**: select an area and she scrolls it for you, stitching everything into one tall image. Fixed headers and footers appear only once.
- **Screen recording to MP4 or GIF**: select an area (or click once for the whole screen). A frame and a timer stay on screen while you record; click **■ 停止** (Stop) to finish. The mouse pointer is included; sound is not.
- **Does things with the text you select**: select text in any app, click a bubble, and she reads it aloud with [AivisSpeech](https://aivis-project.com/) (or VOICEVOX), searches or translates it, or sends it to a local API.
- **Nothing to install**: Windows' built-in C# compiler builds the app from its readable source files the first time you start it.
- **Stays out of your way**: remembers its position and size, can start with Windows, keeps itself on screen, and turns its animations off when Windows "Animation effects" is off.
- **Private**: no telemetry. The only network requests are to addresses you put in your menu, such as AivisSpeech on your own computer.

![The three clock styles: Classic, Night and Digital](docs/clock-styles.png)

## Quick start

You need Windows 10 or Windows 11. Pawcut uses the .NET Framework 4.8 that comes with Windows, so there is nothing else to install.

1. Download this repository (**Code → Download ZIP**) and **extract the whole folder**. Don't run it from inside the ZIP.
2. Double-click **`啟動喵捷鍵.bat`** ("Start Pawcut").
   - If Windows shows a security warning, choose **Run**. If it says "Windows protected your PC", choose **More info → Run anyway**.
   - A small black window appears for a few seconds while the app is built, then ErrorMeow shows up at the bottom-right of your screen.

> The interface is in Traditional Chinese for now. Translations are welcome.

## Using Pawcut

| Do this | What happens |
| --- | --- |
| Move the mouse | Her eyes follow it |
| Click her (or right-click) | The bubble menu pops out |
| Drag her | She moves, and remembers the spot |
| Click her when the clock says **已存檔** (Saved) | Opens the screenshot or recording you just made |
| Press Esc or click elsewhere | The bubble menu closes |
| Bubble **更多…** (More…) | Other actions, plus **編輯選單** (edit menu), **打開截圖資料夾** (open the screenshots folder), **時鐘樣式** (clock style), **大小** (size), **開機時自動啟動** (start with Windows), **關於** (about) and **結束** (exit) |

## Customizing the menu

Choose **更多… → 編輯選單…** to open `選單.txt` in Notepad. Save it, and the next click shows the new menu. You don't need to restart anything.

Each line is `name = action`:

```
截圖          = Win+Shift+S
剪貼簿        = Win+V
YouTube       = https://www.youtube.com
公司網站      = chrome https://www.example.com
我的報告      = "C:\Users\Public\Documents\report.docx"
小算盤        = calc
---
```

- **The first 4 items become bubbles**, so keep their names short (2–4 characters). The rest go under "More…".
- An action can be:
  - a **keyboard shortcut** joined with `+`, such as `Win+Shift+S` or `Ctrl+Alt+T`
  - a **website**, which opens in your default browser. Put `chrome ` in front to open it in Chrome.
  - a **program, file or folder**. Wrap paths that contain spaces in `"double quotes"`.
  - something to do with the **selected text** (see below).
- A line with just `---` adds a separator in the "More…" list. Lines starting with `#` are comments.
- To restore the default menu, delete `選單.txt`. It is recreated the next time you click ErrorMeow.

Supported key names: `Win` `Ctrl` `Alt` `Shift`, `A`–`Z`, `0`–`9`, `F1`–`F24`, `Enter` `Esc` `Tab` `Space`, `Up` `Down` `Left` `Right`, `Home` `End` `PgUp` `PgDn` `Del` `Backspace` `Ins` `PrtSc`, `Mute` `VolumeUp` `VolumeDown` `PlayPause`, and the symbols `. , ; / - = [ ] \ ' `` ` ``.

`Win+L` can't be simulated by apps, so the default menu locks the screen with `rundll32.exe user32.dll,LockWorkStation` instead.

### Actions for selected text

Select some text in any app, then click the bubble. These bubbles say **選取後點我** ("select, then click me").

```
朗讀          = 朗讀
朗讀（まい）  = 朗讀 まい
VOICEVOX      = 朗讀 http://127.0.0.1:50021 ずんだもん
搜尋          = https://www.google.com/search?q={選取}
翻譯          = chrome https://translate.google.com/?sl=auto&tl=zh-TW&text={選取}
送到本機 API  = POST http://127.0.0.1:8000/api {"text": "{選取}"}
用 GET 送出   = GET http://127.0.0.1:8000/api?q={選取}
```

- **`朗讀`** (or `speak`) reads the text aloud with AivisSpeech, which must be running.
  - It works with any VOICEVOX-compatible engine. The default address is `http://127.0.0.1:10101`; write another address to use a different engine.
  - Pick a voice by the name shown in AivisSpeech (for example `Anneli` or `まい/ノーマル`) or by its style ID. Without a voice, the engine's first voice is used.
  - Long text is read sentence by sentence, so it starts right away. Click the bubble again (it now says **點我停止朗讀**, "click to stop") to stop.
- **`{選取}`** (or `{text}`) anywhere in a website address is replaced by the selected text, URL-encoded.
- **`POST <url> [body]`** and **`GET <url>`** call an API in the background without opening a browser.
  - In the URL, `{選取}` is URL-encoded.
  - In a body that starts with `{` or `[`, it is JSON-escaped and sent as `application/json`.
  - `POST <url>` with no body sends the selected text as plain text.
  - Only errors are shown; the response is ignored.

### Scrolling screenshots and screen recording

```
長截圖        = 長截圖
錄影          = 錄影
錄成 GIF      = 錄影 gif
```

These three are in the default **More…** list.

- **`長截圖`** (or `scrollshot`): drag a box over the content that scrolls, such as the body of a web page.
  - ErrorMeow then scrolls it with the mouse wheel and stitches the screens together. Fixed headers and footers appear only once.
  - It stops at the end of the page, or when you press **Esc**.
  - The PNG is saved and also copied to the clipboard, so you can paste it right away.
  - Works with anything that scrolls with the mouse wheel. Elements that float over the content (like a "back to top" button) may appear more than once.
- **`錄影`** (or `record`): drag a box, or click once to record the whole screen.
  - **Click ■ 停止 (Stop)** on the label next to the area, or click ErrorMeow.
  - Format: MP4 (H.264, 15 fps, up to 30 minutes), encoded by the Media Foundation built into Windows.
  - Add `gif` (`錄影 gif`) to save a looping GIF instead (10 fps, up to 60 seconds). The label shows how much time is left.
  - Sound is not recorded.
- While she works, the area keeps the same blue frame you drew, with a label that says what is happening (recording time, "press Esc to stop", "saving…"). The frame and label are never part of the result.
- When it's done, ErrorMeow comes back on top and her clock says **已存檔** (Saved) for 15 seconds. Click her to open the file. Everything goes to **Pictures\喵捷鍵**; **更多… → 打開截圖資料夾** opens that folder any time.
- On Windows 10 version 2004 and later, ErrorMeow and the frame hide themselves from screenshots and recordings, while staying visible to you. On older versions the frame is drawn just outside the area so it isn't recorded.

How the text is captured: Pawcut switches back to the app you were using, presses **Ctrl+C**, reads the text, and then puts your previous clipboard content back. In a terminal, select the text first, because Ctrl+C with nothing selected interrupts the running program.

## How it works

- `啟動喵捷鍵.bat` compiles every `.cs` file under `src/` with the C# compiler (`csc.exe`) that comes with .NET Framework 4, producing `Pawcut.exe`, and then starts it. Running the launcher again rebuilds and restarts the app, which is also how you apply code changes.
- The app is plain C# 5 on WinForms and per-pixel-alpha layered windows, split into small files by job. It only uses libraries that come with .NET Framework.
- Drawing order: eyes → cat (with holes where the eyes are) → clock → paws. That order is what makes her look like she's lying on the clock.
- Screenshots use `BitBlt` with `CAPTUREBLT`, so menus and pop-ups are included. A long screenshot is stitched by comparing a fingerprint of every pixel row between screens. GIFs are written by a small built-in encoder that saves only the changed area of each frame, and MP4s by the Media Foundation Sink Writer.
- Where things are stored:
  - settings: `HKCU\Software\Pawcut`
  - start with Windows: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Pawcut`
  - menu: `選單.txt` next to the exe

```
Pawcut/
├─ 啟動喵捷鍵.bat     launcher: build + start
├─ 使用說明.txt       quick guide for end users (Chinese)
├─ src/
│  ├─ Program.cs          entry point, version number
│  ├─ Cat/                the cat on the desktop
│  │  ├─ CatWindow.cs     window, dragging, clicks, status on the clock
│  │  ├─ Clock.cs         clock face and the three styles
│  │  └─ Eye.cs           eyes that follow the mouse
│  ├─ Menu/               what you see when you click her
│  │  ├─ CatMenu.cs       picks the bubbles, builds the More… list
│  │  ├─ ArcMenu.cs       the jelly bubble animation
│  │  └─ MenuFile.cs      reads 選單.txt, default menu
│  ├─ Actions/            what a menu line does
│  │  ├─ Actions.cs       decides what kind of action a line is
│  │  ├─ Hotkey.cs        keyboard shortcuts
│  │  ├─ Launcher.cs      websites, programs, files
│  │  ├─ Selection.cs     grabs the selected text
│  │  ├─ Speech.cs        read aloud (AivisSpeech / VOICEVOX)
│  │  └─ ApiCall.cs       GET / POST to a local API
│  ├─ Capture/            long screenshots and recording
│  │  ├─ CaptureSession.cs  the whole flow: pick → work → save → tell you
│  │  ├─ RegionPicker.cs  drag to select an area
│  │  ├─ CaptureFrame.cs  frame and label shown while working
│  │  ├─ ScreenGrab.cs    copies pixels from the screen
│  │  ├─ ScrollShot.cs    scrolls and collects screens
│  │  ├─ Stitcher.cs      joins screens into one image
│  │  ├─ Recorder.cs      frame timing for recordings
│  │  ├─ GifWriter.cs     GIF encoder
│  │  └─ Mp4Writer.cs     MP4 through Media Foundation
│  ├─ Shared/             small helpers used everywhere
│  │  ├─ Ui.cs            colors, DPI scale, message boxes, fonts
│  │  └─ LayeredWindow.cs, Native.cs, Settings.cs, Background.cs
│  └─ assets/             cat.png (eyes cut out), paws.png (drawn over the clock), icon.ico
└─ docs/                  README images
```

### Building by hand

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /codepage:65001 /out:Pawcut.exe /win32icon:src\assets\icon.ico /resource:src\assets\cat.png,cat.png /resource:src\assets\paws.png,paws.png /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /recurse:src\*.cs
```

A new `.cs` file anywhere under `src/` is picked up automatically.

### Where to change things

| What | Where |
| --- | --- |
| Clock position and size | `new Clock(106, 222, 74)` (center x, center y, radius) in `Cat/CatWindow.cs` |
| Clock styles (colors, analog or digital) | `ClockStyle.All` in `Cat/Clock.cs` |
| Shared colors (blue frame, red, green) | top of `Shared/Ui.cs` |
| Number of bubbles | `BubbleSlots` in `Menu/CatMenu.cs` |
| Default menu | `MenuFile.DefaultLines` in `Menu/MenuFile.cs` |
| Bubble look and bounce | top of `Menu/ArcMenu.cs`, and the spring values in `ArcMenu.Frame()` |
| Eye tracking range | top of `Cat/Eye.cs` |
| A new kind of action | `Actions.Run` and `Actions.Hint` in `Actions/Actions.cs` |
| Default read-aloud engine | `Speech.DefaultEngine` in `Actions/Speech.cs` |
| Frame and label while capturing | `Capture/CaptureFrame.cs` |
| What the clock says during and after a capture, how long "Saved" stays | `Capture/CaptureSession.cs` |
| Recording frame rate and time limits | top of `Capture/Recorder.cs`, and `Recorder.Run` |
| Where screenshots and recordings are saved | `CaptureSession.Folder` in `Capture/CaptureSession.cs` |

## Uninstalling

1. In **更多…**, untick **開機時自動啟動** (start with Windows), then choose **結束** (exit).
2. Delete the folder.
3. Optionally, delete the registry key `HKCU\Software\Pawcut`, which holds the saved position, size and clock style.

## Contributing

Issues and pull requests are welcome. Please keep the project easy for anyone to run:

- plain **C# 5** files under `src/`, so it still compiles with the compiler built into Windows; no namespaces, one job per file
- no external packages or downloads
- no network access except to addresses the user puts in their menu

## License

The code is licensed under the [GNU Affero General Public License v3.0](LICENSE).

The ErrorMeow (A羅喵) character artwork (`src/assets/cat.png`, `src/assets/paws.png`, `src/assets/icon.ico`, and the images in `docs/`) is © its creator and is **not** covered by the AGPL. You may redistribute it unmodified as part of this project and its forks; any other use needs the creator's permission.
