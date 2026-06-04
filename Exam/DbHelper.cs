using System;
using System.Threading.Tasks;
using Npgsql;

namespace Exam.Services
{
    public static class DbHelper
    {
        private static string _connString = "Host=localhost;Username=postgres;Password=260818;Database=exam_db;Include Error Detail=true";

        public static async Task InitDbAsync()
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connString);
                await conn.OpenAsync();

                // Проверяем, существует ли таблица, перед созданием
                string checkTableSql = @"
                    SELECT EXISTS (
                        SELECT FROM information_schema.tables 
                        WHERE table_name = 'results'
                    )";

                await using var checkCmd = new NpgsqlCommand(checkTableSql, conn);
                bool tableExists = (bool)await checkCmd.ExecuteScalarAsync();

                if (!tableExists)
                {
                    string createTableSql = @"
                        CREATE TABLE results (
                            id SERIAL PRIMARY KEY,
                            system_data TEXT NOT NULL,
                            solution TEXT NOT NULL,
                            date TEXT NOT NULL
                        )";

                    await using var createCmd = new NpgsqlCommand(createTableSql, conn);
                    await createCmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка БД: {ex.Message}");
                throw;
            }
        }

        public static async Task SaveAsync(string systemData, string solution)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connString);
                await conn.OpenAsync();

                string sql = "INSERT INTO results (system_data, solution, date) VALUES (@sys, @sol, @date)";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sys", systemData);
                cmd.Parameters.AddWithValue("@sol", solution);
                cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }
    }
}