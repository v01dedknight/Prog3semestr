#nullable enable
using System.Drawing;
using System.Windows.Forms;

namespace Lab0_Task1_Programming.Controls
{
    partial class Lab6LeastSquaresControl
    {
        private System.ComponentModel.IContainer? components = null;
        private TableLayoutPanel root = null!, inputs = null!, body = null!, left = null!;
        private MenuStrip mainMenu = null!;
        private ToolStripMenuItem calculationMenu = null!, calculateItem = null!, clearItem = null!, dataMenu = null!, excelItem = null!, googleItem = null!, generateItem = null!, exampleItem = null!, pasteItem = null!;
        private Label countLabel = null!, googleLabel = null!, statusLabel = null!;
        private TextBox countBox = null!, googleBox = null!, resultBox = null!;
        private DataGridView pointsGrid = null!;
        private DataGridViewTextBoxColumn xColumn = null!, yColumn = null!;
        private GroupBox pointsGroup = null!, resultsGroup = null!, graphGroup = null!;
        private LeastSquaresPlotPanel plot = null!;
        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }
        private void InitializeComponent()
        {
            root = new TableLayoutPanel(); inputs = new TableLayoutPanel(); body = new TableLayoutPanel(); left = new TableLayoutPanel();
            mainMenu = new MenuStrip(); calculationMenu = new ToolStripMenuItem(); calculateItem = new ToolStripMenuItem(); clearItem = new ToolStripMenuItem();
            dataMenu = new ToolStripMenuItem(); excelItem = new ToolStripMenuItem(); googleItem = new ToolStripMenuItem(); generateItem = new ToolStripMenuItem(); exampleItem = new ToolStripMenuItem(); pasteItem = new ToolStripMenuItem();
            countLabel = new Label(); googleLabel = new Label(); statusLabel = new Label();
            countBox = new TextBox(); googleBox = new TextBox(); resultBox = new TextBox();
            pointsGrid = new DataGridView(); xColumn = new DataGridViewTextBoxColumn(); yColumn = new DataGridViewTextBoxColumn();
            pointsGroup = new GroupBox(); resultsGroup = new GroupBox(); graphGroup = new GroupBox(); plot = new LeastSquaresPlotPanel();
            SuspendLayout(); root.SuspendLayout(); inputs.SuspendLayout(); body.SuspendLayout(); left.SuspendLayout(); mainMenu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pointsGrid).BeginInit();
            // Команды в MenuStrip.
            mainMenu.Dock = DockStyle.Fill; mainMenu.Items.AddRange(new ToolStripItem[] { calculationMenu, dataMenu }); mainMenu.Name = "mainMenu";
            calculationMenu.Text = "Расчёт"; calculationMenu.DropDownItems.AddRange(new ToolStripItem[] { calculateItem, clearItem });
            calculateItem.Text = "Рассчитать обе модели"; calculateItem.Click += CalculateClick;
            clearItem.Text = "Очистить"; clearItem.Click += ClearClick;
            dataMenu.Text = "Данные"; dataMenu.DropDownItems.AddRange(new ToolStripItem[] { excelItem, googleItem, pasteItem, generateItem, exampleItem });
            excelItem.Text = "Загрузить Excel (.xlsx)"; excelItem.Click += ExcelClick;
            googleItem.Text = "Загрузить Google Sheets"; googleItem.Click += GoogleClick;
            pasteItem.Text = "Вставить два столбца"; pasteItem.Click += PasteClick;
            generateItem.Text = "Сгенерировать точки"; generateItem.Click += GenerateClick;
            exampleItem.Text = "Контрольный пример"; exampleItem.Click += ExampleClick;
            // Параметры генерации и ссылка для импорта.
            inputs.Dock = DockStyle.Fill; inputs.ColumnCount = 4; inputs.RowCount = 1;
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115)); inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112)); inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            countLabel.Text = "Число точек:"; countLabel.Dock = DockStyle.Fill; countLabel.TextAlign = ContentAlignment.MiddleLeft;
            countBox.Text = "12"; countBox.Dock = DockStyle.Fill; countBox.Name = "countBox";
            googleLabel.Text = "Google Sheets:"; googleLabel.Dock = DockStyle.Fill; googleLabel.TextAlign = ContentAlignment.MiddleLeft;
            googleBox.Dock = DockStyle.Fill; googleBox.Name = "googleBox"; googleBox.PlaceholderText = "Ссылка на таблицу с открытым доступом";
            inputs.Controls.Add(countLabel, 0, 0); inputs.Controls.Add(countBox, 1, 0); inputs.Controls.Add(googleLabel, 2, 0); inputs.Controls.Add(googleBox, 3, 0);
            statusLabel.Text = "Введите пары x, y."; statusLabel.Dock = DockStyle.Fill; statusLabel.TextAlign = ContentAlignment.MiddleLeft; statusLabel.AutoEllipsis = true;
            // Таблица точек и результаты слева, график справа.
            body.Dock = DockStyle.Fill; body.ColumnCount = 2; body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            left.Dock = DockStyle.Fill; left.ColumnCount = 1; left.RowCount = 2;
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 45)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            pointsGroup.Text = "Исходные точки (X, Y)"; pointsGroup.Dock = DockStyle.Fill;
            pointsGrid.Dock = DockStyle.Fill; pointsGrid.Name = "pointsGrid"; pointsGrid.BackgroundColor = Color.White;
            pointsGrid.AllowUserToAddRows = true; pointsGrid.AllowUserToDeleteRows = true; pointsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            pointsGrid.RowHeadersWidth = 45; pointsGrid.Columns.AddRange(new DataGridViewColumn[] { xColumn, yColumn });
            xColumn.Name = "xColumn"; xColumn.HeaderText = "x"; yColumn.Name = "yColumn"; yColumn.HeaderText = "y";
            pointsGrid.CellValueChanged += PointsChanged; pointsGrid.RowsRemoved += PointsChanged;
            pointsGroup.Controls.Add(pointsGrid);
            resultsGroup.Text = "Коэффициенты и погрешность"; resultsGroup.Dock = DockStyle.Fill;
            resultBox.Dock = DockStyle.Fill; resultBox.Name = "resultBox"; resultBox.Multiline = true; resultBox.ReadOnly = true; resultBox.ScrollBars = ScrollBars.Vertical;
            resultBox.BackColor = Color.White; resultBox.Font = new Font("Consolas", 10F); resultsGroup.Controls.Add(resultBox);
            graphGroup.Text = "Графики аппроксимации"; graphGroup.Dock = DockStyle.Fill; plot.Dock = DockStyle.Fill; plot.Name = "plot"; graphGroup.Controls.Add(plot);
            left.Controls.Add(pointsGroup, 0, 0); left.Controls.Add(resultsGroup, 0, 1);
            body.Controls.Add(left, 0, 0); body.Controls.Add(graphGroup, 1, 0);
            root.Dock = DockStyle.Fill; root.ColumnCount = 1; root.RowCount = 4;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 29)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(mainMenu, 0, 0); root.Controls.Add(inputs, 0, 1); root.Controls.Add(statusLabel, 0, 2); root.Controls.Add(body, 0, 3);
            Controls.Add(root); AutoScaleMode = AutoScaleMode.Font; Name = "Lab6LeastSquaresControl"; Size = new Size(1144, 498);
            ((System.ComponentModel.ISupportInitialize)pointsGrid).EndInit();
            mainMenu.ResumeLayout(false); mainMenu.PerformLayout(); left.ResumeLayout(false); body.ResumeLayout(false); inputs.ResumeLayout(false); inputs.PerformLayout(); root.ResumeLayout(false); ResumeLayout(false);
        }
    }
}
