using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows.Forms;
using PharmaWarehouse.Application.Schema;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: создание и удаление таблиц, в том числе связанных (внешний ключ) с существующими.</summary>
    public class TableBuilderTab : UserControl
    {
        private readonly ITableSchemaService schemaService;
        private readonly string databasePath;
        private ListBox lstTables = new ListBox();
        private DataGridView gridPreview = new DataGridView();
        private TextBox txtTableName = new TextBox();
        private ComboBox cbParent = new ComboBox();
        private DataGridView gridColumns = new DataGridView();

        private static readonly string[] TypeNames =
            { "Текст", "Целое число", "Дробное число", "Деньги", "Дата", "Да/Нет" };

        /// <summary>Создаёт вкладку конструктора и удаления пользовательских таблиц.</summary>
        public TableBuilderTab(ITableSchemaService schemaService, string databasePath)
        {
            if (schemaService == null) throw new ArgumentNullException("schemaService");
            if (string.IsNullOrWhiteSpace(databasePath)) throw new ArgumentException("Путь к базе данных не задан.", "databasePath");
            this.schemaService = schemaService;
            this.databasePath = databasePath;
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

        private void RefreshTables()
        {
            try
            {
                IList<string> tables = schemaService.GetTables();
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
                gridPreview.DataSource = schemaService.GetPreview(name);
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
            if (schemaService.IsCoreTable(name))
            {
                Ui.Warn("Основные таблицы системы удалять нельзя. Можно удалять только созданные в конструкторе.");
                return;
            }
            try
            {
                IList<RelatedColumnInfo> columnsToDrop = schemaService.GetRelatedColumnsToDrop(name);
                StringBuilder confirmation = new StringBuilder();
                confirmation.Append("Удалить таблицу «").Append(name).Append("» и все её данные?");
                if (columnsToDrop.Count > 0)
                {
                    confirmation.Append("\n\nТакже будут удалены ограничения и созданные для них столбцы в других таблицах:");
                    foreach (RelatedColumnInfo column in columnsToDrop)
                    {
                        confirmation.Append("\n• ").Append(column.TableName).Append('.').Append(column.ColumnName);
                        if (column.RowsWithData > 0)
                            confirmation.Append(" (значения есть в ").Append(column.RowsWithData).Append(" строках)");
                    }
                }
                if (!Ui.Confirm(confirmation.ToString())) return;
                schemaService.DropTable(name);
                RefreshTables();
                Ui.Info("Сначала удалены ограничения, затем их внешние ключи, после этого — таблица.");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось удалить таблицу (возможно, на неё ссылаются другие таблицы): " + ex.Message);
            }
        }

        private void CreateTable()
        {
            gridColumns.EndEdit();
            List<TableColumnDraft> columns = new List<TableColumnDraft>();
            foreach (DataGridViewRow row in gridColumns.Rows)
            {
                if (row.IsNewRow) continue;
                string fieldName = Convert.ToString(row.Cells["FieldName"].Value);
                string fieldType = Convert.ToString(row.Cells["FieldType"].Value);
                bool isPrimaryKey = Convert.ToBoolean(row.Cells["IsPrimaryKey"].Value ?? false);
                if (string.IsNullOrWhiteSpace(fieldName) && string.IsNullOrWhiteSpace(fieldType) && !isPrimaryKey) continue;
                columns.Add(new TableColumnDraft(fieldName, ParseColumnType(fieldType),
                    Convert.ToString(row.Cells["FieldSize"].Value), isPrimaryKey));
            }

            string parent = cbParent.SelectedIndex > 0 ? Convert.ToString(cbParent.SelectedItem) : null;
            try
            {
                TableCreationResult result = schemaService.CreateTable(
                    new TableCreationRequest(txtTableName.Text, parent, columns));
                txtTableName.Clear();
                gridColumns.Rows.Clear();
                RefreshTables();
                lstTables.SelectedItem = result.Name;
                Ui.Info("Таблица «" + result.Name + "» создана" +
                    (result.ParentTable != null ? " и связана с «" + result.ParentTable + "» через поле «" + result.ForeignKeyName + "»." : ".") +
                    "\nФайл базы данных: " + databasePath);
            }
            catch (ArgumentException ex)
            {
                Ui.Warn(ex.Message);
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось создать таблицу: " + ex.Message);
                RefreshTables();
            }
        }

        private static TableColumnType ParseColumnType(string value)
        {
            switch (value)
            {
                case "Текст": return TableColumnType.Text;
                case "Целое число": return TableColumnType.Integer;
                case "Дробное число": return TableColumnType.FloatingPoint;
                case "Деньги": return TableColumnType.Currency;
                case "Дата": return TableColumnType.Date;
                case "Да/Нет": return TableColumnType.Boolean;
                default: return TableColumnType.Unspecified;
            }
        }
    }
}
