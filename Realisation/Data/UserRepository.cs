using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Realisation.Models;

namespace Realisation.Data
{
    public class UserRepository
    {
        public List<User> GetAllUsers()
        {
            const string sql = @"
                SELECT Id, Login, Parol, FIO, Rol, Zablokirovan, NeudachnyePopytki
                FROM dbo.Polzovateli
                ORDER BY Id;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql);
            List<User> users = new List<User>();
            foreach (DataRow row in table.Rows)
            {
                users.Add(MapRowToUser(row));
            }
            return users;
        }

        public User GetByLogin(string login)
        {
            const string sql = @"
                SELECT Id, Login, Parol, FIO, Rol, Zablokirovan, NeudachnyePopytki
                FROM dbo.Polzovateli
                WHERE Login = @Login;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@Login", login));
            if (table.Rows.Count == 0)
            {
                return null;
            }
            return MapRowToUser(table.Rows[0]);
        }

        public bool LoginExists(string login, int? excludeUserId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Polzovateli
                WHERE Login = @Login AND (@ExcludeId IS NULL OR Id <> @ExcludeId);";

            object excludeParam = excludeUserId.HasValue ? (object)excludeUserId.Value : DBNull.Value;
            object result = DatabaseHelper.ExecuteScalar(
                sql,
                new SqlParameter("@Login", login),
                new SqlParameter("@ExcludeId", excludeParam));
            return Convert.ToInt32(result) > 0;
        }

        public int AddUser(User user, string plainPassword)
        {
            const string sql = @"
                INSERT INTO dbo.Polzovateli (Login, Parol, FIO, Rol, Zablokirovan, NeudachnyePopytki)
                VALUES (@Login, @Parol, @FIO, @Rol, @Zablokirovan, 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            string passwordHash = SecurityHelper.ComputeSha256(plainPassword);
            object idObj = DatabaseHelper.ExecuteScalar(
                sql,
                new SqlParameter("@Login", user.Login),
                new SqlParameter("@Parol", passwordHash),
                new SqlParameter("@FIO", user.FIO),
                new SqlParameter("@Rol", user.Rol),
                new SqlParameter("@Zablokirovan", user.Zablokirovan));
            return Convert.ToInt32(idObj);
        }

        public void UpdateUser(User user, string newPlainPassword)
        {
            if (string.IsNullOrWhiteSpace(newPlainPassword))
            {
                const string sqlNoPass = @"
                    UPDATE dbo.Polzovateli
                    SET Login = @Login,
                        FIO = @FIO,
                        Rol = @Rol,
                        Zablokirovan = @Zablokirovan,
                        NeudachnyePopytki = CASE WHEN @Zablokirovan = 0 THEN 0 ELSE NeudachnyePopytki END
                    WHERE Id = @Id;";

                DatabaseHelper.ExecuteNonQuery(
                    sqlNoPass,
                    new SqlParameter("@Id", user.Id),
                    new SqlParameter("@Login", user.Login),
                    new SqlParameter("@FIO", user.FIO),
                    new SqlParameter("@Rol", user.Rol),
                    new SqlParameter("@Zablokirovan", user.Zablokirovan));
                return;
            }

            const string sqlWithPass = @"
                UPDATE dbo.Polzovateli
                SET Login = @Login,
                    Parol = @Parol,
                    FIO = @FIO,
                    Rol = @Rol,
                    Zablokirovan = @Zablokirovan,
                    NeudachnyePopytki = CASE WHEN @Zablokirovan = 0 THEN 0 ELSE NeudachnyePopytki END
                WHERE Id = @Id;";

            string passwordHash = SecurityHelper.ComputeSha256(newPlainPassword);
            DatabaseHelper.ExecuteNonQuery(
                sqlWithPass,
                new SqlParameter("@Id", user.Id),
                new SqlParameter("@Login", user.Login),
                new SqlParameter("@Parol", passwordHash),
                new SqlParameter("@FIO", user.FIO),
                new SqlParameter("@Rol", user.Rol),
                new SqlParameter("@Zablokirovan", user.Zablokirovan));
        }

        public int RegisterFailedAttempt(int userId)
        {
            const string sql = @"
                UPDATE dbo.Polzovateli
                SET NeudachnyePopytki = NeudachnyePopytki + 1,
                    Zablokirovan = CASE WHEN NeudachnyePopytki + 1 >= 3 THEN 1 ELSE Zablokirovan END
                OUTPUT INSERTED.NeudachnyePopytki
                WHERE Id = @Id;";

            object result = DatabaseHelper.ExecuteScalar(sql, new SqlParameter("@Id", userId));
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public void ResetFailedAttempts(int userId)
        {
            const string sql = @"
                UPDATE dbo.Polzovateli
                SET NeudachnyePopytki = 0
                WHERE Id = @Id;";

            DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter("@Id", userId));
        }

        public void UnblockUser(int userId)
        {
            const string sql = @"
                UPDATE dbo.Polzovateli
                SET Zablokirovan = 0,
                    NeudachnyePopytki = 0
                WHERE Id = @Id;";

            DatabaseHelper.ExecuteNonQuery(sql, new SqlParameter("@Id", userId));
        }

        private static User MapRowToUser(DataRow row)
        {
            User user = new User();
            user.Id = Convert.ToInt32(row["Id"]);
            user.Login = Convert.ToString(row["Login"]);
            user.Parol = Convert.ToString(row["Parol"]);
            user.FIO = Convert.ToString(row["FIO"]);
            user.Rol = Convert.ToString(row["Rol"]);
            user.Zablokirovan = Convert.ToBoolean(row["Zablokirovan"]);
            user.NeudachnyePopytki = Convert.ToInt32(row["NeudachnyePopytki"]);
            return user;
        }
    }
}
