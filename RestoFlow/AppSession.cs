using System;
using System.Data.SqlClient;

namespace RestoFlow
{
    // THREAD-SAFE SINGLETON PATTERN
    public sealed class AppSession
    {
        private static readonly Lazy<AppSession> _instance =
            new Lazy<AppSession>(() => new AppSession());

        public static AppSession Instance => _instance.Value;

        public string ConnectionString { get; } =
            @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public int LoggedInUserId { get; private set; } = 0;
        public string LoggedInUser { get; private set; } = "Store Owner";
        public string LoggedInRole { get; private set; } = "Store Owner";
        public bool IsAdmin => LoggedInRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                               LoggedInRole.Equals("Store Owner", StringComparison.OrdinalIgnoreCase);

        public string RestaurantName { get; private set; } = "RESTOFLOW STORE";
        public decimal VatRatePercent { get; private set; } = 0m;
        public string ReceiptFooter { get; private set; } = "Thank you for your purchase!";

        public bool IsVoiceEnabled { get; set; } = true;
        public bool IsDarkTheme { get; set; } = false;

        private AppSession()
        {
            RefreshSettings();
        }

        public SqlConnection CreateConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public void SetCurrentUser(string fullName, string role, int userId = 0)
        {
            if (userId > 0) LoggedInUserId = userId;
            LoggedInUser = string.IsNullOrWhiteSpace(fullName) ? "Store Owner" : fullName.Trim();
            LoggedInRole = string.IsNullOrWhiteSpace(role) ? "Store Owner" : role.Trim();
        }

        public void RefreshSettings()
        {
            try
            {
                using (SqlConnection conn = CreateConnection())
                {
                    conn.Open();

                    string ensureSql = @"
IF COL_LENGTH('dbo.restaurant_settings', 'voice_enabled') IS NULL
    ALTER TABLE dbo.restaurant_settings ADD voice_enabled BIT NOT NULL DEFAULT 1;
IF COL_LENGTH('dbo.restaurant_settings', 'dark_theme') IS NULL
    ALTER TABLE dbo.restaurant_settings ADD dark_theme BIT NOT NULL DEFAULT 0;";
                    using (SqlCommand cmdEnsure = new SqlCommand(ensureSql, conn))
                    {
                        cmdEnsure.ExecuteNonQuery();
                    }

                    string sql = @"SELECT TOP 1 
                                       restaurant_name, 
                                       vat_rate, 
                                       ISNULL(receipt_footer, 'Thank you for your purchase!') AS footer,
                                       ISNULL(voice_enabled, 1) AS voice_enabled,
                                       ISNULL(dark_theme, 0) AS dark_theme
                                   FROM dbo.restaurant_settings WHERE id = 1";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            if (r["restaurant_name"] != DBNull.Value)
                                RestaurantName = r["restaurant_name"].ToString().Trim().ToUpper();
                            if (r["vat_rate"] != DBNull.Value)
                                VatRatePercent = Convert.ToDecimal(r["vat_rate"]);
                            if (r["footer"] != DBNull.Value)
                                ReceiptFooter = r["footer"].ToString().Trim();

                            IsVoiceEnabled = Convert.ToBoolean(r["voice_enabled"]);
                            IsDarkTheme = Convert.ToBoolean(r["dark_theme"]);
                        }
                    }
                }
            }
            catch { }
        }
    }
}
