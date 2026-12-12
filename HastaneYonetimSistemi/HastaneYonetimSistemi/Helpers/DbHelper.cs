using System.Data;
using Npgsql;

namespace HastaneYonetimSistemi.Helpers
{
    public static class DbHelper
    {
        // Kendi PostgreSQL bilgilerinizi buraya yazın:
        // (Neon/Supabase kullanıyorsanız Host, Database, Username, Password ve SSL Mode=Require ekleyin)
        private static readonly string ConnStr =
            "Host=localhost;Port=5432;Database=hastane_db;Username=postgres;Password=yusuf1354;";

        public static NpgsqlConnection BaglantiAl() => new NpgsqlConnection(ConnStr);

        // 1) SELECT sorguları için -> doğrudan DataGridView'a verilecek DataTable döndürür
        public static DataTable SorguCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            var dt = new DataTable();
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            using var da = new NpgsqlDataAdapter(cmd);
            da.Fill(dt);
            return dt;
        }

        // 2) INSERT / UPDATE / DELETE sorguları için
        public static int KomutCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            return cmd.ExecuteNonQuery();
        }

        // 3) Tek değer döndüren sorgular için (ör: INSERT ... RETURNING kisi_id veya SELECT COUNT(*))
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