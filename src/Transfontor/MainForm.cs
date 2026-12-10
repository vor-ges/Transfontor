using System.Runtime.InteropServices;
using Transfontor.Clipboard;
using Transfontor.Configuration;
using Transfontor.Core;
using Transfontor.Input;
using Transfontor.Localization;

namespace Transfontor;

public sealed class MainForm : Form
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int WM_HOTKEY = 0x0312;
    private const int HotkeyId = 0x7F01;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int MenuGap = 12;

    private readonly InputHook _hook = new();
    private readonly SelectionManager _selectionManager = new();
    private readonly ClipboardManager _clipboardManager = new();
    private readonly UnicodeConverter _converter = new();
    private readonly FontManager _fontManager = new();
    private readonly SettingsManager _settingsManager = new();
    private readonly AppSettings _settings;
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _trayMenu = new();
    private readonly ToolStripMenuItem _enabledItem;
    private readonly ToolStripMenuItem _triggerMenu = new();
    private readonly ToolStripMenuItem _hotkeyItem = new() { Enabled = false };
    private ToolStripItem? _settingsItem;
    private ToolStripItem? _aboutItem;
    private ToolStripItem? _exitItem;
    private readonly ContextMenuStrip _menu;
    private volatile bool _menuVisible;
    private bool _enabled = true;
    private bool _isProcessing;
    private bool _aboutOpen;
    private readonly bool _showWelcome;

    public MainForm(bool showWelcome = false)
    {
        _showWelcome = showWelcome;
        ShowInTaskbar = false;
        _settings = _settingsManager.Load();
        Localizer.SetLanguage(_settings.Language); // 未設定なら OS の表示言語
        _hook.Trigger = TriggerDefinition.Find(_settings.TriggerId);

        _menu = BuildFontMenu();

        _enabledItem = new ToolStripMenuItem(string.Empty, null, (_, _) => ToggleEnabled()) { Checked = true };
        BuildTriggerMenu();
        _trayMenu.Items.Add(_enabledItem);
        _trayMenu.Items.Add(_triggerMenu);
        _settingsItem = _trayMenu.Items.Add(string.Empty, null, (_, _) => ShowSettings());
        _aboutItem = _trayMenu.Items.Add(string.Empty, null, (_, _) => ShowAbout());
        _trayMenu.Items.Add("-");
        _exitItem = _trayMenu.Items.Add(string.Empty, null, (_, _) => Close());
        ApplyLanguage();
        Localizer.LanguageChanged += ApplyLanguage;

        _trayIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "Transfontor",
            Visible = true,
            ContextMenuStrip = _trayMenu
        };

        // フックスレッドから呼ばれる。ここでは UI スレッドへ渡すだけにして即座に戻る。
        _hook.TriggerFired += point => BeginInvoke(() => ShowMenuAt(point));

        // 非アクティブなまま出したメニューは外クリックで閉じないので、フックで閉じる。
        _hook.ButtonDown += point =>
        {
            if (_menuVisible)
            {
                BeginInvoke(() =>
                {
                    if (_menu.Visible && !IsInsideMenu(point))
                    {
                        _menu.Close();
                    }
                });
            }
        };
    }

    private static Icon LoadTrayIcon()
    {
        using var stream = typeof(MainForm).Assembly
            .GetManifestResourceStream("Transfontor.ico");

        return stream is null
            ? SystemIcons.Application
            : new Icon(stream, SystemInformation.SmallIconSize);
    }

    // フォームは表示せず、ハンドルだけ作ってフックを開始する。
    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated)
        {
            CreateHandle();
        }
        base.SetVisibleCore(false);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // 初回表示で遅くならないよう、メニューのウィンドウ作成とフォント測定を済ませておく。
        _ = _menu.Handle;
        _ = _menu.PreferredSize;
        foreach (var parent in _menu.Items.OfType<ToolStripMenuItem>().Where(item => item.HasDropDownItems))
        {
            _ = parent.DropDown.Handle;
            _ = parent.DropDown.PreferredSize;
        }

        _hook.Start();

        // インストール直後だけ、タスクトレイに常駐したことを知らせる。
        if (_showWelcome)
        {
            _trayIcon.ShowBalloonTip(
                4000,
                "Transfontor",
                Localizer.Format("balloon.running", _hook.Trigger.Label),
                ToolTipIcon.Info);
        }

        // フック方式が効かない環境向けの保険。Ctrl + Alt + F でカーソル位置にメニューを出す。
        RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (uint)Keys.F);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam == (IntPtr)HotkeyId)
        {
            if (_enabled)
            {
                ShowMenuAt(Cursor.Position);
            }
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnregisterHotKey(Handle, HotkeyId);
        _hook.Dispose();
        _menu.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.OnFormClosing(e);
    }

    private ContextMenuStrip BuildFontMenu()
    {
        // メニュー項目は固定なので、起動時に一度だけ作って使い回す。
        var menu = new ContextMenuStrip { Font = new Font("Segoe UI Symbol", 11f) };
        foreach (var group in _fontManager.Groups)
        {
            if (!group.HasSubMenu)
            {
                menu.Items.Add(CreateFontItem(group.Preview));
                continue;
            }

            // グループ名は見本スタイルで表示し、その下にボールド/イタリックなどを並べる。
            var parent = new ToolStripMenuItem(_converter.Convert(group.Name, group.Preview.Id))
            {
                // カーソルの左側にメニューを出すので、サブメニューも左へ開いてカーソル付近を避ける。
                DropDownDirection = ToolStripDropDownDirection.Left
            };
            parent.DropDown.Font = menu.Font;
            foreach (var font in group.Fonts)
            {
                parent.DropDownItems.Add(CreateFontItem(font));
            }
            menu.Items.Add(parent);
        }
        menu.Opened += (_, _) => _menuVisible = true;
        menu.Closed += (_, _) => _menuVisible = false;
        return menu;
    }

    private ToolStripMenuItem CreateFontItem(FontDefinition font)
    {
        var item = new ToolStripMenuItem(_converter.Convert(font.Name, font.Id));
        var fontId = font.Id;
        item.Click += async (_, _) => await ConvertSelectionAsync(fontId);
        return item;
    }

    /// <summary>メイン/サブメニューのいずれかの上か (サブメニューは別ウィンドウなので個別に見る)。</summary>
    private bool IsInsideMenu(Point point) =>
        _menu.Bounds.Contains(point)
        || _menu.Items.OfType<ToolStripMenuItem>()
            .Any(item => item.DropDown.Visible && item.DropDown.Bounds.Contains(point));

    private void BuildTriggerMenu()
    {
        foreach (var trigger in TriggerDefinition.All)
        {
            var item = new ToolStripMenuItem(trigger.Label)
            {
                Checked = trigger.Id == _hook.Trigger.Id,
                Tag = trigger
            };
            item.Click += (_, _) => SelectTrigger(trigger);
            _triggerMenu.DropDownItems.Add(item);
        }
        _triggerMenu.DropDownItems.Add("-");
        _triggerMenu.DropDownItems.Add(_hotkeyItem);
    }

    private void SelectTrigger(TriggerDefinition trigger)
    {
        _hook.Trigger = trigger;
        _settings.TriggerId = trigger.Id;
        _settingsManager.Save(_settings);
        foreach (var item in _triggerMenu.DropDownItems.OfType<ToolStripMenuItem>())
        {
            item.Checked = item.Tag is TriggerDefinition t && t.Id == trigger.Id;
        }
    }

    /// <summary>言語を切り替えたときに、トレイメニューの文字をすべて更新する。</summary>
    private void ApplyLanguage()
    {
        _enabledItem.Text = Localizer.Get(_enabled ? "tray.enabled" : "tray.disabled");
        _triggerMenu.Text = Localizer.Get("tray.trigger");
        _hotkeyItem.Text = Localizer.Get("tray.hotkey");
        foreach (var item in _triggerMenu.DropDownItems.OfType<ToolStripMenuItem>())
        {
            if (item.Tag is TriggerDefinition trigger)
            {
                item.Text = trigger.Label;
            }
        }
        if (_settingsItem is not null) _settingsItem.Text = Localizer.Get("tray.settings");
        if (_aboutItem is not null) _aboutItem.Text = Localizer.Get("tray.about");
        if (_exitItem is not null) _exitItem.Text = Localizer.Get("tray.exit");
    }

    private void ToggleEnabled()
    {
        _enabled = !_enabled;
        _hook.Enabled = _enabled;
        _enabledItem.Checked = _enabled;
        _enabledItem.Text = Localizer.Get(_enabled ? "tray.enabled" : "tray.disabled");
    }

    private void ShowSettings()
    {
        using var settings = new UI.SettingsForm(_settings, () => _settingsManager.Save(_settings));
        settings.ShowDialog(this);
    }

    private void ShowAbout()
    {
        if (_aboutOpen)
        {
            return;
        }

        _aboutOpen = true;
        try
        {
            using var about = new UI.AboutForm();
            about.ShowDialog(this);
        }
        finally
        {
            _aboutOpen = false;
        }
    }

    /// <summary>選択文字列の取得はここでは行わない。メニューを即座に出す。</summary>
    private void ShowMenuAt(Point cursor)
    {
        if (_isProcessing)
        {
            return;
        }

        if (_menu.Visible)
        {
            _menu.Close();
        }
        _menu.Show(ChooseMenuLocation(cursor));
    }

    /// <summary>
    /// 通常のコンテキストメニューはカーソルの右下に出るので、
    /// こちらはカーソルの左側 → 上側 の順に避けて配置する。
    /// </summary>
    private Point ChooseMenuLocation(Point cursor)
    {
        var work = Screen.FromPoint(cursor).WorkingArea;
        var size = _menu.PreferredSize;

        int ClampX(int x) => Math.Max(work.Left, Math.Min(x, work.Right - size.Width));
        int ClampY(int y) => Math.Max(work.Top, Math.Min(y, work.Bottom - size.Height));

        var left = cursor.X - size.Width - MenuGap;
        if (left >= work.Left)
        {
            return new Point(left, ClampY(cursor.Y));
        }

        var above = cursor.Y - size.Height - MenuGap;
        if (above >= work.Top)
        {
            return new Point(ClampX(cursor.X), above);
        }

        // 左にも上にも収まらない小さな画面では、右側に逃がす。
        return new Point(ClampX(cursor.X + MenuGap), ClampY(cursor.Y));
    }

    /// <summary>項目を選んだ後で、コピー → 変換 → 貼り付け → クリップボード復元を行う。</summary>
    private async Task ConvertSelectionAsync(string fontId)
    {
        if (_isProcessing)
        {
            return;
        }

        _isProcessing = true;
        var snapshotTaken = false;
        try
        {
            for (var i = 0; i < 40 && _menu.Visible; i++)
            {
                await Task.Delay(5); // メニューが閉じるのを待つ
            }

            _clipboardManager.Capture();
            snapshotTaken = true;

            var selected = await _selectionManager.CaptureCopyAsync(_clipboardManager);
            if (string.IsNullOrEmpty(selected))
            {
                System.Media.SystemSounds.Beep.Play(); // 選択範囲なし
                return;
            }

            var converted = _converter.Convert(selected, fontId);
            if (_clipboardManager.SetText(converted))
            {
                _selectionManager.Paste();
                await Task.Delay(250); // 貼り付け完了前に復元しない
            }
        }
        catch
        {
            System.Media.SystemSounds.Beep.Play();
        }
        finally
        {
            if (snapshotTaken)
            {
                _clipboardManager.Restore();
            }
            _isProcessing = false;
        }
    }
}
