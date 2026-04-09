using System;
using System.Net;
using System.Net.Mail;

namespace DoAnLapTrinhWeb.Helpers // Đổi namespace thành Helpers
{
    public class MailHelper
    {
        // Thầy để password ở đây làm ví dụ, thực tế nên để trong web.config nếu bảo mật cao hơn
        // Nhưng làm đồ án thì để cứng ở đây cho dễ chạy nhé.

        public void SendMail(string toEmail, string subject, string content)
        {
            // 1. Cấu hình Email của Shop (Người gửi)
            // Em cần vào Google Account -> Security -> 2-Step Verification -> App Passwords để lấy mật khẩu 16 ký tự
            var fromEmailAddress = "2324802010302@student.tdmu.edu.vn";
            var fromEmailPassword = "vzpo jaje yyag gvhy";
            var fromEmailDisplayName = "SpeedSport";

            try
            {
                // 2. Tạo nội dung thư
                var message = new MailMessage();
                message.From = new MailAddress(fromEmailAddress, fromEmailDisplayName);
                message.To.Add(toEmail);
                message.Subject = subject;
                message.IsBodyHtml = true; // Cho phép viết HTML trong mail (in đậm, màu sắc...)
                message.Body = content;

                // 3. Cấu hình gửi qua SMTP của Gmail
                var client = new SmtpClient("smtp.gmail.com", 587);
                client.EnableSsl = true;
                // Quan trọng: Phải set UseDefaultCredentials = false trước khi gán Credentials
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(fromEmailAddress, fromEmailPassword);

                // 4. Gửi
                client.Send(message);
            }
            catch (Exception ex)
            {
                // Nếu gửi lỗi thì ghi ra cửa sổ Output của Visual Studio để em kiểm tra
                System.Diagnostics.Debug.WriteLine("Lỗi gửi mail: " + ex.Message);

                // (Tùy chọn) Ném lỗi ra để Controller biết mà báo cho người dùng
                // throw ex; 
            }
        }
    }
}