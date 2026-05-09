using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace SocietiesManagementSystem.Infrastructure
{
    internal static class Database
    {
        // Centralized connection-string lookup keeps SQL access consistent across forms.
        private static string ConnectionString
        {
            get
            {
                var cs = ConfigurationManager.ConnectionStrings["SmsDb"];
                if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                    throw new InvalidOperationException("Missing SmsDb connection string in App.config.");

                return cs.ConnectionString;
            }
        }

        // Executes SELECT queries and returns the results in a DataTable for grid binding.
        public static DataTable Query(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.AddRange(parameters);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        // Executes scalar queries such as counts, identity values, and existence checks.
        public static object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                connection.Open();
                return command.ExecuteScalar();
            }
        }

        // Executes INSERT, UPDATE, and DELETE commands and returns affected row count.
        public static int Execute(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        // Stores important user actions so administrators can monitor system activity.
        public static void Log(int? userId, string action, string details)
        {
            Execute(
                @"INSERT INTO AuditLogs(UserId, ActionName, Details)
                  VALUES(@UserId, @ActionName, @Details)",
                new SqlParameter("@UserId", (object)userId ?? DBNull.Value),
                new SqlParameter("@ActionName", action),
                new SqlParameter("@Details", details ?? string.Empty));
        }

        // Creates a fallback administrator if the database was initialized without seed data.
        public static void EnsureDefaultAdmin()
        {
            var exists = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM Users WHERE Role='Admin'"));
            if (exists > 0)
                return;

            Execute(
                @"INSERT INTO Users(FullName, Email, PasswordHash, Role, Status)
                  VALUES('System Admin', 'admin@sms.local', @PasswordHash, 'Admin', 'Active')",
                new SqlParameter("@PasswordHash", Crypto.HashPassword("admin123")));
        }
    }
}
