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
            Ui.AddField(f, "Имя главной таблицы", txtTableName);
            Ui.AddField(f, "Подчинённая таблица", cbParent);
            t.Controls.Add(f, 0, 1);

            Label hint = new Label();
            hint.AutoSize = true;
            hint.Margin = new Padding(8, 0, 8, 4);
            hint.MaximumSize = new System.Drawing.Size(520, 0);
            hint.Text = "Отметьте ключевой столбец; если не отмечать — добавится автоматический ID. При выборе существующей " +
                        "таблицы новая таблица станет главной, а в выбранную таблицу добавится внешний ключ на неё.";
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
            DataGridViewCheckBoxColumn cPrimaryKey = new DataGridViewCheckBoxColumn();
            cPrimaryKey.HeaderText = "Первичный ключ";
            cPrimaryKey.Name = "IsPrimaryKey";
            gridColumns.Columns.AddRange(new DataGridViewColumn[] { cName, cType, cSize, cPrimaryKey });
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
            try
            {
                List<RelationColumnInfo> columnsToDrop = Db.GetRelationColumnsToDrop(name);
                StringBuilder confirmation = new StringBuilder();
                confirmation.Append("Удалить таблицу «").Append(name).Append("» и все её данные?");
                if (columnsToDrop.Count > 0)
                {
                    confirmation.Append("\n\nТакже будут удалены связи и созданные для них столбцы в других таблицах:");
                    foreach (RelationColumnInfo column in columnsToDrop)
                    {
                        confirmation.Append("\n• ").Append(column.TableName).Append('.').Append(column.ColumnName);
                        if (column.RowsWithData > 0)
                            confirmation.Append(" (значения есть в ").Append(column.RowsWithData).Append(" строках)");
                    }
                }
                if (!Ui.Confirm(confirmation.ToString())) return;

                Db.DropTableAndRelations(name);
                RefreshTables();
                Ui.Info("Сначала удалены связи, затем их внешние ключи, после этого — таблица.");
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

            gridColumns.EndEdit();
            string parent = cbParent.SelectedIndex > 0 ? Convert.ToString(cbParent.SelectedItem) : null;
            string pkName = null;
            string pkSqlType = null;
            int selectedPrimaryKeys = 0;
            foreach (DataGridViewRow row in gridColumns.Rows)
            {
                if (row.IsNewRow || !Convert.ToBoolean(row.Cells["IsPrimaryKey"].Value ?? false)) continue;
                selectedPrimaryKeys++;
                pkName = Convert.ToString(row.Cells["FieldName"].Value);
                string fieldType = Convert.ToString(row.Cells["FieldType"].Value);
                pkSqlType = SqlType(fieldType, Convert.ToString(row.Cells["FieldSize"].Value), pkName);
                if (pkSqlType == null) return;
                if (pkSqlType == "DOUBLE" || pkSqlType == "YESNO")
                {
                    Ui.Warn("Для первичного ключа выберите текст, целое число, деньги или дату.");
                    return;
                }
            }
            if (selectedPrimaryKeys > 1)
            {
                Ui.Warn("Выберите только один первичный ключ.");
                return;
            }

            bool useGeneratedKey = selectedPrimaryKeys == 0;
            if (useGeneratedKey)
            {
                pkName = name + "ID";
                pkSqlType = "COUNTER";
            }

            List<string> used = new List<string>();
            List<string> definitions = new List<string>();
            if (useGeneratedKey)
            {
                used.Add(pkName.ToLowerInvariant());
                definitions.Add(Db.Q(pkName) + " COUNTER PRIMARY KEY");
            }

            foreach (DataGridViewRow row in gridColumns.Rows)
            {
                if (row.IsNewRow) continue;
                string fieldName = Convert.ToString(row.Cells["FieldName"].Value);
                fieldName = fieldName == null ? "" : fieldName.Trim();
                string fieldType = Convert.ToString(row.Cells["FieldType"].Value);
                bool isPrimaryKey = Convert.ToBoolean(row.Cells["IsPrimaryKey"].Value ?? false);
                if (fieldName.Length == 0 && fieldType.Length == 0) continue;

                if (!IdentRegex.IsMatch(fieldName))
                {
                    Ui.Warn("Недопустимое имя поля: «" + fieldName + "». Используйте буквы, цифры и «_».");
                    return;
                }
                if (used.Contains(fieldName.ToLowerInvariant()))
                {
                    Ui.Warn("Имя поля повторяется: «" + fieldName + "».");
                    return;
                }
                string sqlType = SqlType(fieldType, Convert.ToString(row.Cells["FieldSize"].Value), fieldName);
                if (sqlType == null) return;
                used.Add(fieldName.ToLowerInvariant());
                definitions.Add(Db.Q(fieldName) + " " + sqlType + (isPrimaryKey ? " PRIMARY KEY" : ""));
            }

            string foreignKeyName = null;
            string foreignKeyType = pkSqlType == "COUNTER" ? "LONG" : pkSqlType;
            if (parent != null)
            {
                List<string> parentColumns = Db.GetColumnNames(parent);
                foreignKeyName = UniqueFieldName(name + "ID", parentColumns);
            }

            bool tableCreated = false;
            bool foreignColumnAdded = false;
            try
            {
                Db.Exec("CREATE TABLE " + Db.Q(name) + " (" + string.Join(", ", definitions.ToArray()) + ")");
                tableCreated = true;
                if (parent != null)
                {
                    Db.Exec("ALTER TABLE " + Db.Q(parent) + " ADD COLUMN " + Db.Q(foreignKeyName) + " " + foreignKeyType);
                    foreignColumnAdded = true;
                    Db.CreateAccessRelation(name, parent, pkName, foreignKeyName);
                }

                txtTableName.Clear();
                gridColumns.Rows.Clear();
                RefreshTables();
                lstTables.SelectedItem = name;
                Ui.Info("Таблица «" + name + "» создана" + (parent != null ? " и связана с «" + parent + "» через поле «" + foreignKeyName + "»." : ".") +
                    "\nФайл базы данных: " + Db.DbPath);
            }
            catch (Exception ex)
            {
                string message = "Не удалось создать таблицу: " + ex.Message;
                try
                {
                    if (tableCreated) Db.DropTableAndRelations(name);
                    if (foreignColumnAdded)
                        Db.Exec("ALTER TABLE " + Db.Q(parent) + " DROP COLUMN " + Db.Q(foreignKeyName));
                }
                catch (Exception cleanupError)
                {
                    message += "\nТакже не удалось полностью отменить изменения схемы: " + cleanupError.Message;
                }
                Ui.Error(message);
                RefreshTables();
            }
        }

        private static string UniqueFieldName(string candidate, List<string> existingColumns)
        {
            string result = candidate;
            int suffix = 2;
            while (existingColumns.Exists(delegate (string column)
                { return string.Equals(column, result, StringComparison.OrdinalIgnoreCase); }))
                result = candidate + "_" + suffix++;
            return result;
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
