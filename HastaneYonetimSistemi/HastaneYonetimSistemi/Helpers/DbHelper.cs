using System;
using System.Data;
using System.Windows.Forms;
using Npgsql;

namespace HastaneYonetimSistemi.Helpers
{
    public static class DbHelper
    {
        private static readonly string ConnStr =
            "Host=localhost;Port=5432;Database=hastane_db;Username=postgres;Password=4321;";

        public static NpgsqlConnection BaglantiAl() => new NpgsqlConnection(ConnStr);

        public static DataTable SorguCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            var dt = new DataTable();
            try
            {
                using var conn = BaglantiAl();
                using var cmd = new NpgsqlCommand(sql, conn);
                if (parametreler != null) cmd.Parameters.AddRange(parametreler);

                conn.Open();
                using var da = new NpgsqlDataAdapter(cmd);
                da.Fill(dt);
            }
            catch (PostgresException ex)
            {
                MessageBox.Show($"Kod: {ex.SqlState}\nMesaj: {ex.MessageText}\n\nSorgu:\n{sql}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}\n\nSorgu:\n{sql}");
            }
            return dt;
        }

        public static int KomutCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            return cmd.ExecuteNonQuery();
        }

        public static object? TekDegerAl(string sql, params NpgsqlParameter[] parametreler)
        {
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            return cmd.ExecuteScalar();
        }
    }
}