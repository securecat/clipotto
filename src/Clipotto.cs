// Clipotto - クリップボードに新しい画像が入るたびに PNG で保存するトレイ常駐アプリ
// Copyright (c) 2026 securecat
// Released under the MIT License. See LICENSE for details.
//
// .NET Framework 4.x 付属の csc.exe (C# 5) でビルドできるように書いています。

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// exe のプロパティ（詳細タブ）に表示される情報
[assembly: AssemblyTitle(Clipotto.AppInfo.Name)]
[assembly: AssemblyProduct(Clipotto.AppInfo.Name)]
[assembly: AssemblyDescription(Clipotto.AppInfo.Description)]
[assembly: AssemblyCopyright(Clipotto.AppInfo.Copyright)]
[assembly: AssemblyVersion(Clipotto.AppInfo.Version)]
[assembly: AssemblyFileVersion(Clipotto.AppInfo.Version)]

namespace Clipotto
{
    // アプリ情報はここでまとめて管理
    static class AppInfo
    {
        // exe・フォルダ名・設定ファイルの場所などに使う名前。画面に出す名前は Texts.AppName
        public const string Name = "Clipotto";
        public const string Version = "1.1.0.0";
        public const string Description = "Automatically saves images copied to the clipboard";
        public const string Copyright = "Copyright (c) 2026 securecat";
        public const string License = "Released under the MIT License.";
        public const string RepositoryUrl = "https://github.com/securecat/clipotto";

        // exe に埋め込んだ Clipotto.ico から、指定サイズに近いアイコンを取り出す
        public static Icon LoadIcon(Size size)
        {
            try
            {
                using (var s = typeof(AppInfo).Assembly.GetManifestResourceStream("Clipotto.ico"))
                {
                    if (s != null) return new Icon(s, size);
                }
            }
            catch { }
            // アイコンなしでビルドした場合。呼び出し側で Dispose できるように複製を返す
            return new Icon(SystemIcons.Application, size);
        }
    }

    // 画面に表示する文言（日本語・英語）
    class Texts
    {
        public string AppName;
        public string Description;
        public string AlreadyRunning;
        public string MenuOpenFolder;
        public string MenuPause;
        public string MenuSettings;
        public string MenuAbout;
        public string MenuExit;
        public string TrayWatching;
        public string TrayPaused;
        public string Saved;
        public string SaveFailed;
        public string SettingsSaveFailed;
        public string AboutTitle;
        public string SettingsTitle;
        public string NotifyOnSave;
        public string SaveFolder;
        public string Browse;
        public string ResetFolder;
        public string ChooseFolder;
        public string Language;
        public string LanguageAuto;
        public string Ok;
        public string Cancel;
        public string FolderCreateFailed;

        public static readonly Texts Japanese = new Texts
        {
            AppName = "クリポット",
            Description = "クリップボードの画像を自動で保存するツール",
            AlreadyRunning = "クリポットはすでに起動しています。",
            MenuOpenFolder = "保存フォルダを開く",
            MenuPause = "一時停止",
            MenuSettings = "設定...",
            MenuAbout = "クリポットについて",
            MenuExit = "終了",
            TrayWatching = "クリポット（監視中）",
            TrayPaused = "クリポット（一時停止中）",
            Saved = "画像を保存しました",
            SaveFailed = "保存に失敗しました",
            SettingsSaveFailed = "設定を保存できませんでした",
            AboutTitle = "クリポットについて",
            SettingsTitle = "クリポットの設定",
            NotifyOnSave = "保存時に通知する(&N)",
            SaveFolder = "保存先フォルダ(&F)",
            Browse = "参照(&B)...",
            ResetFolder = "既定に戻す(&R)",
            ChooseFolder = "画像の保存先フォルダを選んでください。",
            Language = "表示言語(&L)",
            LanguageAuto = "自動（Windows の設定に合わせる）",
            Ok = "OK",
            Cancel = "キャンセル",
            FolderCreateFailed = "保存先フォルダを作成できませんでした。",
        };

        public static readonly Texts English = new Texts
        {
            AppName = "Clipotto",
            Description = "Automatically saves images copied to the clipboard",
            AlreadyRunning = "Clipotto is already running.",
            MenuOpenFolder = "Open save folder",
            MenuPause = "Pause",
            MenuSettings = "Settings...",
            MenuAbout = "About Clipotto",
            MenuExit = "Exit",
            TrayWatching = "Clipotto (watching)",
            TrayPaused = "Clipotto (paused)",
            Saved = "Image saved",
            SaveFailed = "Failed to save the image",
            SettingsSaveFailed = "Failed to save the settings",
            AboutTitle = "About Clipotto",
            SettingsTitle = "Clipotto Settings",
            NotifyOnSave = "&Notify when an image is saved",
            SaveFolder = "Save &folder",
            Browse = "&Browse...",
            ResetFolder = "&Reset to default",
            ChooseFolder = "Choose the folder to save images to.",
            Language = "&Language",
            LanguageAuto = "Automatic (match Windows)",
            Ok = "OK",
            Cancel = "Cancel",
            FolderCreateFailed = "Failed to create the save folder.",
        };

        // 言語の選択肢に出す名前。どの言語の UI でも、その言語自身の表記で出す
        public const string JapaneseName = "日本語";
        public const string EnglishName = "English";

        public static Texts Current = English;

        public static Texts For(string language)
        {
            if (language == Settings.LanguageJapanese) return Japanese;
            if (language == Settings.LanguageEnglish) return English;
            // 自動：Windows の表示言語に合わせる
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? Japanese : English;
        }

        // 「保存先フォルダ(&F)」のようなアクセスキー付きの文言から、読み上げ用の名前を作る
        public static string WithoutAccessKey(string text)
        {
            return Regex.Replace(text, @"\(&\w\)", "").Replace("&", "");
        }
    }

    // 設定。設定ファイルが無いときや読めないときは、初期値のまま使う
    class Settings
    {
        public const string LanguageAuto = "auto";
        public const string LanguageJapanese = "ja";
        public const string LanguageEnglish = "en";

        public bool NotifyOnSave = true;
        public bool Paused = false;
        public string SaveFolder = ""; // 空なら既定の場所
        public string Language = LanguageAuto;

        public static string FilePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppInfo.Name, "settings.ini");
            }
        }

        // 既定の保存先：ピクチャ\Clipotto
        public static string DefaultSaveFolder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), AppInfo.Name);
            }
        }

        public string EffectiveSaveFolder
        {
            get { return SaveFolder.Length > 0 ? SaveFolder : DefaultSaveFolder; }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    if (line.TrimStart().StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    bool b;
                    switch (key)
                    {
                        case "NotifyOnSave":
                            if (bool.TryParse(value, out b)) s.NotifyOnSave = b;
                            break;
                        case "Paused":
                            if (bool.TryParse(value, out b)) s.Paused = b;
                            break;
                        case "SaveFolder":
                            s.SaveFolder = value;
                            break;
                        case "Language":
                            if (value == LanguageAuto || value == LanguageJapanese || value == LanguageEnglish)
                            {
                                s.Language = value;
                            }
                            break;
                    }
                }
            }
            catch { } // 読めなければ初期値で起動する
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            var lines = new[]
            {
                "; " + AppInfo.Name + " settings",
                "NotifyOnSave=" + (NotifyOnSave ? "true" : "false"),
                "Paused=" + (Paused ? "true" : "false"),
                "SaveFolder=" + SaveFolder,
                "Language=" + Language,
            };
            File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
        }
    }

    // 高 DPI 対応のためのヘルパー
    //
    // .NET Framework の WinForms は、モニターごとの拡大率（Per-Monitor V2）に自動では追従しない。
    // そのため、フォントや余白の大きさは、表示するモニターの DPI から自前で計算する。
    static class Dpi
    {
        public const int Standard = 96; // 拡大率 100%

        private static readonly IntPtr PerMonitorAwareV2 = new IntPtr(-4);
        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int MDT_EFFECTIVE_DPI = 0;
        private const int SM_CXSMICON = 49;
        private const int SM_CYSMICON = 50;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetricsForDpi(int index, uint dpi);

        // ウィンドウを作る前に呼ぶこと。呼ばないと、拡大率が 100% より大きいディスプレイで
        // Windows がウィンドウを画像として引き伸ばすため、文字がぼやける
        public static void EnableAwareness()
        {
            // Windows 10 1703 以降：モニターごとの拡大率に、サインインし直さなくても追従できる
            try
            {
                if (SetProcessDpiAwarenessContext(PerMonitorAwareV2)) return;
            }
            catch (EntryPointNotFoundException) { }

            // それより古い Windows：サインインした時点の拡大率に合わせる
            try { SetProcessDPIAware(); }
            catch { }
        }

        // 画面上の位置（ピクセル）にあるモニターの DPI
        public static int ForPoint(Point p)
        {
            try
            {
                var pt = new POINT();
                pt.X = p.X;
                pt.Y = p.Y;
                uint x, y;
                IntPtr monitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                if (GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out x, out y) == 0) return (int)x;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }

            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                return (int)g.DpiX;
            }
        }

        // 拡大率 100% のときのピクセル値を、指定した DPI に合わせて拡大する
        public static int Scale(float pixels, int dpi)
        {
            return (int)Math.Round(pixels * dpi / Standard);
        }

        // ポイントで指定されたフォント（Windows の文字サイズの設定が反映されている）を、
        // 指定した DPI でのピクセル指定のフォントにする。factor で、さらに拡大できる
        public static Font CreateFont(Font basis, float factor, FontStyle style, int dpi)
        {
            float pixels = basis.SizeInPoints * factor * dpi / 72f;
            return new Font(basis.FontFamily.Name, pixels, style, GraphicsUnit.Pixel);
        }

        // フォントを入れ替える。新しいフォントが今のフォントと同じ内容なら、今のフォントを使い続ける。
        // WinForms の Font プロパティは、同じ内容のフォントを設定しても差し替えないため、
        // 今のフォントを破棄すると、破棄済みのフォントが使われ続けてしまう。
        // 戻り値は、使わなくなった古いフォント（無ければ null）。コントロールに新しいフォントを
        // 設定し終わってから破棄すること
        public static Font ReplaceFont(ref Font current, Font candidate)
        {
            if (current != null && current.Equals(candidate))
            {
                candidate.Dispose();
                return null;
            }
            Font old = current;
            current = candidate;
            return old;
        }

        // 指定した DPI での、小さいアイコン（タスクトレイなど）の大きさ
        public static Size SmallIconSize(int dpi)
        {
            try
            {
                return new Size(
                    GetSystemMetricsForDpi(SM_CXSMICON, (uint)dpi),
                    GetSystemMetricsForDpi(SM_CYSMICON, (uint)dpi));
            }
            catch (EntryPointNotFoundException)
            {
                return SystemInformation.SmallIconSize;
            }
        }
    }

    // ダークテーマ
    //
    // Windows の「アプリモード」がダークのときに、メニューとダイアログをダークにする。
    // コントラストテーマがオンのときは、システムの色をそのまま使う（ここでは何もしない）。
    // 色は、文字が背景に対して 7:1 以上、境界線などが 3:1 以上になるように選んでいる。
    static class Theme
    {
        public static readonly Color DialogBackground = Color.FromArgb(0x20, 0x20, 0x20);
        public static readonly Color MenuBackground = Color.FromArgb(0x2B, 0x2B, 0x2B);
        public static readonly Color InputBackground = Color.FromArgb(0x2B, 0x2B, 0x2B);
        public static readonly Color ButtonBackground = Color.FromArgb(0x33, 0x33, 0x33);
        public static readonly Color HoverBackground = Color.FromArgb(0x45, 0x45, 0x45);
        public static readonly Color PressedBackground = Color.FromArgb(0x55, 0x55, 0x55);
        public static readonly Color Text = Color.White;                          // 背景に対して 9.6:1 以上
        public static readonly Color Border = Color.FromArgb(0x8B, 0x8B, 0x8B);   // 背景に対して 4.1:1 以上
        public static readonly Color Link = Color.FromArgb(0x99, 0xC9, 0xFF);     // 背景に対して 8.2:1 以上
        public static readonly Color CheckBackground = Color.FromArgb(0x26, 0x4F, 0x78); // 白のチェックに対して 8.5:1
        public static readonly Color CheckBorder = Link;                           // メニューの背景に対して 8.2:1

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string appName, string idList);

        public static bool IsDark
        {
            get
            {
                if (SystemInformation.HighContrast) return false;
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    {
                        object value = key != null ? key.GetValue("AppsUseLightTheme") : null;
                        return value is int && (int)value == 0;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        // タイトルバーをダーク・ライトにする。ウィンドウハンドルができてから呼ぶこと
        public static void ApplyTitleBar(Form form, bool dark)
        {
            int value = dark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        // ダイアログと、その中のコントロールの色を設定する。
        // ライトのときは、新しく作ったコントロールが既定の色のままなので、ダイアログだけを戻す
        public static void ApplyToDialog(Form form, bool dark)
        {
            if (form.IsHandleCreated) ApplyTitleBar(form, dark);
            if (!dark)
            {
                form.ResetBackColor();
                form.ResetForeColor();
                return;
            }
            form.BackColor = DialogBackground;
            form.ForeColor = Text;
            foreach (Control c in form.Controls) ApplyToControl(c);
        }

        private static void ApplyToControl(Control c)
        {
            var button = c as Button;
            var check = c as CheckBox;
            var link = c as LinkLabel;
            if (button != null)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.BackColor = ButtonBackground;
                button.ForeColor = Text;
                button.FlatAppearance.BorderColor = Border;
                button.FlatAppearance.MouseOverBackColor = HoverBackground;
                button.FlatAppearance.MouseDownBackColor = PressedBackground;
            }
            else if (check != null)
            {
                check.FlatStyle = FlatStyle.Flat;
                check.ForeColor = Text;
                check.FlatAppearance.BorderColor = Text;
            }
            else if (link != null)
            {
                link.LinkColor = Link;
                link.ActiveLinkColor = Link;
                link.VisitedLinkColor = Link;
            }
            else if (c is TextBox || c is ComboBox)
            {
                c.BackColor = InputBackground;
                c.ForeColor = Text;
                // 枠線やドロップダウンのボタンも、Windows のダーク用の描画にする
                WhenHandleCreated(c, () => SetWindowTheme(c.Handle, "DarkMode_CFD", null));
            }

            foreach (Control child in c.Controls) ApplyToControl(child);
        }

        private static void WhenHandleCreated(Control c, Action action)
        {
            if (c.IsHandleCreated)
            {
                action();
            }
            else
            {
                c.HandleCreated += (s, e) => action();
            }
        }
    }

    // ダークテーマのメニューの描画
    class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        private class Colors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.MenuBackground; } }
            public override Color ImageMarginGradientBegin { get { return Theme.MenuBackground; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.MenuBackground; } }
            public override Color ImageMarginGradientEnd { get { return Theme.MenuBackground; } }
            public override Color MenuBorder { get { return Theme.Border; } }
            public override Color MenuItemBorder { get { return Theme.Text; } }
            public override Color MenuItemSelected { get { return Theme.HoverBackground; } }
            public override Color SeparatorDark { get { return Theme.Border; } }
            public override Color SeparatorLight { get { return Theme.MenuBackground; } }
            public override Color CheckBackground { get { return Theme.MenuBackground; } }
            public override Color CheckSelectedBackground { get { return Theme.HoverBackground; } }
            public override Color CheckPressedBackground { get { return Theme.HoverBackground; } }
        }

        public DarkMenuRenderer() : base(new Colors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        // 既定のチェックマークは黒い画像で、ダークの背景では見えないため、自分で描く。
        // ライトテーマと同じく、チェック部分に背景と枠線を付けて、チェックされていることを分かりやすくする
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            Rectangle box = Rectangle.Inflate(r, Math.Max(2, r.Width / 8), Math.Max(2, r.Height / 8));
            int borderWidth = Math.Max(1, r.Width / 16);
            using (var fill = new SolidBrush(Theme.CheckBackground))
            using (var border = new Pen(Theme.CheckBorder, borderWidth))
            {
                e.Graphics.FillRectangle(fill, box);
                border.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                e.Graphics.DrawRectangle(border, box);
            }

            float w = Math.Max(1.5f, r.Width / 8f);
            using (var pen = new Pen(Theme.Text, w))
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.DrawLines(pen, new[]
                {
                    new PointF(r.Left + r.Width * 0.2f, r.Top + r.Height * 0.55f),
                    new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.75f),
                    new PointF(r.Left + r.Width * 0.8f, r.Top + r.Height * 0.3f),
                });
            }
        }
    }

    // クリップボードの画像を、なるべく透過情報を保ったまま PNG のデータとして取り出す
    static class ClipboardImage
    {
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private const int CF_DIBV5 = 17;
        private const int BI_RGB = 0;
        private const int BI_BITFIELDS = 3;

        // 画像が無ければ null
        public static byte[] ReadAsPng()
        {
            // 他のアプリがクリップボードを掴んでいることがあるので数回リトライ
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    return TryRead();
                }
                catch (ExternalException)
                {
                    Thread.Sleep(100);
                }
            }
            return null;
        }

        private static byte[] TryRead()
        {
            IDataObject data = Clipboard.GetDataObject();
            if (data == null) return null;

            // 1. PNG 形式：コピー元が PNG で入れてくれていれば、透過情報も含めてそのまま使える
            foreach (string format in new[] { "PNG", "image/png" })
            {
                byte[] png = ReadPng(data, format);
                if (png != null) return png;
            }

            // 2. CF_DIBV5：32 ビットの画像なら、透過情報を持っていることがある
            byte[] fromDib = ReadDibV5(data);
            if (fromDib != null) return fromDib;

            // 3. それ以外の画像：透過情報は失われる
            if (!Clipboard.ContainsImage()) return null;
            using (Image img = Clipboard.GetImage())
            {
                return img != null ? EncodePng(img) : null;
            }
        }

        private static byte[] ReadBytes(IDataObject data, string format)
        {
            if (!data.GetDataPresent(format, false)) return null;
            var stream = data.GetData(format, false) as Stream;
            if (stream == null) return null;
            using (stream)
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                return ms.ToArray();
            }
        }

        internal static byte[] ReadPng(IDataObject data, string format)
        {
            byte[] bytes = ReadBytes(data, format);
            if (bytes == null || bytes.Length < PngSignature.Length) return null;
            for (int i = 0; i < PngSignature.Length; i++)
            {
                if (bytes[i] != PngSignature[i]) return null;
            }

            // 画像として読めるか確かめる
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (Image.FromStream(ms)) { }
            }
            catch (ArgumentException)
            {
                return null;
            }
            return bytes;
        }

        internal static byte[] ReadDibV5(IDataObject data)
        {
            byte[] dib = ReadBytes(data, DataFormats.GetFormat(CF_DIBV5).Name);
            if (dib == null || dib.Length < 40) return null;

            int headerSize = BitConverter.ToInt32(dib, 0);
            int width = BitConverter.ToInt32(dib, 4);
            int height = BitConverter.ToInt32(dib, 8);
            int bitCount = BitConverter.ToInt16(dib, 14);
            int compression = BitConverter.ToInt32(dib, 16);
            int colorsUsed = BitConverter.ToInt32(dib, 32);
            if (headerSize < 40 || bitCount != 32 || width <= 0 || height == 0) return null;
            if (compression != BI_RGB && compression != BI_BITFIELDS) return null;

            int offset = headerSize + colorsUsed * 4;
            if (compression == BI_BITFIELDS)
            {
                // 色の並びが BGRA 以外のものは扱わない
                int maskOffset = headerSize >= 52 ? 40 : headerSize;
                if (dib.Length < maskOffset + 12) return null;
                if (BitConverter.ToUInt32(dib, maskOffset) != 0x00FF0000 ||
                    BitConverter.ToUInt32(dib, maskOffset + 4) != 0x0000FF00 ||
                    BitConverter.ToUInt32(dib, maskOffset + 8) != 0x000000FF)
                {
                    return null;
                }
                if (headerSize == 40) offset += 12;
            }

            bool bottomUp = height > 0;
            int rows = Math.Abs(height);
            int stride = width * 4;
            if ((long)offset + (long)stride * rows > dib.Length) return null;

            // アルファ値がすべて 0 なら、透過情報を持たない画像として扱う（3. に任せる）
            bool hasAlpha = false;
            for (long p = offset + 3; p < offset + (long)stride * rows; p += 4)
            {
                if (dib[p] != 0)
                {
                    hasAlpha = true;
                    break;
                }
            }
            if (!hasAlpha) return null;

            using (var bmp = new Bitmap(width, rows, PixelFormat.Format32bppArgb))
            {
                BitmapData bits = bmp.LockBits(
                    new Rectangle(0, 0, width, rows), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    for (int y = 0; y < rows; y++)
                    {
                        int source = bottomUp ? rows - 1 - y : y;
                        Marshal.Copy(dib, offset + source * stride, bits.Scan0 + y * bits.Stride, stride);
                    }
                }
                finally
                {
                    bmp.UnlockBits(bits);
                }
                return EncodePng(bmp);
            }
        }

        private static byte[] EncodePng(Image img)
        {
            using (var ms = new MemoryStream())
            {
                img.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Dpi.EnableAwareness();

            Settings settings = Settings.Load();
            Texts.Current = Texts.For(settings.Language);

            bool createdNew;
            using (var mutex = new Mutex(true, "Clipotto_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(Texts.Current.AlreadyRunning, Texts.Current.AppName);
                    return;
                }
                Application.EnableVisualStyles();
                Application.Run(new ClipottoContext(settings));
            }
        }
    }

    class ClipottoContext : ApplicationContext
    {
        private readonly Settings settings;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private Font menuFont = null;
        private readonly ClipboardWatcher watcher;
        private readonly ToolStripMenuItem openFolderItem;
        private readonly ToolStripMenuItem pauseItem;
        private readonly ToolStripMenuItem settingsItem;
        private readonly ToolStripMenuItem aboutItem;
        private readonly ToolStripMenuItem exitItem;
        private string lastHash = null;
        private AboutForm aboutForm = null;
        private SettingsForm settingsForm = null;

        public ClipottoContext(Settings settings)
        {
            this.settings = settings;

            menu = new ContextMenuStrip();
            // 開くたびに、表示するモニターの拡大率・Windows の文字サイズの設定・テーマに合わせる
            menu.Opening += (s, e) => PrepareMenu();
            openFolderItem = new ToolStripMenuItem("", null, (s, e) => OpenFolder());
            pauseItem = new ToolStripMenuItem("", null, (s, e) => TogglePause());
            pauseItem.Checked = settings.Paused;
            settingsItem = new ToolStripMenuItem("", null, (s, e) => ShowSettings());
            aboutItem = new ToolStripMenuItem("", null, (s, e) => ShowAbout());
            exitItem = new ToolStripMenuItem("", null, (s, e) => ExitThread());
            menu.Items.AddRange(new ToolStripItem[]
            {
                openFolderItem,
                pauseItem,
                new ToolStripSeparator(),
                settingsItem,
                aboutItem,
                exitItem,
            });

            tray = new NotifyIcon();
            UpdateTrayIcon();
            tray.ContextMenuStrip = menu;
            // 画面を持たないアプリなので、左クリックでも右クリックと同じメニューを出す
            tray.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) ShowTrayMenu();
            };
            ApplyTexts();
            tray.Visible = true;

            watcher = new ClipboardWatcher();
            watcher.ClipboardChanged += OnClipboardChanged;

            // 拡大率などの設定が変わったら、トレイのアイコンを作り直す
            SystemEvents.DisplaySettingsChanged += OnSystemSettingsChanged;
            SystemEvents.UserPreferenceChanged += OnSystemSettingsChanged;
        }

        private void OnSystemSettingsChanged(object sender, EventArgs e)
        {
            UpdateTrayIcon();
        }

        private void UpdateTrayIcon()
        {
            // タスクトレイは、通常メインのディスプレイにある
            int dpi = Dpi.ForPoint(Screen.PrimaryScreen.Bounds.Location);
            Icon old = tray.Icon;
            tray.Icon = AppInfo.LoadIcon(Dpi.SmallIconSize(dpi));
            if (old != null) old.Dispose();
        }

        // 右クリックのときと同じ NotifyIcon の内部の処理でメニューを開く。
        // ContextMenuStrip.Show を直接呼ぶと、メニューの外をクリックしても閉じないなどの不具合が出るため
        private void ShowTrayMenu()
        {
            MethodInfo show = typeof(NotifyIcon).GetMethod(
                "ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            if (show != null) show.Invoke(tray, null);
        }

        private void PrepareMenu()
        {
            int dpi = Dpi.ForPoint(Cursor.Position);
            Font old;
            using (var basis = SystemFonts.MenuFont)
            {
                old = Dpi.ReplaceFont(ref menuFont, Dpi.CreateFont(basis, 1f, FontStyle.Regular, dpi));
            }
            menu.Font = menuFont;
            if (old != null) old.Dispose();

            if (Theme.IsDark)
            {
                if (!(menu.Renderer is DarkMenuRenderer)) menu.Renderer = new DarkMenuRenderer();
            }
            else
            {
                menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            }
        }

        // いまの言語で、メニューなどの文言を設定し直す
        private void ApplyTexts()
        {
            Texts t = Texts.Current;
            openFolderItem.Text = t.MenuOpenFolder;
            pauseItem.Text = t.MenuPause;
            settingsItem.Text = t.MenuSettings;
            aboutItem.Text = t.MenuAbout;
            exitItem.Text = t.MenuExit;
            UpdateTrayText();
            if (aboutForm != null && !aboutForm.IsDisposed) aboutForm.RefreshTexts();
        }

        private void UpdateTrayText()
        {
            tray.Text = settings.Paused ? Texts.Current.TrayPaused : Texts.Current.TrayWatching;
        }

        private void ShowError(string title, string message)
        {
            tray.ShowBalloonTip(3000, title, message, ToolTipIcon.Error);
        }

        private void SaveSettings()
        {
            try
            {
                settings.Save();
            }
            catch (Exception ex)
            {
                ShowError(Texts.Current.SettingsSaveFailed, ex.Message);
            }
        }

        private void OpenFolder()
        {
            string folder = settings.EffectiveSaveFolder;
            try
            {
                Directory.CreateDirectory(folder);
                Process.Start("explorer.exe", "\"" + folder + "\"");
            }
            catch (Exception ex)
            {
                ShowError(Texts.Current.FolderCreateFailed, ex.Message);
            }
        }

        private void TogglePause()
        {
            settings.Paused = !settings.Paused;
            pauseItem.Checked = settings.Paused;
            UpdateTrayText();
            SaveSettings();
        }

        private void ShowSettings()
        {
            // すでに開いていれば前面に出すだけ
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                settingsForm.Activate();
                return;
            }
            settingsForm = new SettingsForm(settings, ApplySettings);
            settingsForm.Show();
        }

        // 設定ダイアログで「OK」が押されたとき
        private void ApplySettings(Settings changed)
        {
            settings.NotifyOnSave = changed.NotifyOnSave;
            settings.SaveFolder = changed.SaveFolder;
            settings.Language = changed.Language;
            Texts.Current = Texts.For(settings.Language);
            ApplyTexts();
            SaveSettings();
        }

        private void ShowAbout()
        {
            // すでに開いていれば前面に出すだけ
            if (aboutForm != null && !aboutForm.IsDisposed)
            {
                aboutForm.Activate();
                return;
            }
            aboutForm = new AboutForm();
            aboutForm.Show();
        }

        private void OnClipboardChanged(object sender, EventArgs e)
        {
            if (settings.Paused) return;

            try
            {
                byte[] data = ClipboardImage.ReadAsPng();
                if (data == null) return;

                // 同じ画像の重複保存を防ぐ（1回のコピーで通知が複数来ることがあるため）
                string hash = ComputeHash(data);
                if (hash == lastHash) return;
                lastHash = hash;

                string folder = settings.EffectiveSaveFolder;
                Directory.CreateDirectory(folder);
                string name = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
                File.WriteAllBytes(Path.Combine(folder, name), data);

                if (settings.NotifyOnSave)
                {
                    tray.ShowBalloonTip(1500, Texts.Current.Saved, name, ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                ShowError(Texts.Current.SaveFailed, ex.Message);
            }
        }

        private static string ComputeHash(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data));
            }
        }

        protected override void ExitThreadCore()
        {
            if (aboutForm != null && !aboutForm.IsDisposed) aboutForm.Close();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            SystemEvents.DisplaySettingsChanged -= OnSystemSettingsChanged;
            SystemEvents.UserPreferenceChanged -= OnSystemSettingsChanged;
            watcher.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            if (menuFont != null) menuFont.Dispose();
            base.ExitThreadCore();
        }
    }

    // ダイアログの土台
    //
    // 中身の文字は、Windows 標準の文字サイズの 4/3 倍にする（拡大率・文字サイズが 100% のとき 16px）。
    // 余白などの大きさも、同じ割合で大きくする。表示するモニターの拡大率や、Windows の文字サイズの
    // 設定が変わったときは、中身を作り直す。
    abstract class ScaledDialog : Form
    {
        private const int WM_DPICHANGED = 0x02E0;
        private const float ContentScale = 4f / 3f;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private int dpi;
        private Font contentFont = null;
        private Font titleFont = null;
        private readonly Icon windowIcon;

        protected ScaledDialog()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None; // 拡大は Rebuild で自前で行う
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            // 支援技術にダイアログとして伝える。スクリーンリーダーが、開いたときに本文を読み上げる
            AccessibleRole = AccessibleRole.Dialog;
            windowIcon = AppInfo.LoadIcon(SystemInformation.SmallIconSize);
            Icon = windowIcon;

            // CenterScreen では、マウスポインターのあるモニターに表示される
            dpi = Dpi.ForPoint(Cursor.Position);

            // 開いている間に Windows の文字サイズの設定が変わったら、作り直す
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        protected Font TitleFont
        {
            get { return titleFont; }
        }

        // 拡大率 100%・標準の文字サイズのときのピクセル値を、いまの表示に合わせて拡大する
        protected int S(int pixels)
        {
            return Dpi.Scale(pixels * ContentScale, dpi);
        }

        // 中身のコントロールを作る。最初にフォーカスを当てるコントロールを返すこと。
        // 作り直しのたびに呼ばれるので、入力途中の値はフィールドに持っておくこと
        protected abstract Control BuildContent();

        // 中身を作る（作り直す）。派生クラスのコンストラクターの最後で呼ぶこと
        protected void Rebuild()
        {
            bool rebuilding = Controls.Count > 0;
            string focusedName = ActiveControl != null ? ActiveControl.Name : null;

            SuspendLayout();
            while (Controls.Count > 0) Controls[0].Dispose();

            Font oldContent, oldTitle;
            using (var basis = SystemFonts.MessageBoxFont)
            {
                oldContent = Dpi.ReplaceFont(ref contentFont, Dpi.CreateFont(basis, ContentScale, FontStyle.Regular, dpi));
                oldTitle = Dpi.ReplaceFont(ref titleFont, Dpi.CreateFont(basis, ContentScale * 1.5f, FontStyle.Bold, dpi));
            }
            Font = contentFont;
            // 古いタイトル用のフォントを使っていたラベルは、上ですでに破棄している
            if (oldContent != null) oldContent.Dispose();
            if (oldTitle != null) oldTitle.Dispose();

            Padding = new Padding(S(16));
            Control target = BuildContent();
            Theme.ApplyToDialog(this, Theme.IsDark);

            // 作り直した場合は、フォーカスがあったコントロールにフォーカスを戻す
            if (rebuilding && !string.IsNullOrEmpty(focusedName))
            {
                Control[] found = Controls.Find(focusedName, true);
                if (found.Length > 0) target = found[0];
            }
            ActiveControl = target;
            ResumeLayout(true);
        }

        protected Label MakeLabel(string text)
        {
            var label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Margin = new Padding(S(3));
            return label;
        }

        protected Button MakeButton(string name, string text)
        {
            var button = new Button();
            button.Name = name;
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(S(88), 0);
            button.Margin = new Padding(S(3));
            return button;
        }

        // 開いている間に、文字サイズの設定やテーマ（ダーク・ライト）が変わったら作り直す
        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (!IsDisposed) Rebuild();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this, Theme.IsDark);
        }

        protected override void WndProc(ref Message m)
        {
            // 別の拡大率のモニターへ移動したときは、その拡大率で作り直す
            if (m.Msg == WM_DPICHANGED)
            {
                dpi = (int)((long)m.WParam & 0xFFFF);
                var suggested = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                Location = new Point(suggested.Left, suggested.Top);
                Rebuild();
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            }
            base.Dispose(disposing);
            if (disposing)
            {
                if (contentFont != null) contentFont.Dispose();
                if (titleFont != null) titleFont.Dispose();
                windowIcon.Dispose();
            }
        }
    }

    // 「クリポットについて」ダイアログ
    class AboutForm : ScaledDialog
    {
        private Image iconImage = null;

        public AboutForm()
        {
            Rebuild();
        }

        // 表示言語が変わったとき
        public void RefreshTexts()
        {
            Rebuild();
        }

        protected override Control BuildContent()
        {
            Texts t = Texts.Current;
            Text = t.AboutTitle;
            int gap = S(3);

            var layout = new TableLayoutPanel();
            layout.AutoSize = true;
            layout.ColumnCount = 2;
            layout.RowCount = 2;
            layout.Dock = DockStyle.Fill;

            // 左: アイコン
            if (iconImage != null) iconImage.Dispose();
            int iconSize = S(64);
            using (var icon = AppInfo.LoadIcon(new Size(iconSize, iconSize)))
            {
                iconImage = icon.ToBitmap();
            }
            var pic = new PictureBox();
            pic.Size = new Size(iconSize, iconSize);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.Image = iconImage;
            pic.Margin = new Padding(0, 0, S(16), 0);
            layout.Controls.Add(pic, 0, 0);

            // 右: テキスト
            var info = new FlowLayoutPanel();
            info.FlowDirection = FlowDirection.TopDown;
            info.AutoSize = true;
            info.WrapContents = false;

            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            var title = MakeLabel(t.AppName + "  v" + v.Major + "." + v.Minor + "." + v.Build);
            title.Font = TitleFont;
            info.Controls.Add(title);
            info.Controls.Add(MakeLabel(t.Description));

            var copyright = MakeLabel(AppInfo.Copyright);
            copyright.Margin = new Padding(gap, S(14), gap, 0);
            info.Controls.Add(copyright);
            info.Controls.Add(MakeLabel(AppInfo.License));

            if (AppInfo.RepositoryUrl.Length > 0)
            {
                var link = new LinkLabel();
                link.Name = "repository";
                link.Text = AppInfo.RepositoryUrl;
                link.AutoSize = true;
                link.Margin = new Padding(gap, S(14), gap, 0);
                link.LinkClicked += (s, e) =>
                {
                    try { Process.Start(AppInfo.RepositoryUrl); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, Texts.Current.AppName); }
                };
                info.Controls.Add(link);
            }
            layout.Controls.Add(info, 1, 0);

            // 下: OK ボタン
            Button ok = MakeButton("ok", t.Ok);
            ok.Anchor = AnchorStyles.Right;
            ok.Margin = new Padding(gap, S(18), 0, 0);
            ok.Click += (s, e) => Close();
            layout.Controls.Add(ok, 0, 1);
            layout.SetColumnSpan(ok, 2);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = ok;

            // 最初のフォーカスは OK ボタン。本文は、スクリーンリーダーがダイアログを開いたときに読み上げる
            return ok;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && iconImage != null) iconImage.Dispose();
        }
    }

    // 「設定」ダイアログ。「OK」で反映し、「キャンセル」で変更を捨てる
    class SettingsForm : ScaledDialog
    {
        private static readonly string[] LanguageCodes =
        {
            Settings.LanguageAuto, Settings.LanguageJapanese, Settings.LanguageEnglish,
        };

        private readonly Action<Settings> apply;

        // 入力途中の値（作り直しても消えないように、コントロールではなくここに持つ）
        private bool notify;
        private string folder;
        private string language;

        public SettingsForm(Settings current, Action<Settings> apply)
        {
            this.apply = apply;
            notify = current.NotifyOnSave;
            folder = current.EffectiveSaveFolder;
            language = current.Language;
            Rebuild();
        }

        protected override Control BuildContent()
        {
            Texts t = Texts.Current;
            Text = t.SettingsTitle;
            int gap = S(3);
            int sectionGap = S(14);

            var layout = new TableLayoutPanel();
            layout.AutoSize = true;
            layout.ColumnCount = 1;
            layout.Dock = DockStyle.Fill;

            // 保存時に通知する
            var notifyBox = new CheckBox();
            notifyBox.Name = "notify";
            notifyBox.Text = t.NotifyOnSave;
            notifyBox.AutoSize = true;
            notifyBox.Margin = new Padding(gap);
            notifyBox.Checked = notify;
            notifyBox.CheckedChanged += (s, e) => notify = notifyBox.Checked;
            layout.Controls.Add(notifyBox);

            // 保存先フォルダ
            Label folderLabel = MakeLabel(t.SaveFolder);
            folderLabel.Margin = new Padding(gap, sectionGap, gap, 0);
            layout.Controls.Add(folderLabel);

            var folderBox = new TextBox();
            folderBox.Name = "folder";
            folderBox.ReadOnly = true; // 選べなくするのではなく、読み取り専用にして読めるようにする
            folderBox.Text = folder;
            folderBox.AccessibleName = Texts.WithoutAccessKey(t.SaveFolder);
            folderBox.Width = S(400);
            folderBox.Margin = new Padding(gap);
            layout.Controls.Add(folderBox);

            var folderButtons = new FlowLayoutPanel();
            folderButtons.AutoSize = true;
            folderButtons.WrapContents = false;
            folderButtons.Margin = new Padding(0);
            Button browse = MakeButton("browse", t.Browse);
            browse.Click += (s, e) => BrowseFolder(folderBox);
            folderButtons.Controls.Add(browse);
            Button reset = MakeButton("reset", t.ResetFolder);
            reset.Click += (s, e) =>
            {
                folder = Settings.DefaultSaveFolder;
                folderBox.Text = folder;
            };
            folderButtons.Controls.Add(reset);
            layout.Controls.Add(folderButtons);

            // 表示言語
            Label languageLabel = MakeLabel(t.Language);
            languageLabel.Margin = new Padding(gap, sectionGap, gap, 0);
            layout.Controls.Add(languageLabel);

            var languageBox = new ComboBox();
            languageBox.Name = "language";
            languageBox.DropDownStyle = ComboBoxStyle.DropDownList;
            languageBox.AccessibleName = Texts.WithoutAccessKey(t.Language);
            string[] languageNames = { t.LanguageAuto, Texts.JapaneseName, Texts.EnglishName };
            languageBox.Items.AddRange(languageNames);
            int widest = 0;
            foreach (string name in languageNames)
            {
                widest = Math.Max(widest, TextRenderer.MeasureText(name, Font).Width);
            }
            languageBox.Width = widest + S(40);
            languageBox.SelectedIndex = Math.Max(0, Array.IndexOf(LanguageCodes, language));
            languageBox.SelectedIndexChanged += (s, e) =>
            {
                language = LanguageCodes[languageBox.SelectedIndex];
            };
            languageBox.Margin = new Padding(gap);
            layout.Controls.Add(languageBox);

            // OK・キャンセル
            var buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.WrapContents = false;
            buttons.Anchor = AnchorStyles.Right;
            buttons.Margin = new Padding(0, S(18), 0, 0);
            Button ok = MakeButton("ok", t.Ok);
            ok.Click += (s, e) => Confirm();
            buttons.Controls.Add(ok);
            Button cancel = MakeButton("cancel", t.Cancel);
            cancel.Click += (s, e) => Close();
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;

            return notifyBox;
        }

        private void BrowseFolder(TextBox folderBox)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = Texts.Current.ChooseFolder;
                dialog.ShowNewFolderButton = true;
                if (Directory.Exists(folder)) dialog.SelectedPath = folder;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    folder = dialog.SelectedPath;
                    folderBox.Text = folder;
                }
            }
        }

        private void Confirm()
        {
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Texts.Current.FolderCreateFailed + Environment.NewLine + ex.Message,
                    Texts.Current.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var changed = new Settings();
            changed.NotifyOnSave = notify;
            // 既定の場所なら空にしておく（ピクチャフォルダの場所が変わっても追従するように）
            changed.SaveFolder =
                string.Equals(folder, Settings.DefaultSaveFolder, StringComparison.OrdinalIgnoreCase) ? "" : folder;
            changed.Language = language;
            apply(changed);
            Close();
        }
    }

    // クリップボードの変更通知 (WM_CLIPBOARDUPDATE) を受け取るための不可視ウィンドウ
    class ClipboardWatcher : NativeWindow, IDisposable
    {
        private const int WM_CLIPBOARDUPDATE = 0x031D;
        private static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        public event EventHandler ClipboardChanged;

        public ClipboardWatcher()
        {
            var cp = new CreateParams();
            cp.Parent = HWND_MESSAGE; // メッセージ専用ウィンドウ
            CreateHandle(cp);
            AddClipboardFormatListener(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CLIPBOARDUPDATE)
            {
                var handler = ClipboardChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(Handle);
                DestroyHandle();
            }
        }
    }
}
