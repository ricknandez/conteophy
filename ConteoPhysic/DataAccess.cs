using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

public class DataAccess
{
    private readonly string _cs;
    public DataAccess(string connectionString) => _cs = connectionString;

    public async Task<DataTable> QueryAsync(string sql, params SqlParameter[] parameters)
    {
        using (var cn = new SqlConnection(_cs))
        using (var cmd = new SqlCommand(sql, cn))
        {
            cmd.CommandType = CommandType.Text;
            if (parameters != null && parameters.Length > 0)
                cmd.Parameters.AddRange(parameters);

            var dt = new DataTable();
            await cn.OpenAsync();
            using (var rdr = await cmd.ExecuteReaderAsync())
            {
                dt.Load(rdr);
            }
            return dt;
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
            await cn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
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
            await cn.OpenAsync();
            return await cmd.ExecuteScalarAsync();
        }
    }
}
