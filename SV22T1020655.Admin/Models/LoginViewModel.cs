using System.ComponentModel.DataAnnotations;

namespace SV22T1020655.Admin.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        public string UserName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }
}