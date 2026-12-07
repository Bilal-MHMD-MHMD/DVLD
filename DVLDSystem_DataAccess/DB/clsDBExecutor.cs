using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace DVLDSystem_DataAccess
{
    /// <summary>Reads the connection string from the app's App.config ("DVLD"), with a local default.</summary>
    public static class DBConnection
    {
        private const string DefaultConnectionString = "Server=.;Database=DVLD;Integrated Security=True;";

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings["DVLD"];
                return cs != null && !string.IsNullOrWhiteSpace(cs.ConnectionString)
                    ? cs.ConnectionString
                    : DefaultConnectionString;
            }
        }

        public static bool TestConnection(out string error)
        {
            error = null;
            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    /// <summary>
    /// Runs SQL commands. When called inside <see cref="RunInTransaction"/>, every command
    /// automatically uses the same connection and transaction (all or nothing).
    /// </summary>
    public static class clsDBExecutor
    {
        [ThreadStatic] private static SqlConnection _txConnection;
        [ThreadStatic] private static SqlTransaction _transaction;

        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        private static T Run<T>(string sql, SqlParameter[] parameters, Func<SqlCommand, T> body)
        {
            if (_transaction != null)
            {
                using (var cmd = new SqlCommand(sql, _txConnection, _transaction))
                {
                    cmd.Parameters.AddRange(parameters);
                    return body(cmd);
                }
            }

            using (var connection = new SqlConnection(DBConnection.ConnectionString))
            using (var cmd = new SqlCommand(sql, connection))
            {
                cmd.Parameters.AddRange(parameters);
                connection.Open();
                return body(cmd);
            }
        }

        public static DataTable ExecuteQuery(string sql, params SqlParameter[] parameters)
        {
            return Run(sql, parameters, cmd =>
            {
                var table = new DataTable();
                using (SqlDataReader reader = cmd.ExecuteReader())
                    table.Load(reader);
                return table;
            });
        }

        public static DataRow ExecuteRow(string sql, params SqlParameter[] parameters)
        {
            DataTable dt = ExecuteQuery(sql, parameters);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            return Run(sql, parameters, cmd => cmd.ExecuteNonQuery());
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            return Run(sql, parameters, cmd =>
            {
                object result = cmd.ExecuteScalar();
                return result == DBNull.Value ? null : result;
            });
        }

        /// <summary>Runs an INSERT and returns the new identity (append nothing to sql).</summary>
        public static int Insert(string sql, params SqlParameter[] parameters)
        {
            object result = ExecuteScalar(sql + "; SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters);
            return result == null ? -1 : Convert.ToInt32(result);
        }

        public static bool Exists(string sql, params SqlParameter[] parameters)
        {
            return ExecuteScalar("SELECT CASE WHEN EXISTS (" + sql + ") THEN 1 ELSE 0 END", parameters) is int i && i == 1;
        }

        /// <summary>Runs all database calls made inside <paramref name="work"/> in one transaction.</summary>
        public static void RunInTransaction(Action work)
        {
            if (_transaction != null) { work(); return; } // already inside one

            using (var connection = new SqlConnection(DBConnection.ConnectionString))
            {
                connection.Open();
                _txConnection = connection;
                _transaction = connection.BeginTransaction();
                try
                {
                    work();
                    _transaction.Commit();
                }
                catch
                {
                    try { _transaction.Rollback(); } catch { /* keep original error */ }
                    throw;
                }
                finally
                {
                    _transaction.Dispose();
                    _transaction = null;
                    _txConnection = null;
                }
            }
        }
    }
}
