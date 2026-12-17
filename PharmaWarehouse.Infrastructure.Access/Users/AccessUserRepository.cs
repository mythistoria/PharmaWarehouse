using System;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Users;

namespace PharmaWarehouse.Infrastructure.Access.Users
{
    /// <summary>Читает и сохраняет пользователей в MS Access.</summary>
    public sealed class AccessUserRepository : IUserRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessUserRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public UserCredential FindByLogin(string login)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = new OleDbCommand(
                "SELECT UserID, [Login], PasswordHash, Salt, UserRole, FullName FROM Users WHERE [Login] = ?", connection))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                command.Parameters.Add(new OleDbParameter("login", OleDbType.VarWChar, 50) { Value = login });
                DataTable rows = new DataTable();
                adapter.Fill(rows);
                if (rows.Rows.Count == 0) return null;
                DataRow row = rows.Rows[0];
                return new UserCredential(Convert.ToInt32(row["UserID"]), Convert.ToString(row["Login"]),
                    Convert.ToString(row["PasswordHash"]), Convert.ToString(row["Salt"]),
                    Convert.ToString(row["UserRole"]), ReadNullableString(row, "FullName"));
            }
        }

        public void Create(RegisteredUserRecord user)
        {
            if (user == null) throw new ArgumentNullException("user");
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = new OleDbCommand(
                "INSERT INTO Users ([Login], PasswordHash, Salt, UserRole, FullName, Organization) VALUES (?, ?, ?, ?, ?, ?)",
                connection))
            {
                AddTextParameter(command, "login", user.Login);
                AddTextParameter(command, "passwordHash", user.PasswordHash);
                AddTextParameter(command, "salt", user.Salt);
                AddTextParameter(command, "role", user.Role);
                AddTextParameter(command, "fullName", user.FullName);
                AddTextParameter(command, "organization", user.Organization);
                try
                {
                    command.ExecuteNonQuery();
                }
                catch (OleDbException exception)
                {
                    if (IsDuplicateKey(exception))
                        throw new DuplicateLoginException("Пользователь с таким логином уже существует.");
                    throw;
                }
            }
        }

        private static void AddTextParameter(OleDbCommand command, string name, string value)
        {
            command.Parameters.Add(new OleDbParameter(name, OleDbType.VarWChar)
            {
                Value = value == null ? DBNull.Value : (object)value
            });
        }

        private static bool IsDuplicateKey(OleDbException exception)
        {
            foreach (OleDbError error in exception.Errors)
                if (error.NativeError == 3022 || string.Equals(error.SQLState, "3022", StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static string ReadNullableString(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? null : Convert.ToString(row[columnName]);
        }
    }
}
