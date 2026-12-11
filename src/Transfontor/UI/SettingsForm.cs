using System.Diagnostics;
using Transfontor.Configuration;
using Transfontor.Core;
using Transfontor.Localization;

namespace Transfontor.UI;

public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly Action _save;
    private readonly Label _languageLabel = new()
    {
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, 0, 12, 0)
    };
    private readonly ComboBox _languageBox = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Fill,
        DisplayMember = nameof(Language.NativeName)
    };
    private readonly Label _versionLabel = new()
    {
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, 12, 12, 0)
    };
    private readonly Label _versionValueLabel = new()
    {
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, 12, 0, 0),
        Text = UpdateChecker.CurrentVersionText
    };
    private readonly Button _checkUpdateButton = new()
    {
        Dock = DockStyle.Fill,
        FlatStyle = FlatStyle.Flat,
        Margin = new Padding(0, 12, 0, 0),
        MinimumSize = new Size(88, 30)
    };
    private readonly Button _closeButton = new()
    {
        AutoSize = true,
        DialogResult = DialogResult.OK,
        Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        FlatStyle = FlatStyle.Flat,
        MinimumSize = new Size(88, 30)
    };
    private readonly CancellationTokenSource _updateCheckCancellation = new();

    public SettingsForm(AppSettings settings, Action save)
    {
        _settings = settings;
        _save = save;

        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(400, 230);
        // AcceptButton にすると既定ボタンの枠が太く描かれるため、Esc 用の CancelButton だけにする
        CancelButton = _closeButton;
        StylePlainButton(_checkUpdateButton);
        StylePlainButton(_closeButton);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_languageLabel, 0, 0);
        layout.Controls.Add(_languageBox, 1, 0);
        // 構成は VRCollapse の設定画面に寄せる: バージョン表示と確認ボタン
        layout.Controls.Add(_versionLabel, 0, 1);
        layout.Controls.Add(_versionValueLabel, 1, 1);
        layout.Controls.Add(_checkUpdateButton, 1, 2);
        layout.Controls.Add(_closeButton, 0, 4);
        layout.SetColumnSpan(_closeButton, 2);
        Controls.Add(layout);

        // 項目は各言語の自国語表記。先に選択状態を作ってから、変更イベントをつなぐ。
        _languageBox.DataSource = Localizer.Languages.ToList();
        _languageBox.SelectedItem = Localizer.Languages.First(language => language.Code == Localizer.Current);
        _languageBox.SelectedIndexChanged += OnLanguageSelected;

        _checkUpdateButton.Click += async (_, _) => await CheckForUpdatesAsync();

        Localizer.LanguageChanged += ApplyLanguage;
        FormClosed += (_, _) =>
        {
            Localizer.LanguageChanged -= ApplyLanguage;
            _updateCheckCancellation.Cancel();
        };
        ApplyLanguage();
    }

    // 無機質な細枠ボタン（古典的な設定ツールの見た目に寄せる）
    private static void StylePlainButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = Color.FromArgb(240, 240, 240);
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(173, 173, 173);
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 245, 245);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(225, 225, 225);
    }

    private void OnLanguageSelected(object? sender, EventArgs e)
    {
        if (_languageBox.SelectedItem is not Language language)
        {
            return;
        }

        _settings.Language = language.Code;
        _save();
        Localizer.SetLanguage(language.Code); // トレイメニューやこの画面の文字が即座に切り替わる
    }

    private void ApplyLanguage()
    {
        Text = Localizer.Get("settings.title");
        _languageLabel.Text = Localizer.Get("settings.language");
        _versionLabel.Text = Localizer.Get("settings.version");
        if (_checkUpdateButton.Enabled)
            _checkUpdateButton.Text = Localizer.Get("settings.checkUpdate");
        _closeButton.Text = Localizer.Get("settings.close");
    }

    private async Task CheckForUpdatesAsync()
    {
        _checkUpdateButton.Enabled = false;
        _checkUpdateButton.Text = Localizer.Get("settings.checking");
        try
        {
            var result = await UpdateChecker.CheckAsync(_updateCheckCancellation.Token);
            if (IsDisposed)
                return;

            switch (result.Status)
            {
                case UpdateCheckStatus.UpdateAvailable:
                    var answer = MessageBox.Show(
                        this,
                        Localizer.Format("update.available", result.LatestVersion, UpdateChecker.CurrentVersionText),
                        Text,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    if (answer == DialogResult.Yes)
                        OpenDownloadPage(result.DownloadUrl);
                    break;
                case UpdateCheckStatus.UpToDate:
                    MessageBox.Show(
                        this,
                        Localizer.Format("update.upToDate", UpdateChecker.CurrentVersionText),
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    break;
                default:
                    MessageBox.Show(
                        this,
                        Localizer.Get("update.failed"),
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            // フォームを閉じた場合は何も表示しない
        }
        finally
        {
            if (!IsDisposed)
            {
                _checkUpdateButton.Enabled = true;
                _checkUpdateButton.Text = Localizer.Get("settings.checkUpdate");
            }
        }
    }

    private static void OpenDownloadPage(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // ブラウザを開けない場合は何もしない（Release ページは README から辿れる）
        }
    }
}
