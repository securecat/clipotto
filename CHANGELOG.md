# Changelog

## [1.2.0] - 2026-11-24

### Added

- Settings dialog ("Settings..." in the tray menu) for notifications on save, the save folder, and the UI language
- Settings, including "Pause", are saved to `%APPDATA%\Clipotto\settings.ini` and kept after exiting. Without this file, Clipotto starts with the default settings
- English UI. The language follows the Windows display language by default, and can be changed in Settings. The Japanese UI shows the app name as "クリポット"
- Transparency is kept when the source app puts transparency information on the clipboard
- Dark mode: the menu, dialogs, and title bars follow the Windows app mode
- Clicking the tray icon opens the same menu as right-clicking it

### Changed

- Moved "Notify on save" from the tray menu to the Settings dialog
- The About dialog now puts the focus on the OK button when it opens, and screen readers read its content
- The file description in the exe properties is now in English

### Removed

- Opening the save folder by double-clicking the tray icon. Use "Open save folder" in the menu instead

## [1.1.0] - 2026-11-16

### Added

- Support for high DPI displays: text stays sharp at display scaling above 100%, including after changing the scaling without signing out
- Support for the Windows text size setting in the tray menu and the About dialog

### Changed

- Enlarged the text in the About dialog

## [1.0.0] - 2026-11-16

### Added

- Initial release

---

# 更新履歴

## [1.2.0] - 2026-11-24

### 追加

- 「設定」ダイアログ（トレイメニューの「設定...」）を追加。保存時の通知、保存先フォルダ、表示言語を変えられる
- 「一時停止」を含む設定を `%APPDATA%\Clipotto\settings.ini` に保存し、終了しても残るようにした。このファイルが無いときは、最初の設定のまま起動する
- 英語の UI を追加。表示言語は、最初は Windows の表示言語に合わせ、「設定」で変えられる。日本語の UI では、アプリ名を「クリポット」と表示する
- コピー元のアプリがクリップボードに透過情報を入れていれば、保存した画像でも透過を保つようにした
- ダークモードに対応。メニュー、ダイアログ、タイトルバーが、Windows のアプリモードに合わせて変わる
- トレイのアイコンをクリックしたときも、右クリックと同じメニューを開くようにした

### 変更

- 「保存時に通知する」を、トレイメニューから「設定」ダイアログに移した
- 「クリポットについて」ダイアログを開いたときに、OK ボタンにフォーカスを当て、スクリーンリーダーが内容を読み上げるようにした
- exe のプロパティに表示される説明を英語にした

### 削除

- トレイのアイコンのダブルクリックで保存フォルダを開く動作。代わりにメニューの「保存フォルダを開く」を使う

## [1.1.0] - 2026-11-16

### 追加

- 高 DPI に対応。拡大率が 100% より大きいディスプレイでも、文字がぼやけないようにした。サインインし直さずに拡大率を変えた場合にも対応
- トレイメニューと「Clipotto について」ダイアログで、Windows の文字サイズの設定に対応

### 変更

- 「Clipotto について」ダイアログの文字を大きくした

## [1.0.0] - 2026-11-16

### 追加

- 初回リリース
