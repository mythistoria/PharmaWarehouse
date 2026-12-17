using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PharmaWarehouse.Application.Schema
{
    /// <summary>Проверяет команды конструктора и делегирует работу со схемой репозиторию.</summary>
    public sealed class TableSchemaService : ITableSchemaService
    {
        private static readonly Regex IdentifierPattern =
            new Regex("^[A-Za-zА-Яа-яЁё_][A-Za-zА-Яа-яЁё0-9_]{0,40}$", RegexOptions.Compiled);
        private readonly ITableSchemaRepository repository;

        public TableSchemaService(ITableSchemaRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public IList<string> GetTables()
        {
            return repository.GetTables();
        }

        public System.Data.DataTable GetPreview(string tableName)
        {
            string name = RequireExistingTable(tableName);
            return repository.ReadTable(name);
        }

        public bool IsCoreTable(string tableName)
        {
            return repository.IsCoreTable(tableName);
        }

        public IList<RelatedColumnInfo> GetRelatedColumnsToDrop(string tableName)
        {
            string name = RequireExistingTable(tableName);
            if (repository.IsCoreTable(name))
                throw new InvalidOperationException("Основные таблицы системы удалять нельзя.");
            return repository.GetRelatedColumnsToDrop(name);
        }

        public void DropTable(string tableName)
        {
            string name = RequireExistingTable(tableName);
            if (repository.IsCoreTable(name))
                throw new InvalidOperationException("Основные таблицы системы удалять нельзя.");
            repository.DropTableAndRelations(name);
        }

        public TableCreationResult CreateTable(TableCreationRequest request)
        {
            if (request == null) throw new ArgumentNullException("request");
            string tableName = NormalizeIdentifier(request.Name, "имя таблицы",
                "Имя таблицы: до 41 символа, буквы, цифры и «_», начинается с буквы.");
            IList<string> existingTables = repository.GetTables();
            if (ContainsName(existingTables, tableName))
                throw new ArgumentException("Таблица с таким именем уже существует.", "request.Name");

            string parent = NormalizeOptional(request.ParentTable);
            if (parent != null && !ContainsName(existingTables, parent))
                throw new ArgumentException("Выбранная подчинённая таблица больше не существует.", "request.ParentTable");

            IList<TableColumnDraft> drafts = request.Columns ?? new List<TableColumnDraft>();
            int selectedPrimaryKeys = 0;
            foreach (TableColumnDraft draft in drafts)
                if (draft != null && draft.IsPrimaryKey) selectedPrimaryKeys++;
            if (selectedPrimaryKeys > 1)
                throw new ArgumentException("Выберите только один первичный ключ.", "request.Columns");

            bool generatedKey = selectedPrimaryKeys == 0;
            string primaryKeyName = generatedKey ? tableName + "ID" : null;
            TableColumnType primaryKeyType = generatedKey ? TableColumnType.AutoNumber : TableColumnType.Unspecified;
            int primaryKeyTextLength = 0;
            List<TableColumnDefinition> columns = new List<TableColumnDefinition>();
            List<string> usedNames = new List<string>();
            if (generatedKey) usedNames.Add(primaryKeyName);

            foreach (TableColumnDraft draft in drafts)
            {
                if (draft == null) throw new ArgumentException("Параметры поля заданы неверно.", "request.Columns");
                string fieldName = draft.Name == null ? string.Empty : draft.Name.Trim();
                if (fieldName.Length == 0 && draft.Type == TableColumnType.Unspecified && !draft.IsPrimaryKey)
                    continue;
                fieldName = NormalizeIdentifier(fieldName, "имя поля",
                    "Недопустимое имя поля: «" + fieldName + "». Используйте буквы, цифры и «_».");
                if (ContainsName(usedNames, fieldName))
                    throw new ArgumentException("Имя поля повторяется: «" + fieldName + "».", "request.Columns");

                int textLength = 0;
                if (draft.Type == TableColumnType.Text)
                {
                    textLength = 50;
                    if (!string.IsNullOrWhiteSpace(draft.TextSize) &&
                        (!int.TryParse(draft.TextSize.Trim(), out textLength) || textLength < 1 || textLength > 255))
                        throw new ArgumentException("Размер текстового поля «" + fieldName + "» должен быть от 1 до 255.", "request.Columns");
                }
                else if (draft.Type < TableColumnType.Integer || draft.Type > TableColumnType.Boolean)
                    throw new ArgumentException("Выберите тип для поля «" + fieldName + "».", "request.Columns");

                if (draft.IsPrimaryKey)
                {
                    if (draft.Type == TableColumnType.FloatingPoint || draft.Type == TableColumnType.Boolean)
                        throw new ArgumentException("Для первичного ключа выберите текст, целое число, деньги или дату.", "request.Columns");
                    primaryKeyName = fieldName;
                    primaryKeyType = draft.Type;
                    primaryKeyTextLength = textLength;
                }
                usedNames.Add(fieldName);
                columns.Add(new TableColumnDefinition(fieldName, draft.Type, textLength, draft.IsPrimaryKey));
            }

            string foreignKeyName = null;
            if (parent != null)
            {
                IList<string> parentColumns = repository.GetColumnNames(parent);
                foreignKeyName = GetUniqueName(tableName + "ID", parentColumns);
            }

            TableSchemaDefinition definition = new TableSchemaDefinition(tableName, columns, generatedKey,
                primaryKeyName, primaryKeyType, primaryKeyTextLength, parent, foreignKeyName);
            repository.CreateTable(definition);
            return new TableCreationResult(tableName, parent, foreignKeyName);
        }

        private string RequireExistingTable(string value)
        {
            string name = NormalizeOptional(value);
            if (name == null || !ContainsName(repository.GetTables(), name))
                throw new ArgumentException("Таблица не найдена.", "tableName");
            return name;
        }

        private static string NormalizeIdentifier(string value, string label, string errorMessage)
        {
            string name = value == null ? string.Empty : value.Trim();
            if (!IdentifierPattern.IsMatch(name))
                throw new ArgumentException(errorMessage, label);
            return name;
        }

        private static string NormalizeOptional(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool ContainsName(IList<string> names, string name)
        {
            foreach (string candidate in names)
                if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string GetUniqueName(string candidate, IList<string> existingNames)
        {
            string result = candidate;
            int suffix = 2;
            while (ContainsName(existingNames, result)) result = candidate + "_" + suffix++;
            return result;
        }
    }
}
