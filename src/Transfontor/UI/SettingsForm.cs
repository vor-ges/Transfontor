namespace Transfontor.UI;

public sealed class SettingsForm : Form
{
    public SettingsForm()
    {
        Text = "Transfontor 設定";
        Size = new Size(360, 180);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = Size;

        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "初期バージョンでは設定項目はありません。"
        });
    }
}
