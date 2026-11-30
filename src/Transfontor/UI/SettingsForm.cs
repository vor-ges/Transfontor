using Transfontor.Configuration;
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
    private readonly Button _closeButton = new()
    {
        AutoSize = true,
        DialogResult = DialogResult.OK,
        Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        MinimumSize = new Size(88, 30)
    };

    public SettingsForm(AppSettings settings, Action save)
    {
        _settings = settings;
        _save = save;

        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(400, 140);
        AcceptButton = _closeButton;
        CancelButton = _closeButton;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(_languageLabel, 0, 0);
        layout.Controls.Add(_languageBox, 1, 0);
        layout.Controls.Add(_closeButton, 0, 1);
        layout.SetColumnSpan(_closeButton, 2);
        Controls.Add(layout);

        // 項目は各言語の自国語表記。先に選択状態を作ってから、変更イベントをつなぐ。
        _languageBox.DataSource = Localizer.Languages.ToList();
        _languageBox.SelectedItem = Localizer.Languages.First(language => language.Code == Localizer.Current);
        _languageBox.SelectedIndexChanged += OnLanguageSelected;

        Localizer.LanguageChanged += ApplyLanguage;
        FormClosed += (_, _) => Localizer.LanguageChanged -= ApplyLanguage;
        ApplyLanguage();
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
        _closeButton.Text = Localizer.Get("settings.close");
    }
}
