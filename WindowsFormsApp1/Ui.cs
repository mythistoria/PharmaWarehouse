using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Вспомогательные методы оформления интерфейса.</summary>
    public static class Ui
    {
        /// <summary>Базовый шрифт интерфейса.</summary>
        public static readonly Font DefaultFont = new Font("Segoe UI", 9.5f);

        /// <summary>Применяет стандартное оформление таблицы данных.</summary>
        public static void StyleGrid(DataGridView g)
        {
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = SystemColors.Window;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.ColumnHeadersDefaultCellStyle.Font = new Font(DefaultFont, FontStyle.Bold);
            g.EnableHeadersVisualStyles = true;
        }

        /// <summary>Задаёт отображаемый заголовок столбца, если он присутствует в таблице.</summary>
        public static void Header(DataGridView g, string column, string text)
        {
            if (g.Columns.Contains(column)) g.Columns[column].HeaderText = text;
        }

        /// <summary>Скрывает столбец, если он присутствует в таблице.</summary>
        public static void Hide(DataGridView g, string column)
        {
            if (g.Columns.Contains(column)) g.Columns[column].Visible = false;
        }

        /// <summary>Задаёт формат отображения значений столбца.</summary>
        public static void Format(DataGridView g, string column, string format)
        {
            if (g.Columns.Contains(column)) g.Columns[column].DefaultCellStyle.Format = format;
        }

        /// <summary>Создаёт автоматически подстраивающуюся кнопку и подписывает её на обработчик.</summary>
        public static Button Btn(string text, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(8, 2, 8, 2);
            b.Margin = new Padding(4);
            if (onClick != null) b.Click += onClick;
            return b;
        }

        /// <summary>Создаёт метку с заданным текстом.</summary>
        public static Label Lbl(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Margin = new Padding(8, 8, 2, 0);
            return l;
        }

        /// <summary>Создаёт панель для размещения подписей и полей ввода.</summary>
        public static TableLayoutPanel FieldPanel()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Top;
            t.AutoSize = true;
            t.ColumnCount = 2;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.Padding = new Padding(6);
            return t;
        }

        /// <summary>Добавляет подписанное поле ввода в следующую строку панели.</summary>
        public static void AddField(TableLayoutPanel t, string label, Control c)
        {
            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(3, 8, 8, 3);
            c.Dock = DockStyle.Fill;
            c.Margin = new Padding(3, 4, 3, 4);
            int row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(l, 0, row);
            t.Controls.Add(c, 1, row);
        }

        /// <summary>Возвращает null для пустой строки, иначе её значение без внешних пробелов.</summary>
        public static object NullIfEmpty(string s)
        {
            if (s == null) return null;
            s = s.Trim();
            return s.Length == 0 ? null : s;
        }

        /// <summary>Показывает информационное сообщение.</summary>
        public static void Info(string text)
        {
            MessageBox.Show(text, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Показывает предупреждение.</summary>
        public static void Warn(string text)
        {
            MessageBox.Show(text, "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>Показывает сообщение об ошибке.</summary>
        public static void Error(string text)
        {
            MessageBox.Show(text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>Запрашивает подтверждение пользователя и возвращает его выбор.</summary>
        public static bool Confirm(string text)
        {
            return MessageBox.Show(text, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
