using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public static class PasswordHelper
    {
        // Hàm băm mật khẩu (dùng SHA256)
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return null;

            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        // Hàm kiểm tra mật khẩu
        public static bool VerifyPassword(string enteredPassword, string hashedPassword)
        {
            if (string.IsNullOrEmpty(enteredPassword) || string.IsNullOrEmpty(hashedPassword))
                return false;

            string hashOfEnteredPassword = HashPassword(enteredPassword);
            return string.Equals(hashOfEnteredPassword, hashedPassword, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}