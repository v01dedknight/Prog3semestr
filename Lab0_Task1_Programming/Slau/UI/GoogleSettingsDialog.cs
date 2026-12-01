using System.Windows.Forms;

namespace SlauLab6.UI;

public sealed class GoogleSettingsDialog : Form
{
    private readonly TextBox _url = new() { Dock = DockStyle.Fill };
    private readonly TextBox _tab = new() { Dock = DockStyle.Fill };
    private readonly TextBox _key = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly bool _isExport;

    public string SpreadsheetUrl => _url.Text.Trim();
    public string TabName => _tab.Text.Trim();
    public string CredentialPath => _key.Text.Trim();

    public GoogleSettingsDialog(bool export, string previousUrl = "", string previousKey = "")
    {
        _isExport = export;
        Text = export ? "Экспорт в Google Таблицы" : "Импорт из Google Таблиц";
        Font = new Font("Segoe UI", 10);
        Width = 640;
        Height = 315;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _url.Text = previousUrl;
        _key.Text = previousKey;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 195));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        layout.Controls.Add(new Label { Text = "URL / ID таблицы:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(_url, 1, 0);
        layout.Controls.Add(new Label { Text = "Лист для импорта:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(_tab, 1, 1);
        _tab.Enabled = !export;
        _tab.PlaceholderText = "Пусто — использовать первый лист";

        layout.Controls.Add(new Label { Text = "Ключ сервисного аккаунта:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        var keyPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        keyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        keyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        keyPanel.Controls.Add(_key, 0, 0);
        var browse = new Button { Text = "Выбрать JSON", Dock = DockStyle.Fill };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "JSON ключ (*.json)|*.json|Все файлы (*.*)|*.*",
                Title = "Выбор JSON-ключа Google Service Account"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK) _key.Text = dialog.FileName;
        };
        keyPanel.Controls.Add(browse, 1, 0);
        layout.Controls.Add(keyPanel, 1, 2);

        var hint = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            ForeColor = Color.FromArgb(79, 93, 114),
            Text = "В Google Cloud включи Google Sheets API, создай сервисный аккаунт, " +
                   "скачай его JSON-ключ и предоставь этому аккаунту доступ " +
                   "к документу через кнопку «Поделиться». JSON остаётся только на твоём ПК."
        };
        layout.Controls.Add(hint, 0, 3);
        layout.SetColumnSpan(hint, 2);

        var actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            WrapContents = false
        };
        var ok = new Button { Text = export ? "Создать лист" : "Загрузить", DialogResult = DialogResult.OK, Width = 140 };
        var cancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 100 };
        actions.Controls.Add(ok);
        actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 4);
        layout.SetColumnSpan(actions, 2);
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(layout);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK &&
            (string.IsNullOrWhiteSpace(SpreadsheetUrl) || string.IsNullOrWhiteSpace(CredentialPath)))
        {
            MessageBox.Show(this, "Укажи URL таблицы и выбери JSON-ключ сервисного аккаунта.",
                "Недостаточно данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }
}
