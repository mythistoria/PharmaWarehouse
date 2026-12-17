using System.Collections.Generic;
using System.Data;

namespace PharmaWarehouse.Application.Schema
{
    /// <summary>Сценарии конструктора таблиц.</summary>
    public interface ITableSchemaService
    {
        IList<string> GetTables();
        DataTable GetPreview(string tableName);
        bool IsCoreTable(string tableName);
        IList<RelatedColumnInfo> GetRelatedColumnsToDrop(string tableName);
        void DropTable(string tableName);
        TableCreationResult CreateTable(TableCreationRequest request);
    }
}
