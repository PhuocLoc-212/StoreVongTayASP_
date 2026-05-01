using MailKit.Net.Smtp;
using MimeKit;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Services
{
    public class EmailService
    {
        private readonly string _email = "jaytloc1@gmail.com";
        private readonly string _appPassword = "fzdu pbcs wcmk yais"; 

        public async Task SendOtpEmailAsync(string toEmail, string otpCode)
        {
            var emailMessage = new MimeMessage();
            emailMessage.From.Add(new MailboxAddress("VòngTayStore", _email));
            emailMessage.To.Add(new MailboxAddress("", toEmail));
            emailMessage.Subject = "Mã xác thực OTP của bạn - VòngTayStore";
            emailMessage.Body = new TextPart("html")
            {
                Text = $@"
                    <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #ddd; border-radius: 10px; max-width: 500px; margin: auto;'>
                        <h2 style='color: #0d6efd; text-align: center;'>Xác thực tài khoản</h2>
                        <p>Xin chào,</p>
                        <p>Bạn đang thực hiện đăng ký tài khoản tại <strong>VòngTayStore</strong>. Đây là mã OTP của bạn:</p>
                        <h1 style='text-align: center; color: #198754; letter-spacing: 5px; background: #f8f9fa; padding: 10px; border-radius: 5px;'>{otpCode}</h1>
                        <p>Mã này có hiệu lực trong thời gian ngắn. Vui lòng không chia sẻ cho bất kỳ ai.</p>
                        <br/>
                        <p style='color: #888; font-size: 12px; text-align: center;'>© 2026 VòngTayStore - Trang sức cao cấp.</p>
                    </div>"
            };

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_email, _appPassword);
                await client.SendAsync(emailMessage);
                await client.DisconnectAsync(true);
            }
        }
    }
}