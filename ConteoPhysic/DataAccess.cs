using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Threading.Tasks;

namespace ConteoPhysic   // <-- AJUSTA si tu proyecto usa otro namespace
{
    public class DataAccess
    {
        private readonly string _cs;
        public DataAccess(string connectionString) => _cs = connectionString;

        // ========== TEXT ==========
        public async Task<DataTable> QueryAsync(string sql, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.CommandType = CommandType.Text;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                var dt = new DataTable();
                try
                {
                    await cn.OpenAsync();
                    using (var rdr = await cmd.ExecuteReaderAsync())
                        dt.Load(rdr);
                    return dt;
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("TEXT", sql, parameters, ex), ex);
                }
            }
        }

        public async Task<int> ExecAsync(string sql, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.CommandType = CommandType.Text;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                try
                {
                    await cn.OpenAsync();
                    return await cmd.ExecuteNonQueryAsync();
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("TEXT", sql, parameters, ex), ex);
                }
            }
        }

        public async Task<object> ScalarAsync(string sql, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.CommandType = CommandType.Text;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                try
                {
                    await cn.OpenAsync();
                    return await cmd.ExecuteScalarAsync();
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("TEXT", sql, parameters, ex), ex);
                }
            }
        }

        // ========== STORED PROCEDURE ==========
        public async Task<DataTable> QueryProcAsync(string procName, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(procName, cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                var dt = new DataTable();
                try
                {
                    await cn.OpenAsync();
                    using (var rdr = await cmd.ExecuteReaderAsync())
                        dt.Load(rdr);
                    return dt;
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("SP", procName, parameters, ex), ex);
                }
            }
        }

        public async Task<int> ExecProcAsync(string procName, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(procName, cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                try
                {
                    await cn.OpenAsync();
                    return await cmd.ExecuteNonQueryAsync();
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("SP", procName, parameters, ex), ex);
                }
            }
        }




        public async Task<object> ScalarProcAsync(string procName, params SqlParameter[] parameters)
        {
            using (var cn = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(procName, cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                try
                {
                    await cn.OpenAsync();
                    return await cmd.ExecuteScalarAsync();
                }
                catch (SqlException ex)
                {
                    throw new Exception(BuildErrorMessage("SP", procName, parameters, ex), ex);
                }
            }
        }

        private string BuildErrorMessage(string kind, string text, SqlParameter[] ps, SqlException ex)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Error ejecutando {kind}: {text}");
            if (ps != null)
            {
                foreach (var p in ps)
                    sb.AppendLine($"  {p.ParameterName} = {(p.Value ?? "NULL")}");
            }
            sb.AppendLine($"SqlException: {ex.Message}");
            return sb.ToString();
        }
    }
}
