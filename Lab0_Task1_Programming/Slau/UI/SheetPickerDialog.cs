using System.Windows.Forms;

namespace SlauLab6.UI;

public sealed class SheetPickerDialog : Form
{
    private readonly ComboBox _selector;
    public string SelectedSheet => _selector.SelectedItem?.ToString() ?? "";

    public SheetPickerDialog(IReadOnlyList<string> sheetNames)
    {
        Text = "Выбор листа Excel";
        Width = 440;
        Height = 175;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 10);
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(15) };
        layout.Controls.Add(new Label { Text = "Выбери лист с коэффициентами A и B:", AutoSize = true });
        _selector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 375 };
        _selector.Items.AddRange(sheetNames.Cast<object>().ToArray());
        _selector.SelectedIndex = 0;
        layout.Controls.Add(_selector);
        var buttons = new FlowLayoutPanel { Width = 375, Height = 38, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(new Button { Text = "ОК", DialogResult = DialogResult.OK, Width = 94 });
        buttons.Controls.Add(new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Width = 94 });
        layout.Controls.Add(buttons);
        Controls.Add(layout);
    }
}
