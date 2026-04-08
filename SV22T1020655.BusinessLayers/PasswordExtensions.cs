using System.Security.Cryptography;
using System.Text;

namespace SV22T1020655.BusinessLayers
{
    public static class PasswordExtensions
    {
        // Hàm này dùng như: password.ToMD5()
        public static string ToMD5(this string str)
        {
            if (string.IsNullOrEmpty(str)) return string.Empty;
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(str);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                    sb.Append(hashBytes[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // Hàm này để hỗ trợ code cũ gọi dạng: PasswordExtensions.ToMd5(password)
        public static string ToMd5(string str)
        {
            return ToMD5(str);
        }
    }
}