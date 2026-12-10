using System.ComponentModel;
using System.Diagnostics;
using Transfontor.Localization;
using Transfontor.Updates;

namespace Transfontor.UI;

/// <summary>バージョン情報。最新バージョンの確認と、インストーラーのダウンロード・起動ができる。</summary>
public sealed class AboutForm : Form
{
    private const int ErrorCancelledByUser = 1223; // UAC でキャンセルされた

    private readonly Label _titleLabel = new() { AutoSize = true, Text = "Transfontor", Margin = new Padding(0, 0, 0, 4) };
    private readonly Label _versionLabel = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 12) };
    private readonly Label _statusLabel = new()
    {
        AutoSize = true,
        MaximumSize = new Size(380, 0),
        Margin = new Padding(0, 0, 0, 8)
    };
    private readonly ProgressBar _progress = new() { Width = 380, Height = 14, Visible = false, Margin = new Padding(0, 0, 0, 8) };
    private readonly Button _checkButton = NewButton();
    private readonly Button _downloadButton = NewButton();
    private readonly Button _pageButton = NewButton();
    private readonly Button _closeButton = NewButton();
    private readonly CancellationTokenSource _cancellation = new();
    private UpdateInfo? _update;
    private Func<string>? _status;
    private bool _busy;

    private static Button NewButton() => new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(96, 30),
        Margin = new Padding(0, 0, 8, 0)
    };

    private bool Alive => !IsDisposed && !Disposing;

    public AboutForm()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(20);

        _titleLabel.Font = new Font(Font.FontFamily, 14f, FontStyle.Bold);
        _closeButton.DialogResult = DialogResult.OK;
        AcceptButton = _closeButton;
        CancelButton = _closeButton;
        _downloadButton.Visible = false;
        _pageButton.Visible = false;

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };
        buttons.Controls.AddRange([_checkButton, _downloadButton, _pageButton, _closeButton]);

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        layout.Controls.AddRange([_titleLabel, _versionLabel, _statusLabel, _progress, buttons]);
        Controls.Add(layout);

        _checkButton.Click += OnCheckClicked;
        _downloadButton.Click += OnDownloadClicked;
        _pageButton.Click += (_, _) => OpenReleasePage();

        Localizer.LanguageChanged += ApplyLanguage;
        FormClosed += (_, _) =>
        {
            Localizer.LanguageChanged -= ApplyLanguage;
            _cancellation.Cancel();
            _cancellation.Dispose();
            _titleLabel.Font.Dispose();
        };
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        Text = Localizer.Get("tray.about");
        _versionLabel.Text = Localizer.Format("about.version", AppInfo.VersionText);
        _checkButton.Text = Localizer.Get("about.check");
        _downloadButton.Text = Localizer.Get("about.download");
        _pageButton.Text = Localizer.Get("about.openPage");
        _closeButton.Text = Localizer.Get("settings.close");
        _statusLabel.Text = _status?.Invoke() ?? string.Empty;
    }

    // 言語を切り替えても表示し直せるよう、文字列ではなく「作る関数」を持つ。
    private void SetStatus(Func<string>? status)
    {
        _status = status;
        _statusLabel.Text = status?.Invoke() ?? string.Empty;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _checkButton.Enabled = !busy;
        _downloadButton.Enabled = !busy;
        _pageButton.Enabled = !busy;
    }

    private async void OnCheckClicked(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return;
        }

        SetBusy(true);
        _progress.Style = ProgressBarStyle.Marquee;
        _progress.Visible = true;
        SetStatus(() => Localizer.Get("about.checking"));
        try
        {
            var update = await UpdateChecker.GetLatestAsync(_cancellation.Token);
            if (!Alive)
            {
                return;
            }

            _update = update;
            if (UpdateChecker.IsNewer(update.Version, AppInfo.Version))
            {
                var latest = update.VersionText;
                SetStatus(() => Localizer.Format("about.available", latest));
                _downloadButton.Visible = update.InstallerUrl is not null;
                _pageButton.Visible = true;
            }
            else
            {
                SetStatus(() => Localizer.Format("about.latest", AppInfo.VersionText));
                _downloadButton.Visible = false;
                _pageButton.Visible = false;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (Alive)
            {
                SetStatus(() => Localizer.Get("about.failed"));
            }
        }
        finally
        {
            if (Alive)
            {
                _progress.Visible = false;
                SetBusy(false);
            }
        }
    }

    private async void OnDownloadClicked(object? sender, EventArgs e)
    {
        if (_busy || _update is not { InstallerUrl: not null } update)
        {
            return;
        }

        SetBusy(true);
        _progress.Style = ProgressBarStyle.Continuous;
        _progress.Value = 0;
        _progress.Visible = true;
        SetStatus(() => Localizer.Format("about.downloading", 0));

        var progress = new Progress<int>(percent =>
        {
            if (!Alive)
            {
                return;
            }
            _progress.Value = Math.Clamp(percent, 0, 100);
            SetStatus(() => Localizer.Format("about.downloading", percent));
        });

        try
        {
            var path = await UpdateChecker.DownloadInstallerAsync(update, progress, _cancellation.Token);
            if (!Alive)
            {
                return;
            }

            // Transfontor は動かしたままインストーラーを起動する。
            // インストーラーが「終了してください」と促す画面を出し、終了後にインストールが進む。
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
            SetStatus(() => Localizer.Get("about.installerStarted"));
            _downloadButton.Visible = false;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelledByUser)
        {
            if (Alive)
            {
                SetStatus(null); // 管理者権限の確認をキャンセルしただけ
            }
        }
        catch (Exception)
        {
            if (Alive)
            {
                SetStatus(() => Localizer.Get("about.downloadFailed"));
            }
        }
        finally
        {
            if (Alive)
            {
                _progress.Visible = false;
                SetBusy(false);
            }
        }
    }

    private void OpenReleasePage()
    {
        if (_update is null)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(_update.PageUrl) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception)
        {
            SetStatus(() => Localizer.Get("about.failed"));
        }
    }
}
