<p align="center">
  <img src="docs/icon.png" width="128" alt="Clipotto icon">
</p>

<h1 align="center">Clipotto</h1>

<p align="center">
  A small Windows tray app that automatically saves images copied to the clipboard as files.
</p>

## Features

- **Just copy, and it's saved** — Every time an image lands on the clipboard, such as a screenshot (Win + Shift + S) or a browser's "Copy image", it is saved as a PNG.
- **Keeps transparency** — If the source app puts transparency information on the clipboard, it is kept in the saved PNG.
- **Lightweight** — It uses Windows' clipboard change notifications instead of polling, so it uses almost no CPU.
- **No duplicates** — If the same image is put on the clipboard several times in a row, it is saved only once.
- **Lives in the system tray** — It stays out of your way and is operated from the right-click menu.
- **English and Japanese** — The UI follows the Windows display language by default, and you can switch it in Settings.
- **Dark mode** — The menu and dialogs follow the Windows app mode (light or dark).
- **Easy to build** — No Visual Studio required. It builds with the C# compiler that comes with Windows.

## Screenshot

![Tray menu](docs/screenshot-menu.en.png)

## Requirements

- Windows 10 / 11
- .NET Framework 4.x (included with Windows 10 / 11)

## Installation

### Use the prebuilt exe

Download `Clipotto.exe` from [Releases](../../releases), put it anywhere you like, and run it. No installation is needed.

> **Note**
> Because the exe is not signed, Windows SmartScreen may show a warning the first time you run it. In that case, click "More info" and then "Run anyway".

### Build from source

1. Clone this repository, or download it as a ZIP.
2. Run `build.bat` in the `src` folder.
3. `Clipotto.exe` is created in the `src` folder.

If `Clipotto.ico` is in the same folder, the icon is embedded in the exe. After building, the icon is shown even without the ico file.

<details>
<summary>Building with a command directly</summary>

Run the following command in the `src` folder.

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /nologo /codepage:65001 /target:winexe /out:Clipotto.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /win32icon:Clipotto.ico /resource:Clipotto.ico,Clipotto.ico ^
  Clipotto.cs
```

</details>

## Usage

When you start `Clipotto.exe`, an icon appears in the system tray. From then on, just copy an image and it is saved automatically.

### Save location

By default, images are saved to the following folder. You can change it in Settings.

```
%USERPROFILE%\Pictures\Clipotto\
```

Files are named after the date and time they were saved (e.g. `20261116_153012_123.png`).

### Tray menu

Click or right-click the icon to use the following menu items.

| Menu item | Description |
| --- | --- |
| Open save folder | Opens the save folder in File Explorer |
| Pause | Temporarily stops saving. Select it again to resume |
| Settings... | Opens the Settings dialog |
| About Clipotto | Shows the version and license information |
| Exit | Exits Clipotto |

### Settings

Choose "Settings..." from the tray menu to change the following. Changes take effect when you select "OK".

| Setting | Description |
| --- | --- |
| Notify when an image is saved | Whether a notification is shown when an image is saved (on by default) |
| Save folder | The folder to save images to. "Reset to default" returns it to `Pictures\Clipotto` |
| Language | "Automatic (match Windows)", "日本語" (Japanese), or "English". "Automatic" is the default |

The settings, including "Pause", are saved to `%APPDATA%\Clipotto\settings.ini` and kept after you exit Clipotto. If this file doesn't exist, Clipotto starts with the default settings.

### Starting automatically when your PC starts

1. Press Win + R, type `shell:startup`, and press Enter.
2. Place a shortcut to `Clipotto.exe` in the folder that opens.

## Notes

- If you copy an image *file* in File Explorer, the clipboard holds the file path rather than image data, so nothing is saved.
- If the source app doesn't put transparency information on the clipboard, the transparent parts may turn black.
- When Windows "Do not disturb" (Focus) is on, notifications do not pop up on screen and appear only in the notification center.

## Changelog

### [1.2.0] - 2026-11-24

#### Added

- Settings dialog ("Settings..." in the tray menu) for notifications on save, the save folder, and the UI language
- Settings, including "Pause", are saved to `%APPDATA%\Clipotto\settings.ini` and kept after exiting. Without this file, Clipotto starts with the default settings
- English UI. The language follows the Windows display language by default, and can be changed in Settings. The Japanese UI shows the app name as "クリポット"
- Transparency is kept when the source app puts transparency information on the clipboard
- Dark mode: the menu, dialogs, and title bars follow the Windows app mode
- Clicking the tray icon opens the same menu as right-clicking it

#### Changed

- Moved "Notify on save" from the tray menu to the Settings dialog
- The About dialog now puts the focus on the OK button when it opens, and screen readers read its content
- The file description in the exe properties is now in English

#### Removed

- Opening the save folder by double-clicking the tray icon. Use "Open save folder" in the menu instead

See [CHANGELOG.md](CHANGELOG.md) for the full history.

---

<p align="center">
  <img src="docs/icon.png" width="128" alt="Clipotto icon">
</p>

<h1 align="center">クリポット</h1>

<p align="center">
  クリップボードに入った画像を、自動でファイルに保存してくれる Windows 用の小さな常駐ツールです。
</p>

## 特長

- **コピーするだけで自動保存** — スクリーンショット（Win + Shift + S）や、ブラウザの「画像をコピー」など、クリップボードに画像が入るたびに PNG で保存します。
- **透過を保つ** — コピー元のアプリがクリップボードに透過情報を入れていれば、保存した PNG でも透過がそのまま残ります。
- **軽い** — Windows のクリップボード変更通知を使っているので、定期チェックのような無駄な処理がなく、CPU をほとんど使いません。
- **重複しない** — 同じ画像が続けてクリップボードに入っても、二重には保存しません。
- **タスクトレイに常駐** — 画面の邪魔にならず、右クリックメニューから操作できます。
- **日本語と英語に対応** — 画面の言語は、最初は Windows の表示言語に合わせます。「設定」で切り替えることもできます。
- **ダークモードに対応** — メニューとダイアログは、Windows のアプリモード（ライト・ダーク）に合わせて表示します。
- **ビルドが簡単** — Visual Studio は不要です。Windows に標準で入っている C# コンパイラでビルドできます。

## スクリーンショット

![トレイメニュー](docs/screenshot-menu.ja.png)

## 動作環境

- Windows 10 / 11
- .NET Framework 4.x（Windows 10 / 11 には標準で入っています）

## インストール

### ビルド済みの exe を使う

[Releases](../../releases) から `Clipotto.exe` をダウンロードして、好きな場所に置いて実行してください。インストール作業は必要ありません。

> **Note**
> 署名のない exe のため、初回起動時に Windows SmartScreen の警告が出ることがあります。その場合は「詳細情報」→「実行」で起動できます。

### ソースからビルドする

1. このリポジトリをクローン、または ZIP でダウンロードします。
2. `src` フォルダの中にある `build.bat` を実行します。
3. `src` フォルダに `Clipotto.exe` ができあがります。

`Clipotto.ico` が同じフォルダにあれば、アイコンが exe に埋め込まれます。ビルド後は ico ファイルがなくてもアイコンは表示されます。

<details>
<summary>コマンドで直接ビルドする場合</summary>

`src` フォルダで次のコマンドを実行します。

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
  /nologo /codepage:65001 /target:winexe /out:Clipotto.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /win32icon:Clipotto.ico /resource:Clipotto.ico,Clipotto.ico ^
  Clipotto.cs
```

</details>

## 使い方

`Clipotto.exe` を起動すると、タスクトレイにアイコンが表示されます。あとは画像をコピーするだけで、自動的に保存されます。

### 保存先

最初は、次のフォルダに保存します。保存先は「設定」で変えられます。

```
%USERPROFILE%\Pictures\Clipotto\
```

ファイル名は保存した日時になります（例: `20261116_153012_123.png`）。

### トレイメニュー

アイコンをクリック、または右クリックすると、次のメニューが使えます。

| メニュー | 内容 |
| --- | --- |
| 保存フォルダを開く | 保存先フォルダをエクスプローラーで開きます |
| 一時停止 | 保存を一時的に止めます。もう一度選ぶと再開します |
| 設定... | 「クリポットの設定」ダイアログを開きます |
| クリポットについて | バージョンとライセンス情報を表示します |
| 終了 | クリポットを終了します |

### 設定

トレイメニューの「設定...」から、次の項目を変えられます。「OK」を押したときに反映されます。

| 項目 | 内容 |
| --- | --- |
| 保存時に通知する | 画像を保存したときに通知を表示するかどうか（最初はオン） |
| 保存先フォルダ | 画像の保存先。「既定に戻す」で `ピクチャ\Clipotto` に戻せます |
| 表示言語 | 「自動（Windows の設定に合わせる）」「日本語」「English」から選べます。最初は「自動」です |

「一時停止」を含む設定は `%APPDATA%\Clipotto\settings.ini` に保存され、クリポットを終了しても残ります。このファイルが無いときは、最初の設定のまま起動します。

### PC の起動時に自動で起動したい場合

1. Win + R を押して `shell:startup` と入力し、Enter を押します。
2. 開いたフォルダに `Clipotto.exe` のショートカットを置きます。

## 注意事項

- エクスプローラーで画像「ファイル」をコピーした場合は、クリップボードに入るのが画像データではなくファイルのパスなので、保存されません。
- コピー元のアプリがクリップボードに透過情報を入れていない場合は、透過部分が黒くなることがあります。
- Windows の「応答不可」（集中モード）がオンのときは、通知は画面に出ずに通知センターにだけ表示されます。

## 更新履歴

### [1.2.0] - 2026-11-24

#### 追加

- 「設定」ダイアログ（トレイメニューの「設定...」）を追加。保存時の通知、保存先フォルダ、表示言語を変えられる
- 「一時停止」を含む設定を `%APPDATA%\Clipotto\settings.ini` に保存し、終了しても残るようにした。このファイルが無いときは、最初の設定のまま起動する
- 英語の UI を追加。表示言語は、最初は Windows の表示言語に合わせ、「設定」で変えられる。日本語の UI では、アプリ名を「クリポット」と表示する
- コピー元のアプリがクリップボードに透過情報を入れていれば、保存した画像でも透過を保つようにした
- ダークモードに対応。メニュー、ダイアログ、タイトルバーが、Windows のアプリモードに合わせて変わる
- トレイのアイコンをクリックしたときも、右クリックと同じメニューを開くようにした

#### 変更

- 「保存時に通知する」を、トレイメニューから「設定」ダイアログに移した
- 「クリポットについて」ダイアログを開いたときに、OK ボタンにフォーカスを当て、スクリーンリーダーが内容を読み上げるようにした
- exe のプロパティに表示される説明を英語にした

#### 削除

- トレイのアイコンのダブルクリックで保存フォルダを開く動作。代わりにメニューの「保存フォルダを開く」を使う

全履歴は [CHANGELOG.md](CHANGELOG.md) を参照。
