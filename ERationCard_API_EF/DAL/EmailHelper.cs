using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Net;
using System.Net.Mail;
using System.Drawing;
using System.Configuration;

namespace ERationCard_API_EF.DAL
{
    public class EmailHelper
    {
      
        public static void SendEmail_Apply(string toEmail, string name, int appId)
        {
            try
            {
                string fromEmailID =
                    ConfigurationManager.AppSettings["FromEmail"];

                string appPass =
                    ConfigurationManager.AppSettings["EmailPassword"];

                string smtpHost =
                    ConfigurationManager.AppSettings["SmtpHost"];

                int smtpPort =
                    Convert.ToInt32(
                        ConfigurationManager.AppSettings["SmtpPort"]
                    );

                string fromEmail = fromEmailID;
                string appPassword = appPass;

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(fromEmail);
                mail.To.Add(toEmail); // dynamic user email

                mail.Subject = "Application Submitted Successfully";

                mail.Body = $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='UTF-8'>
</head>
<body style='margin:0; padding:0; background-color:#f4f6f9; font-family:Arial, sans-serif;'>

  <table width='100%' cellpadding='0' cellspacing='0' style='background-color:#f4f6f9; padding:20px 0;'>
    <tr>
      <td align='center'>

        <!-- MAIN CARD -->
        <table width='600' cellpadding='0' cellspacing='0' style='background:#ffffff; border-radius:10px; overflow:hidden; box-shadow:0 4px 10px rgba(0,0,0,0.1);'>

          <!-- HEADER -->
          <tr>
            <td style='background:linear-gradient(90deg,#ff9933,#ffffff,#138808); padding:15px; text-align:center;'>
              <h2 style='margin:0; color:#0b3d91;'>🇮🇳 E-Ration Card Portal</h2>
              <p style='margin:0; font-size:14px;'>Government of India</p>
            </td>
          </tr>

          <!-- BODY -->
          <tr>
            <td style='padding:30px; color:#333;'>

              <h3 style='margin-top:0;'>Dear {name},</h3>

              <p style='font-size:15px; line-height:1.6;'>
                Your <b style='color:green;'>E-Ration Card application</b> has been successfully submitted.
              </p>

              <p style='font-size:15px; line-height:1.6;'>
                Our team will review your application and update you shortly.
              </p>

              <!-- STATUS BOX -->
              <div style='background:#e8f5e9; border-left:5px solid #28a745; padding:15px; margin:20px 0;'>
<b>Application ID:</b> {appId}<br/>
                <b>Status:</b> Submitted Successfully ✅
              </div>

              <!-- BUTTON -->
             

              <p style='font-size:14px;'>
                Thank you for using our digital services.
              </p>

              <p style='font-size:14px; margin-top:30px;'>
                Regards,<br/>
                <b>E-Ration Portal Team</b>
              </p>

            </td>
          </tr>

          <!-- FOOTER -->
          <tr>
            <td style='background:#0b3d91; color:#fff; text-align:center; padding:15px; font-size:12px;'>
              © 2026 Government of India | All Rights Reserved
            </td>
          </tr>

        </table>

      </td>
    </tr>
  </table>

</body>
</html>
";


                mail.IsBodyHtml = true;

                SmtpClient smtp = new SmtpClient(smtpHost, smtpPort);
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(fromEmail, appPassword);

                smtp.Send(mail);
            }
            catch (Exception ex)
            {
                // Log error
                Console.WriteLine(ex.Message);
            }
        }

        public static void SendEmail_Status(string toEmail, string name, int appId, string status, string remark)
        {
            try
            {
                string fromEmailID =
                    ConfigurationManager.AppSettings["FromEmail"];

                string appPass =
                    ConfigurationManager.AppSettings["EmailPassword"];

                string smtpHost =
                    ConfigurationManager.AppSettings["SmtpHost"];

                int smtpPort =
                    Convert.ToInt32(
                        ConfigurationManager.AppSettings["SmtpPort"]
                    );

                string fromEmail = fromEmailID;
                string appPassword = appPass;

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(fromEmail);
                mail.To.Add(toEmail);

                mail.Subject = "Application Status Update";

                // 🔥 Dynamic Status Box
                string statusBox = "";

                if (status == "Approved")
                {
                    statusBox = $@"
            <div style='background:#e8f5e9; border-left:5px solid #28a745; padding:15px; margin:20px 0; border-radius:5px;'>
                <b>Application ID:</b> {appId}<br/>
                <b>Status:</b> <span style='color:#28a745; font-weight:bold;'>Approved ✅</span>
            </div>";
                }
                else if (status == "Rejected")
                {
                    statusBox = $@"
            <div style='background:#fdecea; border-left:5px solid #dc3545; padding:15px; margin:20px 0; border-radius:5px;'>
                <b>Application ID:</b> {appId}<br/>
                <b>Status:</b> <span style='color:#dc3545; font-weight:bold;'>Rejected ❌</span><br/>
                <b>Reason:</b> {remark}
            </div>";
                }
                else
                {
                    statusBox = $@"
            <div style='background:#fff3cd; border-left:5px solid #ffc107; padding:15px; margin:20px 0; border-radius:5px;'>
                <b>Application ID:</b> {appId}<br/>
                <b>Status:</b> <span style='color:#856404; font-weight:bold;'>Pending ⏳</span>
            </div>";
                }

                // 🔥 Email Template
                mail.Body = $@"
<!DOCTYPE html>
<html>
<body style='margin:0; background:#f4f6f9; font-family:Arial;'>

<table width='100%' cellpadding='0' cellspacing='0' style='padding:20px;'>
<tr><td align='center'>

<table width='600' style='background:#fff; border-radius:10px; overflow:hidden; box-shadow:0 4px 10px rgba(0,0,0,0.1);'>

<tr>
<td style='background:linear-gradient(90deg,#ff9933,#ffffff,#138808); padding:15px; text-align:center;'>
<h2 style='margin:0;'>🇮🇳 E-Ration Card Portal</h2>
<p>Government of India</p>
</td>
</tr>

<tr>
<td style='padding:30px;'>

<h3>Dear {name},</h3>

<p>Your application status has been updated.</p>

{statusBox}

<p style='margin-top:15px;'>
{(status == "Approved" ? "Your application has been approved successfully." : "")}
{(status == "Rejected" ? "Your application has been rejected." : "")}
</p>

<p style='margin-top:20px;'>Thank you for using our services.</p>

<p>Regards,<br/>E-Ration Portal Team</p>

</td>
</tr>

<tr>
<td style='background:#0b3d91; color:#fff; text-align:center; padding:10px;'>
© 2026 Government of India
</td>
</tr>

</table>

</td></tr>
</table>

</body>
</html>";

                mail.IsBodyHtml = true;

                SmtpClient smtp = new SmtpClient(smtpHost, smtpPort);
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential(fromEmail, appPassword);

                smtp.Send(mail);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
       
        public static void SendOTPEmail(string toEmail, string name, string otp)
        {
            try
            {
                string fromEmailID =
                    ConfigurationManager.AppSettings["FromEmail"];

                string appPass =
                    ConfigurationManager.AppSettings["EmailPassword"];

                string smtpHost =
                    ConfigurationManager.AppSettings["SmtpHost"];

                int smtpPort =
                    Convert.ToInt32(
                        ConfigurationManager.AppSettings["SmtpPort"]
                    );

                string fromEmail = fromEmailID;
                string appPassword = appPass;

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(fromEmail);
                mail.To.Add(toEmail);

                mail.Subject = "OTP Verification - E-Ration Card Portal";

                mail.Body = $@"
<!DOCTYPE html>
<html>
<body style='margin:0; background:#f4f6f9; font-family:Arial,sans-serif;'>

<table width='100%' cellpadding='0' cellspacing='0' style='padding:30px 0;'>
<tr>
<td align='center'>

<table width='600' cellpadding='0' cellspacing='0'
style='background:#ffffff;
border-radius:12px;
overflow:hidden;
box-shadow:0 4px 15px rgba(0,0,0,0.15);'>

<!-- HEADER -->
<tr>
<td style='background:linear-gradient(90deg,#ff9933,#ffffff,#138808);
padding:20px;
text-align:center;'>

<h2 style='margin:0; color:#0b3d91;'>
🇮🇳 E-Ration Card Portal
</h2>

<p style='margin-top:5px; font-size:14px; color:#333;'>
Government of India
</p>

</td>
</tr>

<!-- BODY -->
<tr>
<td style='padding:35px; color:#333;'>

<h3 style='margin-top:0;'>
Dear {name},
</h3>

<p style='font-size:15px; line-height:1.7;'>
We received a login request for your E-Ration Card Portal account.
</p>

<p style='font-size:15px; line-height:1.7;'>
Please use the following OTP to continue login verification:
</p>

<!-- OTP BOX -->
<div style='margin:30px 0;
text-align:center;'>

<div style='display:inline-block;
background:#e8f5e9;
border:2px dashed #28a745;
padding:20px 40px;
border-radius:10px;'>

<span style='font-size:34px;
font-weight:bold;
letter-spacing:8px;
color:#28a745;'>

{otp}

</span>

</div>

</div>

<p style='font-size:14px; color:#666;'>
This OTP is valid for 5 minutes.
</p>

<p style='font-size:14px; color:#666;'>
Do not share this OTP with anyone for security reasons.
</p>

<br/>

<p style='font-size:14px;'>
Regards,<br/>
<b>E-Ration Portal Team</b>
</p>

</td>
</tr>

<!-- FOOTER -->
<tr>
<td style='background:#0b3d91;
color:#fff;
text-align:center;
padding:15px;
font-size:12px;'>

© 2026 Government of India | All Rights Reserved

</td>
</tr>

</table>

</td>
</tr>
</table>

</body>
</html>";

                mail.IsBodyHtml = true;

                SmtpClient smtp = new SmtpClient(smtpHost, smtpPort);
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials =
                    new NetworkCredential(fromEmail, appPassword);

                smtp.Send(mail);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

    }
}