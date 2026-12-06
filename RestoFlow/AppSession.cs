using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;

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
        public string LoggedInUser { get; private set; } = "Admin";
        public string LoggedInRole { get; private set; } = "Admin";
        public bool IsAdmin => LoggedInRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);

        public string RestaurantName { get; private set; } = "RESTOFLOW KITCHEN";
        public decimal VatRatePercent { get; private set; } = 12m;
        public string ReceiptFooter { get; private set; } = "Thank you!";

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
            LoggedInUser = string.IsNullOrWhiteSpace(fullName) ? "Staff" : fullName.Trim();
            LoggedInRole = string.IsNullOrWhiteSpace(role) ? "Staff" : role.Trim();
        }

        public void RefreshSettings()
        {
            try
            {
                using (SqlConnection conn = CreateConnection())
                {
                    conn.Open();
                    string sql = @"SELECT TOP 1 restaurant_name, vat_rate, ISNULL(receipt_footer, 'Thank you!') AS footer 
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
                        }
                    }
                }
            }
            catch { }
        }
    }
}
