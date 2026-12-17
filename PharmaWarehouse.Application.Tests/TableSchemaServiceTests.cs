using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Schema;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class TableSchemaServiceTests
    {
        [TestMethod]
        public void CreateTable_GeneratesKeyAndAvoidsExistingParentColumnNames()
        {
            CapturingSchemaRepository repository = new CapturingSchemaRepository();
            repository.Tables.Add("Parent");
            repository.ParentColumns.Add("OrdersID");
            repository.ParentColumns.Add("OrdersID_2");
            TableSchemaService service = new TableSchemaService(repository);
            List<TableColumnDraft> columns = new List<TableColumnDraft>
            {
                new TableColumnDraft("Title", TableColumnType.Text, "40", false)
            };

            TableCreationResult result = service.CreateTable(new TableCreationRequest(" Orders ", "Parent", columns));

            Assert.AreEqual("Orders", result.Name);
            Assert.AreEqual("OrdersID_3", result.ForeignKeyName);
            Assert.IsTrue(repository.CreatedDefinition.UsesGeneratedPrimaryKey);
            Assert.AreEqual("OrdersID", repository.CreatedDefinition.PrimaryKeyName);
            Assert.AreEqual(40, repository.CreatedDefinition.Columns[0].TextLength);
        }

        [TestMethod]
        public void CreateTable_PreservesTextPrimaryKeyLengthForRelationship()
        {
            CapturingSchemaRepository repository = new CapturingSchemaRepository();
            repository.Tables.Add("Parent");
            TableSchemaService service = new TableSchemaService(repository);
            List<TableColumnDraft> columns = new List<TableColumnDraft>
            {
                new TableColumnDraft("Code", TableColumnType.Text, "24", true)
            };

            service.CreateTable(new TableCreationRequest("Child", "Parent", columns));

            Assert.AreEqual(TableColumnType.Text, repository.CreatedDefinition.PrimaryKeyType);
            Assert.AreEqual(24, repository.CreatedDefinition.PrimaryKeyTextLength);
        }

        [TestMethod]
        public void CreateTable_RejectsMultiplePrimaryKeysBeforePersistence()
        {
            CapturingSchemaRepository repository = new CapturingSchemaRepository();
            TableSchemaService service = new TableSchemaService(repository);
            List<TableColumnDraft> columns = new List<TableColumnDraft>
            {
                new TableColumnDraft("FirstID", TableColumnType.Integer, null, true),
                new TableColumnDraft("SecondID", TableColumnType.Integer, null, true)
            };

            Assert.ThrowsExactly<ArgumentException>(() =>
                service.CreateTable(new TableCreationRequest("Records", null, columns)));
            Assert.IsNull(repository.CreatedDefinition);
        }

        [TestMethod]
        public void DropTable_RejectsCoreTablesBeforeRepositoryDelete()
        {
            CapturingSchemaRepository repository = new CapturingSchemaRepository();
            repository.Tables.Add("Users");
            repository.CoreTableName = "Users";
            TableSchemaService service = new TableSchemaService(repository);

            Assert.ThrowsExactly<InvalidOperationException>(() => service.DropTable("Users"));
            Assert.IsFalse(repository.DropCalled);
        }

        private sealed class CapturingSchemaRepository : ITableSchemaRepository
        {
            public IList<string> Tables { get; private set; }
            public IList<string> ParentColumns { get; private set; }
            public TableSchemaDefinition CreatedDefinition { get; private set; }
            public string CoreTableName { get; set; }
            public bool DropCalled { get; private set; }

            public CapturingSchemaRepository()
            {
                Tables = new List<string>();
                ParentColumns = new List<string>();
            }

            public IList<string> GetTables() { return Tables; }
            public DataTable ReadTable(string tableName) { return new DataTable(); }
            public IList<string> GetColumnNames(string tableName) { return ParentColumns; }
            public bool IsCoreTable(string tableName)
            {
                return string.Equals(CoreTableName, tableName, StringComparison.OrdinalIgnoreCase);
            }
            public IList<RelatedColumnInfo> GetRelatedColumnsToDrop(string tableName)
            {
                return new List<RelatedColumnInfo>();
            }
            public void DropTableAndRelations(string tableName) { DropCalled = true; }
            public void CreateTable(TableSchemaDefinition definition) { CreatedDefinition = definition; }
        }
    }
}
