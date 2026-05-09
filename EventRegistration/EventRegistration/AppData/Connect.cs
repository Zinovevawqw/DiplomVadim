using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace EventRegistration.AppData
{
    public static class Connect
    {
        // // Пока пустая строка - БД подключим позже
        // private static string connectionString = "Server=localhost;Database=EventAIS;Trusted_Connection=True;";
        // // Для LocalDB (твой случай):
        private static string connectionString = @"Server=(LocalDB)\MSSQLLocalDB;AttachDbFilename=C:\USERS\L\DESKTOP\REG\EVENTREGISTRATION\EVENTREGISTRATION\EVENTREG.MDF;Integrated Security=True";
        //
        // Для SQL Server:
        //private static string connectionString = "Server=localhost;Database=EventReg;Trusted_Connection=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }

       //// МЕТОД ДЛЯ ТЕСТА (без БД)
       //public static User AuthenticateMock(string login, string password)
       //{
       //    if (login == "admin" && password == "admin")
       //        return new User { Id = 1, Login = "admin", FullName = "Администратор", Role = "Admin" };
       //
       //    if (login == "employee" && password == "123")
       //        return new User { Id = 2, Login = "employee", FullName = "Иванов И.И.", Role = "Employee" };
       //
       //    if (login == "manager" && password == "123")
       //        return new User { Id = 3, Login = "manager", FullName = "Петрова М.С.", Role = "Manager" };
       //
       //    return null;
       //}


        // ✅ МЕТОД ДЛЯ РЕАЛЬНОЙ БД
        public static User Authenticate(string login, string password)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT u.Id, u.Login, u.Password, u.FullName, r.Name as Role, u.DepartmentId
                             FROM Users u
                             JOIN Roles r ON u.RoleId = r.Id
                             WHERE u.Login = @login AND u.Password = @password AND u.IsActive = 1";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Login = reader.GetString(reader.GetOrdinal("Login")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader.GetString(reader.GetOrdinal("FullName")),
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    DepartmentId = reader.IsDBNull(reader.GetOrdinal("DepartmentId"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("DepartmentId"))
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return null;
        }
    }
}
