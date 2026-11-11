using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: создание и удаление таблиц, в том числе связанных (внешний ключ) с существующими.</summary>
    public class TableBuilderTab : UserControl
    {
        private static readonly Regex IdentRegex = new Regex(@"^[A-Za-zА-Яа-яЁё_][A-Za-zА-Яа-яЁё0-9_]{0,40}$");

        private ListBox lstTables = new ListBox();
        private DataGridView gridPreview = new DataGridView();
        private TextBox txtTableName = new TextBox();
        private ComboBox cbParent = new ComboBox();
        private DataGridView gridColumns = new DataGridView();

        private static readonly string[] TypeNames =
            { "Текст", "Целое число", "Дробное число", "Деньги", "Дата", "Да/Нет" };

        public TableBuilderTab()
        {
            Dock = DockStyle.Fill;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Controls.Add(root);
            root.Controls.Add(BuildLeft(), 0, 0);
            root.Controls.Add(BuildRight(), 1, 0);

            RefreshTables();
        }

        // ---- левая часть: список таблиц и предпросмотр ----
        private Control BuildLeft()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.RowCount = 4;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 65));

            t.Controls.Add(Ui.Lbl("Таблицы базы данных:"), 0, 0);
            lstTables.Dock = DockStyle.Fill;
            lstTables.SelectedIndexChanged += delegate { ShowPreview(); };
            t.Controls.Add(lstTables, 0, 1);

            FlowLayoutPanel b = new FlowLayoutPanel();
            b.Dock = DockStyle.Fill;
            b.AutoSize = true;
            b.Controls.Add(Ui.Btn("Удалить таблицу", delegate { DropSelected(); }));
            b.Controls.Add(Ui.Btn("Обновить список", delegate { RefreshTables(); }));
            t.Controls.Add(b, 0, 2);

            Ui.StyleGrid(gridPreview);
            t.Controls.Add(gridPreview, 0, 3);
            return t;
        }

        // ---- правая часть: конструктор ----
        private Control BuildRight()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.RowCount = 6;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            t.Controls.Add(Ui.Lbl("Конструктор новой таблицы"), 0, 0);

            TableLayoutPanel f = Ui.FieldPanel();
            txtTableName.MaxLength = 41;
            cbParent.DropDownStyle = ComboBoxStyle.DropDownList;
            Ui.AddField(f, "Имя таблицы", txtTableName);
            Ui.AddField(f, "Связать с таблицей", cbParent);
            t.Controls.Add(f, 0, 1);

            Label hint = new Label();
            hint.AutoSize = true;
            hint.Margin = new Padding(8, 0, 8, 4);
            hint.MaximumSize = new System.Drawing.Size(520, 0);
            hint.Text = "Ключевое поле (счётчик) добавляется автоматически. При выборе родительской таблицы " +
                        "создаётся поле-ссылка на её первичный ключ и связь (внешний ключ).";
            t.Controls.Add(hint, 0, 2);
            t.Controls.Add(Ui.Lbl("Поля таблицы (имя, тип, размер для текста):"), 0, 3);

            gridColumns.Dock = DockStyle.Fill;
            gridColumns.AllowUserToAddRows = true;
            gridColumns.AllowUserToDeleteRows = true;
            gridColumns.RowHeadersVisible = false;
            gridColumns.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridColumns.BackgroundColor = System.Drawing.SystemColors.Window;
            DataGridViewTextBoxColumn cName = new DataGridViewTextBoxColumn();
            cName.HeaderText = "Имя поля";
            cName.Name = "FieldName";
            DataGridViewComboBoxColumn cType = new DataGridViewComboBoxColumn();
            cType.HeaderText = "Тип";
            cType.Name = "FieldType";
            cType.Items.AddRange(TypeNames);
            DataGridViewTextBoxColumn cSize = new DataGridViewTextBoxColumn();
            cSize.HeaderText = "Размер (текст)";
            cSize.Name = "FieldSize";
            gridColumns.Columns.AddRange(new DataGridViewColumn[] { cName, cType, cSize });
            t.Controls.Add(gridColumns, 0, 4);

            FlowLayoutPanel b = new FlowLayoutPanel();
            b.Dock = DockStyle.Fill;
            b.AutoSize = true;
            b.Controls.Add(Ui.Btn("Создать таблицу", delegate { CreateTable(); }));
            t.Controls.Add(b, 0, 5);
            return t;
        }

        // ---- работа со списком ----
        private void RefreshTables()
        {
            try
            {
                List<string> tables = Db.GetTables();
                string selected = lstTables.SelectedItem as string;
                lstTables.DataSource = null;
                lstTables.DataSource = tables;
                if (selected != null && tables.Contains(selected)) lstTables.SelectedItem = selected;

                List<string> parents = new List<string>();
                parents.Add("(без связи)");
                parents.AddRange(tables);
                cbParent.DataSource = parents;
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось получить список таблиц: " + ex.Message);
            }
        }

        private void ShowPreview()
        {
            string name = lstTables.SelectedItem as string;
            if (name == null) { gridPreview.DataSource = null; return; }
            try
            {
                // имя взято из списка таблиц самой БД, дополнительно экранируется скобками
                gridPreview.DataSource = Db.Query("SELECT * FROM " + Db.Q(name));
            }
            catch (Exception ex)
            {
                gridPreview.DataSource = null;
                Ui.Error("Не удалось открыть таблицу: " + ex.Message);
            }
        }

        private void DropSelected()
        {
            string name = lstTables.SelectedItem as string;
            if (name == null) { Ui.Warn("Выберите таблицу."); return; }
            if (Array.Exists(Db.CoreTables, delegate (string s) { return string.Equals(s, name, StringComparison.OrdinalIgnoreCase); }))
            {
                Ui.Warn("Основные таблицы системы удалять нельзя. Можно удалять только созданные в конструкторе.");
                return;
            }
            if (!Ui.Confirm("Удалить таблицу «" + name + "» вместе со всеми данными?")) return;
            try
            {
                Db.Exec("DROP TABLE " + Db.Q(name));
                RefreshTables();
                Ui.Info("Таблица удалена.");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось удалить таблицу (возможно, на неё ссылаются другие таблицы): " + ex.Message);
            }
        }

        // ---- создание таблицы ----
        private void CreateTable()
        {
            string name = txtTableName.Text.Trim();
            if (!IdentRegex.IsMatch(name))
            {
                Ui.Warn("Имя таблицы: до 41 символа, буквы, цифры и «_», начинается с буквы.");
                return;
            }
            if (Db.GetTables().Exists(delegate (string s) { return string.Equals(s, name, StringComparison.OrdinalIgnoreCase); }))
            {
                Ui.Warn("Таблица с таким именем уже существует.");
                return;
            }

            string pkName = name + "ID";
            List<string> used = new List<string>();
            used.Add(pkName.ToLowerInvariant());
            StringBuilder cols = new StringBuilder();
            cols.Append(Db.Q(pkName) + " COUNTER PRIMARY KEY");

            // поле-ссылка на родительскую таблицу
            string parent = cbParent.SelectedIndex > 0 ? Convert.ToString(cbParent.SelectedItem) : null;
            string parentPk = null;
            if (parent != null)
            {
                parentPk = Db.GetPrimaryKey(parent);
                if (parentPk == null)
                {
                    Ui.Warn("У таблицы «" + parent + "» нет первичного ключа, связь создать нельзя.");
                    return;
                }
                if (used.Contains(parentPk.ToLowerInvariant()))
                {
                    Ui.Warn("Имя поля-ссылки совпадает с ключом новой таблицы. Выберите другое имя таблицы.");
                    return;
                }
                used.Add(parentPk.ToLowerInvariant());
                cols.Append(", " + Db.Q(parentPk) + " LONG");
            }

            foreach (DataGridViewRow r in gridColumns.Rows)
            {
                if (r.IsNewRow) continue;
                string fname = Convert.ToString(r.Cells["FieldName"].Value);
                fname = fname == null ? "" : fname.Trim();
                string ftype = Convert.ToString(r.Cells["FieldType"].Value);
                if (fname.Length == 0 && ftype.Length == 0) continue;

                if (!IdentRegex.IsMatch(fname))
                {
                    Ui.Warn("Недопустимое имя поля: «" + fname + "». Используйте буквы, цифры и «_».");
                    return;
                }
                if (used.Contains(fname.ToLowerInvariant()))
                {
                    Ui.Warn("Имя поля повторяется: «" + fname + "».");
                    return;
                }
                string sqlType = SqlType(ftype, Convert.ToString(r.Cells["FieldSize"].Value), fname);
                if (sqlType == null) return;
                used.Add(fname.ToLowerInvariant());
                cols.Append(", " + Db.Q(fname) + " " + sqlType);
            }

            try
            {
                Db.Exec("CREATE TABLE " + Db.Q(name) + " (" + cols + ")");
                if (parent != null)
                {
                    Db.Exec("ALTER TABLE " + Db.Q(name) + " ADD CONSTRAINT " + Db.Q("fk_" + name + "_" + parent) +
                            " FOREIGN KEY (" + Db.Q(parentPk) + ") REFERENCES " + Db.Q(parent) + " (" + Db.Q(parentPk) + ")");
                }
                txtTableName.Clear();
                gridColumns.Rows.Clear();
                RefreshTables();
                lstTables.SelectedItem = name;
                Ui.Info("Таблица «" + name + "» создана" + (parent != null ? " и связана с «" + parent + "»." : "."));
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось создать таблицу: " + ex.Message);
                RefreshTables();
            }
        }

        private static string SqlType(string type, string sizeText, string fieldName)
        {
            switch (type)
            {
                case "Текст":
                    int size = 50;
                    if (!string.IsNullOrWhiteSpace(sizeText) && (!int.TryParse(sizeText.Trim(), out size) || size < 1 || size > 255))
                    {
                        Ui.Warn("Размер текстового поля «" + fieldName + "» должен быть от 1 до 255.");
                        return null;
                    }
                    return "TEXT(" + size + ")";
                case "Целое число": return "LONG";
                case "Дробное число": return "DOUBLE";
                case "Деньги": return "CURRENCY";
                case "Дата": return "DATETIME";
                case "Да/Нет": return "YESNO";
                default:
                    Ui.Warn("Выберите тип для поля «" + fieldName + "».");
                    return null;
            }
        }
    }
}
