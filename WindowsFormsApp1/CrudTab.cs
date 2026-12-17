using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Базовая вкладка администратора: таблица записей + панель редактирования
    /// с кнопками «Добавить», «Сохранить», «Удалить», «Очистить».</summary>
    public abstract class CrudTab : UserControl
    {
        protected DataGridView grid = new DataGridView();
        protected TableLayoutPanel fields = Ui.FieldPanel();
        protected int currentId;
        private Dictionary<string, object> selectedValues;

        /// <summary>Имя столбца первичного ключа редактируемой таблицы.</summary>
        protected abstract string IdColumn { get; }

        /// <summary>Загружает данные для таблицы интерфейса.</summary>
        protected abstract DataTable LoadTable();

        /// <summary>Настраивает заголовки и отображение столбцов после загрузки данных.</summary>
        protected abstract void ConfigureGrid();

        /// <summary>Заполняет поля ввода значениями выбранной записи.</summary>
        protected abstract void FillFields(DataRow row);

        /// <summary>Очищает поля ввода.</summary>
        protected abstract void ClearFields();

        /// <summary>Возвращает текст ошибки или null, если данные корректны.</summary>
        protected abstract string ValidateFields();
        /// <summary>Добавляет запись из текущих значений полей.</summary>
        protected abstract void InsertRecord();

        /// <summary>Обновляет указанную запись значениями полей.</summary>
        protected abstract void UpdateRecord(int id);

        /// <summary>Удаляет указанную запись.</summary>
        protected abstract void DeleteRecord(int id);

        /// <summary>Вызывается в конструкторе наследника после создания полей ввода.</summary>
        protected void BuildLayout()
        {
            Dock = DockStyle.Fill;
            Ui.StyleGrid(grid);
            grid.SelectionChanged += Grid_SelectionChanged;

            Panel right = new Panel();
            right.Dock = DockStyle.Right;
            right.Width = 340;
            right.Padding = new Padding(4);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            buttons.Controls.Add(Ui.Btn("Добавить", delegate { Run(Add); }));
            buttons.Controls.Add(Ui.Btn("Сохранить изменения", delegate { Run(Save); }));
            buttons.Controls.Add(Ui.Btn("Удалить", delegate { Run(Remove); }));
            buttons.Controls.Add(Ui.Btn("Очистить поля", delegate { currentId = 0; selectedValues = null; ClearFields(); }));

            // порядок добавления важен для Dock: сначала нижний элемент, затем верхний
            right.Controls.Add(buttons);
            right.Controls.Add(fields);

            Controls.Add(grid);
            Controls.Add(right);
        }

        /// <summary>Перезагружает таблицу и сбрасывает выбор прежней записи.</summary>
        public virtual void RefreshData()
        {
            currentId = 0;
            selectedValues = null;
            ClearFields();

            DataTable table = LoadTable();
            grid.DataSource = table;
            ConfigureGrid();
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null) return;
            DataRow row = ((DataRowView)grid.CurrentRow.DataBoundItem).Row;
            currentId = Convert.ToInt32(row[IdColumn]);
            selectedValues = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (DataColumn column in row.Table.Columns)
                selectedValues[column.ColumnName] = row[column] is DBNull ? DBNull.Value : row[column];
            FillFields(row);
        }

        /// <summary>Обновляет изменённые столбцы, если их исходные значения ещё не менялись.</summary>
        protected void UpdateChangedFields(string tableName, int id, params KeyValuePair<string, object>[] fields)
        {
            if (selectedValues == null)
                throw new InvalidOperationException("Не удалось определить исходные значения записи. Выберите запись повторно.");

            List<string> assignments = new List<string>();
            List<string> originalConditions = new List<string>();
            List<object> parameters = new List<object>();
            List<object> originalParameters = new List<object>();
            foreach (KeyValuePair<string, object> field in fields)
            {
                object original;
                if (!selectedValues.TryGetValue(field.Key, out original))
                    throw new InvalidOperationException("Поле «" + field.Key + "» отсутствует в исходной записи.");

                object updated = field.Value == null ? DBNull.Value : field.Value;
                bool originalNull = original == null || original is DBNull;
                bool updatedNull = updated == null || updated is DBNull;
                if (originalNull && updatedNull) continue;
                if (!originalNull && !updatedNull && object.Equals(original, updated)) continue;

                assignments.Add(Db.Q(field.Key) + " = ?");
                parameters.Add(updated);
                if (originalNull)
                    originalConditions.Add(Db.Q(field.Key) + " IS NULL");
                else
                {
                    originalConditions.Add(Db.Q(field.Key) + " = ?");
                    originalParameters.Add(original);
                }
            }

            if (assignments.Count == 0) return;
            parameters.Add(id);
            parameters.AddRange(originalParameters);
            string where = Db.Q(IdColumn) + " = ?";
            if (originalConditions.Count > 0)
                where += " AND " + string.Join(" AND ", originalConditions.ToArray());
            int affected = Db.Exec("UPDATE " + Db.Q(tableName) + " SET " + string.Join(", ", assignments.ToArray()) +
                " WHERE " + where, parameters.ToArray());
            if (affected != 1)
                throw new InvalidOperationException("Запись не обновлена. Возможно, она была удалена или изменена другим пользователем.");
        }

        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (OleDbException ex)
            {
                Ui.Error("Ошибка базы данных: " + ex.Message);
            }
            catch (Exception ex)
            {
                Ui.Error(ex.Message);
            }
        }

        private void Add()
        {
            string err = ValidateFields();
            if (err != null) { Ui.Warn(err); return; }
            InsertRecord();
            RefreshData();
            Ui.Info("Запись добавлена.");
        }

        private void Save()
        {
            if (currentId == 0) { Ui.Warn("Выберите запись в таблице."); return; }
            string err = ValidateFields();
            if (err != null) { Ui.Warn(err); return; }
            int keep = currentId;
            UpdateRecord(keep);
            RefreshData();
            SelectById(keep);
            Ui.Info("Изменения сохранены.");
        }

        private void Remove()
        {
            if (currentId == 0) { Ui.Warn("Выберите запись в таблице."); return; }
            if (!Ui.Confirm("Удалить выбранную запись?")) return;
            try
            {
                DeleteRecord(currentId);
            }
            catch (OleDbException ex)
            {
                Ui.Error("Не удалось удалить запись. Возможно, на неё ссылаются записи в других таблицах.\n\n" + ex.Message);
                return;
            }
            currentId = 0;
            RefreshData();
        }

        private int FirstVisibleColumn()
        {
            foreach (DataGridViewColumn c in grid.Columns)
                if (c.Visible) return c.Index;
            return 0;
        }

        private void SelectById(int id)
        {
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.DataBoundItem == null) continue;
                if (Convert.ToInt32(((DataRowView)r.DataBoundItem).Row[IdColumn]) == id)
                {
                    grid.CurrentCell = r.Cells[FirstVisibleColumn()];
                    return;
                }
            }
        }
    }
}
