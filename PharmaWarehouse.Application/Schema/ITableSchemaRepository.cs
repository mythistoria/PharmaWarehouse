using System.Collections.Generic;
using System.Data;

namespace PharmaWarehouse.Application.Schema
{
    /// <summary>Порт для просмотра и изменения пользовательских таблиц.</summary>
    public interface ITableSchemaRepository
    {
        IList<string> GetTables();
        DataTable ReadTable(string tableName);
        IList<string> GetColumnNames(string tableName);
        bool IsCoreTable(string tableName);
        IList<RelatedColumnInfo> GetRelatedColumnsToDrop(string tableName);
        void DropTableAndRelations(string tableName);
        void CreateTable(TableSchemaDefinition definition);
    }
}
