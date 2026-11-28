using System;
using System.Data.SqlClient;

namespace RestoFlow
{
    public static class DatabaseHelper
    {
        // Kon SQLEXPRESS imong SSMS server, ilisi ang Server=localhost og Server=.\SQLEXPRESS;
        private static string connString = @"Server=localhost;Database=restoflow_db;Trusted_Connection=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connString);
        }
    }
}
