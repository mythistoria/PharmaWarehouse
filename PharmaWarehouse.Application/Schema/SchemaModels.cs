using System.Collections.Generic;

namespace PharmaWarehouse.Application.Schema
{
    public enum TableColumnType
    {
        Unspecified,
        Text,
        Integer,
        FloatingPoint,
        Currency,
        Date,
        Boolean,
        AutoNumber
    }

    public sealed class TableColumnDraft
    {
        public string Name { get; private set; }
        public TableColumnType Type { get; private set; }
        public string TextSize { get; private set; }
        public bool IsPrimaryKey { get; private set; }

        public TableColumnDraft(string name, TableColumnType type, string textSize, bool isPrimaryKey)
        {
            Name = name;
            Type = type;
            TextSize = textSize;
            IsPrimaryKey = isPrimaryKey;
        }
    }

    public sealed class TableCreationRequest
    {
        public string Name { get; private set; }
        public string ParentTable { get; private set; }
        public IList<TableColumnDraft> Columns { get; private set; }

        public TableCreationRequest(string name, string parentTable, IList<TableColumnDraft> columns)
        {
            Name = name;
            ParentTable = parentTable;
            Columns = columns;
        }
    }

    public sealed class TableColumnDefinition
    {
        public string Name { get; private set; }
        public TableColumnType Type { get; private set; }
        public int TextLength { get; private set; }
        public bool IsPrimaryKey { get; private set; }

        public TableColumnDefinition(string name, TableColumnType type, int textLength, bool isPrimaryKey)
        {
            Name = name;
            Type = type;
            TextLength = textLength;
            IsPrimaryKey = isPrimaryKey;
        }
    }

    public sealed class TableSchemaDefinition
    {
        public string Name { get; private set; }
        public IList<TableColumnDefinition> Columns { get; private set; }
        public bool UsesGeneratedPrimaryKey { get; private set; }
        public string PrimaryKeyName { get; private set; }
        public TableColumnType PrimaryKeyType { get; private set; }
        public int PrimaryKeyTextLength { get; private set; }
        public string ParentTable { get; private set; }
        public string ForeignKeyName { get; private set; }

        public TableSchemaDefinition(string name, IList<TableColumnDefinition> columns,
            bool usesGeneratedPrimaryKey, string primaryKeyName, TableColumnType primaryKeyType,
            int primaryKeyTextLength, string parentTable, string foreignKeyName)
        {
            Name = name;
            Columns = columns;
            UsesGeneratedPrimaryKey = usesGeneratedPrimaryKey;
            PrimaryKeyName = primaryKeyName;
            PrimaryKeyType = primaryKeyType;
            PrimaryKeyTextLength = primaryKeyTextLength;
            ParentTable = parentTable;
            ForeignKeyName = foreignKeyName;
        }
    }

    public sealed class TableCreationResult
    {
        public string Name { get; private set; }
        public string ParentTable { get; private set; }
        public string ForeignKeyName { get; private set; }

        public TableCreationResult(string name, string parentTable, string foreignKeyName)
        {
            Name = name;
            ParentTable = parentTable;
            ForeignKeyName = foreignKeyName;
        }
    }

    public sealed class RelatedColumnInfo
    {
        public string TableName { get; private set; }
        public string ColumnName { get; private set; }
        public int RowsWithData { get; private set; }

        public RelatedColumnInfo(string tableName, string columnName, int rowsWithData)
        {
            TableName = tableName;
            ColumnName = columnName;
            RowsWithData = rowsWithData;
        }
    }
}
