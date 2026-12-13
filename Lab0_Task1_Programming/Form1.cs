namespace Lab0_Task1_Programming
{
    public partial class Form1 : Form
    {
        private int _selectedLab;

        public Form1()
        {
            InitializeComponent();
            SelectLab(0);
        }

        private void LabButton_Click(object? sender, EventArgs e)
        {
            if (sender is Button button && button.Tag is int labNumber)
            {
                SelectLab(labNumber);
            }
        }

        private void SelectLab(int labNumber)
        {
            _selectedLab = labNumber;
            SetSelectedLabButton(labNumber);

            bool isLab0 = labNumber == 0;
            bool isLab1 = labNumber == 1;
            bool isLab2 = labNumber == 2;
            bool isLab3 = labNumber == 3;
            bool isLab4 = labNumber == 4;
            bool isLab5 = labNumber == 5;
            bool isLab6 = labNumber == 6;
            bool isLab7 = labNumber == 7;
            bool isLab8 = labNumber == 8;

            task1Button.Visible = isLab0 || isLab1 || isLab2 || isLab3 || isLab4 || isLab5 || isLab6 || isLab7 || isLab8;
            task2Button.Visible = isLab0;
            taskMenuCaption.Text = labNumber == -1 ? "Контрольная работа" : $"Лаб. {labNumber} задания:";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;

            if (labNumber == -1)
            {
                ShowControlWork();
            }
            else if (isLab0)
            {
                task1Button.Text = "Задание 1 п.3";
                task2Button.Text = "Задание 2 п.3";
                ShowTask1();
            }
            else if (isLab1)
            {
                task1Button.Text = "Задание";
                ShowLab1Task();
            }
            else if (isLab2)
            {
                task1Button.Text = "Задание";
                ShowLab2Task();
            }
            else if (isLab3)
            {
                task1Button.Text = "Задание";
                ShowLab3Task();
            }
            else if (isLab4)
            {
                task1Button.Text = "Задание";
                ShowLab4Task();
            }
            else if (isLab5)
            {
                task1Button.Text = "Задание";
                ShowLab5Task();
            }
            else if (isLab6)
            {
                task1Button.Text = "Задание";
                ShowLab6Task();
            }
            else if (isLab7)
            {
                task1Button.Text = "Задание";
                ShowLab7Task();
            }
            else if (isLab8)
            {
                task1Button.Text = "Задание";
                ShowLab8Task();
            }
            else
            {
                taskTitleLabel.Text = $"Лабораторная работа №{labNumber}";
                taskDescriptionLabel.Text = "Задания для этой лабораторной пока не добавлены.";
                emptyLabLabel.Text = "Здесь позже появятся задания этой лабораторной.";
                emptyLabLabel.Visible = true;
                emptyLabLabel.BringToFront();
            }
        }

        private void Task1Button_Click(object? sender, EventArgs e)
        {
            if (_selectedLab == 1)
            {
                ShowLab1Task();
            }
            else if (_selectedLab == 2)
            {
                ShowLab2Task();
            }
            else if (_selectedLab == 3)
            {
                ShowLab3Task();
            }
            else if (_selectedLab == 4)
            {
                ShowLab4Task();
            }
            else if (_selectedLab == 5)
            {
                ShowLab5Task();
            }
            else if (_selectedLab == 6)
            {
                ShowLab6Task();
            }
            else if (_selectedLab == 7)
            {
                ShowLab7Task();
            }
            else if (_selectedLab == 8)
            {
                ShowLab8Task();
            }
            else
            {
                ShowTask1();
            }
        }

        private void Task2Button_Click(object? sender, EventArgs e)
        {
            if (_selectedLab == 0)
            {
                ShowTask2();
            }
        }

        private void ShowTask1()
        {
            taskTitleLabel.Text = "Лабораторная работа №0 - Задание №1, пункт 3";
            taskDescriptionLabel.Text =
                "Из материала плотностью ρ изготовлен диск радиусом r. " +
                "Определить толщину диска h, при которой его масса равна m.";

            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab0Task1Point3Control.Visible = true;
            lab0Task1Point3Control.BringToFront();

            SetSelectedTaskButton(1);
        }

        private void ShowTask2()
        {
            taskTitleLabel.Text = "Лабораторная работа №0 - Задание №2, пункт 3";
            taskDescriptionLabel.Text =
                "Данные о группе людей: фамилия, имя, пол и рост. " +
                "Сгенерировать данные, сохранить их в CSV, считать файл, " +
                "вычислить средний рост мужчин и женщин и найти самых высоких.";

            lab0Task1Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab0Task2Point3Control.Visible = true;
            lab0Task2Point3Control.BringToFront();

            SetSelectedTaskButton(2);
        }

        private void ShowLab1Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №1 - Метод дихотомии";
            taskDescriptionLabel.Text =
                "По методичке: поиск локального минимума f(x) на [a, b] с точностью e. " +
                "По брифингу преподавателя также доступен режим поиска корня по смене знака. " +
                "График и расчёт запускаются отдельно через MenuStrip.";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab1DichotomyControl.Visible = true;
            lab1DichotomyControl.BringToFront();

            SetSelectedTaskButton(1);
        }

        private void ShowLab2Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №2 - Метод золотого сечения";
            taskDescriptionLabel.Text =
                "Поиск минимума, максимума или обоих экстремумов функции f(x) на [a, b] " +
                "методом золотого сечения с заданной точностью e. График показывает найденные точки.";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab2GoldenSectionControl.Visible = true;
            lab2GoldenSectionControl.BringToFront();

            SetSelectedTaskButton(1);
        }

        private void ShowLab3Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №3 - Метод Ньютона";
            taskDescriptionLabel.Text =
                "Поиск внутренних минимумов и максимумов функции f(x) методом Ньютона на [a, b] " +
                "с заданной точностью e. График показывает последовательные приближения x(n).";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab3NewtonControl.Visible = true;
            lab3NewtonControl.BringToFront();
            SetSelectedTaskButton(1);
        }

        private void ShowLab4Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №4 - Олимпиадные сортировки";
            taskDescriptionLabel.Text =
                "Пузырьковая, вставками, шейкерная, быстрая и BOGO. " +
                "Ввод через DataGridView, несколько алгоритмов через CheckBox, " +
                "сортировка по возрастанию/убыванию, время и одновременная визуализация.";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab4SortingControl.Visible = true;
            lab4SortingControl.BringToFront();

            SetSelectedTaskButton(1);
        }

        private void ShowLab5Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №5 — Вычисление определённого интеграла";
            taskDescriptionLabel.Text =
                "Левые, правые и средние прямоугольники, трапеции и метод Симпсона. " +
                "Одновременный выбор CheckBox, оценка точности e по Рунге, подбор n " +
                "и графическое отображение истории разбиений.";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab5IntegrationControl.Visible = true;
            lab5IntegrationControl.BringToFront();
            SetSelectedTaskButton(1);
        }

        private void ShowLab6Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №6 — Метод наименьших квадратов";
            taskDescriptionLabel.Text = "Линейная и квадратичная аппроксимация множества точек методом наименьших квадратов. " +
                "Ввод через DataGridView, импорт Excel и Google Sheets, генерация и график.";
            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            quadraticEquationControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            lab6LeastSquaresControl.Visible = true;
            lab6LeastSquaresControl.BringToFront();
            SetSelectedTaskButton(1);
        }

        private void ShowLab7Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №7 — Методы решения СЛАУ";
            taskDescriptionLabel.Text = "По методичке №6: A·X + B = 0. Методы Гаусса, Жордана–Гаусса и Крамера. " +
                "N от 2 до 50, асинхронный расчёт, время выполнения, импорт и экспорт Excel / Google Sheets.";
            foreach (Control child in contentPanel.Controls)
                child.Visible = child == lab7SlauControl;
            lab7SlauControl.BringToFront();
            SetSelectedTaskButton(1);
        }

        private void ShowLab8Task()
        {
            taskTitleLabel.Text = "Лабораторная работа №8 — Метод покоординатного спуска";
            taskDescriptionLabel.Text = "Поиск минимума функции f(x, y) из начальной точки: последовательные шаги по X и Y. " +
                "При отсутствии улучшения шаг уменьшается; график показывает траекторию спуска.";
            foreach (Control child in contentPanel.Controls)
                child.Visible = child == lab8CoordinateDescentControl;
            lab8CoordinateDescentControl.BringToFront();
            SetSelectedTaskButton(1);
        }

        private void ShowControlWork()
        {
            taskTitleLabel.Text = "Контрольная работа - Квадратные уравнения";
            taskDescriptionLabel.Text =
                "Решение ax² + bx + c = 0 через дискриминант, проверка по теореме Виета " +
                "и график параболы с найденными действительными корнями.";

            lab0Task1Point3Control.Visible = false;
            lab0Task2Point3Control.Visible = false;
            lab1DichotomyControl.Visible = false;
            lab2GoldenSectionControl.Visible = false;
            lab3NewtonControl.Visible = false;
            lab4SortingControl.Visible = false;
            lab5IntegrationControl.Visible = false;
            lab6LeastSquaresControl.Visible = false;
            lab7SlauControl.Visible = false;
            lab8CoordinateDescentControl.Visible = false;
            emptyLabLabel.Visible = false;
            quadraticEquationControl.Visible = true;
            quadraticEquationControl.BringToFront();
        }

        private void SetSelectedLabButton(int selectedLab)
        {
            foreach (Control control in labMenuPanel.Controls)
            {
                if (control is Button button && button.Tag is int labNumber)
                {
                    button.Font = new Font(
                        button.Font,
                        labNumber == selectedLab ? FontStyle.Bold : FontStyle.Regular);
                }
            }
        }

        private void SetSelectedTaskButton(int selectedTask)
        {
            task1Button.Font = new Font(
                task1Button.Font,
                selectedTask == 1 ? FontStyle.Bold : FontStyle.Regular);
            task2Button.Font = new Font(
                task2Button.Font,
                selectedTask == 2 ? FontStyle.Bold : FontStyle.Regular);
        }

        private void taskTitleLabel_Click(object sender, EventArgs e)
        {
        }

        private void taskMenuCaption_Click(object sender, EventArgs e)
        {
        }
    }
}
