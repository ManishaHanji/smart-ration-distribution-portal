using ERationCard_API_EF.DAL;
using ERationCard_API_EF.Hubs;
using ERationCard_API_EF.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNet.SignalR;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http;
using static System.Net.Mime.MediaTypeNames;

namespace ERationCard_API_EF.Controllers
{
    [RoutePrefix("api/ration")]
    public class RationCardController : ApiController
    {
        RationCardDAL dal = new RationCardDAL();

        [HttpPost]
        [Route("apply")]
        public IHttpActionResult Apply()
        {
            try
            {
                var result = dal.ApplyRationCardWithDocuments(HttpContext.Current);

                //  GET DATA FROM REQUEST AGAIN
                var request = HttpContext.Current.Request;
                int userId = Convert.ToInt32(request.Form["UserId"]);
                string cardType = request.Form["CardType"];

                //  GET LAST APPLICATION ID (IMPORTANT)
                using (var db = new ERationCardDBEntities())
                {
                    var app = db.RationCardApplications
                                .OrderByDescending(x => x.ApplicationId)
                                .FirstOrDefault(x => x.UserId == userId);

                    if (app != null)
                    {
                        //  1. SAVE NOTIFICATION
                        var notification = new Notification
                        {
                            Message = "New Application Submitted - " + cardType + " (App ID: " + app.ApplicationId + ")",
                            ApplicationId = app.ApplicationId,
                            CardType = cardType,
                            Role = "Admin",
                            IsRead = false,
                            CreatedDate = DateTime.Now
                        };

                        db.Notifications.Add(notification);
                        db.SaveChanges();

                        //  2. SEND REAL-TIME TO ADMIN
                        var hub = GlobalHost.ConnectionManager.GetHubContext<NotificationHub>();

                        hub.Clients.Group("Admin")
                            .ReceiveNotification(notification.Message);

                        // GET USER DETAILS FROM USERS TABLE
                        var user = db.Users.FirstOrDefault(u => u.UserId == userId);

                        if (user != null)
                        {
                            string email = user.Email;
                            string name = user.FullName;

                            // SEND EMAIL TO USER
                            EmailHelper.SendEmail_Apply(email, name, app.ApplicationId);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }
        

        [HttpGet]
        [Route("user/{userId}")]
        public IHttpActionResult GetApplicationsByUser(int userId)
        {
            try
            {
                var result = dal.GetApplicationsByUser(userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }


        [HttpGet]
        [Route("details/{id}")]
        public IHttpActionResult GetDetails(int id)
        {
            var result = dal.GetApplicationById(id);

            if (result == null)
                return NotFound();

            return Ok(result);
        }

        [HttpPut]
        [Route("update-status")]
        public IHttpActionResult UpdateStatus(UpdateStatusModel model)
        {
            try
            {
                var result = dal.UpdateApplicationStatus(
                    model.ApplicationId,
                    model.Status,
                    model.Remark);

                using (var db = new ERationCardDBEntities())
                {
                    var app = db.RationCardApplications
                                .FirstOrDefault(x => x.ApplicationId == model.ApplicationId);

                    if (app != null)
                    {
                        //  1. SAVE NOTIFICATION FOR USER
                        var notification = new Notification
                        {
                            UserId = app.UserId,
                            Message = "Application " + app.ApplicationId +
                                      " (" + app.CardType + ") " +
                                      model.Status + " - " + model.Remark,
                            ApplicationId = app.ApplicationId,
                            CardType = app.CardType,
                            Role = "User",
                            IsRead = false,
                            CreatedDate = DateTime.Now
                        };

                        db.Notifications.Add(notification);
                        db.SaveChanges();

                        //  2. SEND REAL-TIME TO USER
                        var hub = GlobalHost.ConnectionManager.GetHubContext<NotificationHub>();

                        hub.Clients.Group(app.UserId.ToString())
                            .ReceiveNotification(notification.Message);



                        // 4. GET USER DETAILS
                        var user = db.Users.FirstOrDefault(u => u.UserId == app.UserId);

                        if (user != null)
                        {
                            string email = user.Email;
                            string name = user.FullName;

                            // 5. SEND EMAIL (IMPORTANT)
                            EmailHelper.SendEmail_Status(
                                email,                    // to user
                                name,                     // user name
                                app.ApplicationId,        // application id
                                model.Status,             // Approved / Rejected
                                model.Remark              // reason (if rejected)
                            );
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }
        


        [HttpGet]
        [Route("user-ar/{userId}")]
        public IHttpActionResult getAllApplicationsAR(int userId)
        {
            try
            {
                var result = dal.getAllApplicationsAR(userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpPut]
        [Route("update/{id}")]
        public IHttpActionResult UpdateApplication(int id)
        {
            try
            {
                var result = dal.UpdateRationCardWithDocuments(id, HttpContext.Current);

                using (var db = new ERationCardDBEntities())
                {
                    var app = db.RationCardApplications
                                .FirstOrDefault(x => x.ApplicationId == id);

                    if (app != null)
                    {
                        //  1. SAVE NOTIFICATION (FOR ADMIN)
                        var notification = new Notification
                        {
                            Message = "Application Updated - " + app.CardType +
                                      " (App ID: " + app.ApplicationId + ")",
                            ApplicationId = app.ApplicationId,
                            CardType = app.CardType,
                            Role = "Admin",   // 👉 notify admin
                            IsRead = false,
                            CreatedDate = DateTime.Now
                        };

                        db.Notifications.Add(notification);
                        db.SaveChanges();

                        //  2. SEND REAL-TIME TO ADMIN
                        var hub = GlobalHost.ConnectionManager.GetHubContext<NotificationHub>();

                        hub.Clients.Group("Admin")
                            .ReceiveNotification(notification.Message);
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpDelete]
        [Route("delete/{id}")]
        public IHttpActionResult DeleteApplication(int id)
        {
            try
            {
                using (var db = new ERationCardDBEntities())
                {
                    // 🔍 Get application BEFORE deleting
                    var app = db.RationCardApplications
                                .FirstOrDefault(x => x.ApplicationId == id);

                    if (app == null)
                        return NotFound();

                    // 🗑 Delete application
                    var result = dal.DeleteApplication(id);

                    // 🔔 1. SAVE NOTIFICATION (FOR ADMIN)
                    var notification = new Notification
                    {
                        Message = "Application Deleted - " + app.CardType +
                                  " (App ID: " + app.ApplicationId + ")",
                        ApplicationId = app.ApplicationId,
                        CardType = app.CardType,
                        Role = "Admin",
                        IsRead = false,
                        CreatedDate = DateTime.Now
                    };

                    db.Notifications.Add(notification);

                    // 🔔 2. SAVE NOTIFICATION (FOR USER)
                    var userNotification = new Notification
                    {
                        UserId = app.UserId,
                        Message = "Your application (ID: " + app.ApplicationId + ") has been deleted.",
                        ApplicationId = app.ApplicationId,
                        CardType = app.CardType,
                        Role = "User",
                        IsRead = false,
                        CreatedDate = DateTime.Now
                    };

                    db.Notifications.Add(userNotification);

                    db.SaveChanges();

                    // ⚡ 3. SEND REAL-TIME
                    var hub = GlobalHost.ConnectionManager.GetHubContext<NotificationHub>();

                    // 👉 Admin
                    hub.Clients.Group("Admin")
                        .ReceiveNotification(notification.Message);

                    // 👉 User
                    hub.Clients.Group(app.UserId.ToString())
                        .ReceiveNotification(userNotification.Message);

                    return Ok(result);
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpGet]
        [Route("entitlement/{applicationId}")]
        public IHttpActionResult GetEntitlement(int applicationId)
        {
            var result = dal.GetEntitlementByApplication(applicationId);

            if (result == null || result.Count == 0)
                return NotFound();

            return Ok(result);
        }

        [HttpGet]
        [Route("document/member/{memberId}")]
        public HttpResponseMessage GetMemberDocument(int memberId)
        {
            using (var db = new ERationCardDBEntities())
            {
                var doc = db.Documents.FirstOrDefault(d => d.MemberId == memberId);

                if (doc == null || string.IsNullOrEmpty(doc.FileName))
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                string filePath = Path.Combine(
                    HttpContext.Current.Server.MapPath("~/Uploads"),
                    doc.FileName
                );

                if (!File.Exists(filePath))
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);

                var response = new HttpResponseMessage(HttpStatusCode.OK);
                response.Content = new StreamContent(stream);

                //  Important: dynamic content type
                string extension = Path.GetExtension(filePath).ToLower();

                string contentType = "application/octet-stream";

                if (extension == ".pdf") contentType = "application/pdf";
                else if (extension == ".jpg" || extension == ".jpeg") contentType = "image/jpeg";
                else if (extension == ".png") contentType = "image/png";

                response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

                response.Content.Headers.ContentDisposition =
                    new System.Net.Http.Headers.ContentDispositionHeaderValue("inline")
                    {
                        FileName = doc.FileName
                    };

                return response;
            }
        }

        [HttpGet]
        [Route("application/pdf/{applicationId}")]
        public HttpResponseMessage GenerateApplicationPdf(int applicationId)
        {
            RationCardDAL dal = new RationCardDAL();

            var app = dal.GetApplicationById(applicationId);

            if (app == null)
                return new HttpResponseMessage(HttpStatusCode.NotFound);

            using (var ms = new MemoryStream())
            {
                iTextSharp.text.Document doc =
                    new iTextSharp.text.Document(iTextSharp.text.PageSize.A4, 30, 30, 30, 30);

                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                // 🔥 FONTS
                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18, BaseColor.WHITE);
                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.WHITE);
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
                var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10);

                // 🔥 HEADER
                PdfPTable headerTable = new PdfPTable(1);
                headerTable.WidthPercentage = 100;

                PdfPCell headerCell = new PdfPCell(new Phrase("RATION CARD APPLICATION", titleFont));
                headerCell.BackgroundColor = new BaseColor(0, 102, 204); // Blue
                headerCell.HorizontalAlignment = Element.ALIGN_CENTER;
                headerCell.Padding = 10;
                headerCell.Border = Rectangle.NO_BORDER;

                headerTable.AddCell(headerCell);
                doc.Add(headerTable);

                doc.Add(new Paragraph("\n"));

                // 🔥 APPLICATION DETAILS
                PdfPTable appTable = new PdfPTable(2);
                appTable.WidthPercentage = 100;

                Action<string, string> AddRow = (label, value) =>
                {
                    PdfPCell cell1 = new PdfPCell(new Phrase(label, sectionFont));
                    cell1.BackgroundColor = new BaseColor(230, 230, 230);
                    cell1.Padding = 5;

                    PdfPCell cell2 = new PdfPCell(new Phrase(value ?? "-", normalFont));
                    cell2.Padding = 5;

                    appTable.AddCell(cell1);
                    appTable.AddCell(cell2);
                };

                AddRow("Application ID", app.ApplicationId.ToString());
                AddRow("Card Type", app.CardType);
                AddRow("Annual Income", app.AnnualIncome.ToString());
                AddRow("Address", app.Address);
                AddRow("Status", app.Status);
                AddRow("Remark", app.Remark ?? "-");

                doc.Add(appTable);
                doc.Add(new Paragraph("\n"));

                //  FAMILY MEMBERS
                doc.Add(new Paragraph("Family Members", sectionFont));
                doc.Add(new Paragraph("\n")); //  blank space

                PdfPTable memberTable = new PdfPTable(3);
                memberTable.WidthPercentage = 100;

                string[] memberHeaders = { "Name", "Age", "Relation" };

                foreach (var h in memberHeaders)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(h, headerFont));
                    cell.BackgroundColor = new BaseColor(0, 102, 204);
                    cell.HorizontalAlignment = Element.ALIGN_CENTER;
                    cell.Padding = 5;
                    memberTable.AddCell(cell);
                }

                if (app.Members != null && app.Members.Count > 0)
                {
                    foreach (var m in app.Members)
                    {
                        memberTable.AddCell(new Phrase(m.MemberName, normalFont));
                        memberTable.AddCell(new Phrase(m.Age.ToString(), normalFont));
                        memberTable.AddCell(new Phrase(m.Relation, normalFont));
                    }
                }
                else
                {
                    PdfPCell noData = new PdfPCell(new Phrase("No Members Found", normalFont));
                    noData.Colspan = 3;
                    noData.HorizontalAlignment = Element.ALIGN_CENTER;
                    memberTable.AddCell(noData);
                }

                doc.Add(memberTable);
                doc.Add(new Paragraph("\n"));

                //  GRAIN DETAILS
                doc.Add(new Paragraph("Grain Details", sectionFont));
                doc.Add(new Paragraph("\n")); // 👈 blank space

                PdfPTable grainTable = new PdfPTable(3);
                grainTable.WidthPercentage = 100;

                string[] grainHeaders = { "Grain Name", "Monthly Quota", "Unit" };

                foreach (var h in grainHeaders)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(h, headerFont));
                    cell.BackgroundColor = new BaseColor(0, 153, 76); // Green
                    cell.HorizontalAlignment = Element.ALIGN_CENTER;
                    cell.Padding = 5;
                    grainTable.AddCell(cell);
                }

                if (app.Grains != null && app.Grains.Count > 0)
                {
                    foreach (var g in app.Grains)
                    {
                        grainTable.AddCell(new Phrase(g.GrainName, normalFont));
                        grainTable.AddCell(new Phrase(g.MonthlyQuota.ToString(), normalFont));
                        grainTable.AddCell(new Phrase(g.Unit, normalFont));
                    }
                }
                else
                {
                    PdfPCell noData = new PdfPCell(new Phrase("No Grain Details Available", normalFont));
                    noData.Colspan = 3;
                    noData.HorizontalAlignment = Element.ALIGN_CENTER;
                    grainTable.AddCell(noData);
                }

                doc.Add(grainTable);

                // 🔥 FOOTER
                doc.Add(new Paragraph("\n\n"));
                doc.Add(new Paragraph("Generated On: " + DateTime.Now.ToString("dd-MM-yyyy"), normalFont));
                doc.Add(new Paragraph("This is a system generated document.", normalFont));

                doc.Close();

                var result = new HttpResponseMessage(HttpStatusCode.OK);
                result.Content = new ByteArrayContent(ms.ToArray());

                result.Content.Headers.ContentType =
                    new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");

                result.Content.Headers.ContentDisposition =
                    new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment")
                    {
                        FileName = $"Application_{applicationId}.pdf"
                    };

                return result;
            }
        }

        [HttpGet]
        [Route("notifications")]
        public IHttpActionResult GetNotifications(int userId, string role)
        {
            using (var db = new ERationCardDBEntities())
            {
                var data = db.Notifications
                    .Where(x => x.Role == role &&
                           (role == "Admin" || x.UserId == userId))
                    .OrderByDescending(x => x.CreatedDate)
                    .ToList();

                return Ok(data);
            }
        }

        [HttpPost]
        [Route("notifications/read")]
        public IHttpActionResult MarkAsRead(int userId, string role)
        {
            using (var db = new ERationCardDBEntities())
            {
                var list = db.Notifications
                    .Where(x => x.Role == role &&
                           (role == "Admin" || x.UserId == userId))
                    .ToList();

                foreach (var item in list)
                {
                    item.IsRead = true;
                }

                db.SaveChanges();

                return Ok();
            }
        }


        [HttpPost]
        [Route("notifications/read-single")]
        public IHttpActionResult MarkSingleRead(Notification model)
        {
            try
            {
                using (var db = new ERationCardDBEntities())
                {
                    var notif = db.Notifications
                                  .FirstOrDefault(x => x.Id == model.Id);

                    if (notif == null)
                        return NotFound();

                    notif.IsRead = true;
                    db.SaveChanges();

                    return Ok();
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        [HttpPost]
        [Route("ai/question")]
        public IHttpActionResult AskAI(AIQuestionModel model)
        {
            try
            {
                using (var db = new ERationCardDBEntities())
                {
                    var app = db.RationCardApplications
                                .FirstOrDefault(x => x.ApplicationId == model.ApplicationId);

                    if (app == null)
                        return Ok("❌ Application not found");

                    string response = "";

                    // 🧠 AI LOGIC (RULE-BASED)
                    switch (model.Type)
                    {
                        case "status":

                            if (app.Status == "Pending")
                                response = "⏳ Your application is under process. Please wait for approval.";

                            else if (app.Status == "Approved")
                                response = "✅ Your application has been approved.";

                            else if (app.Status == "Rejected")
                                response = "❌ Your application was rejected.";

                            else
                                response = "ℹ️ Status not available.";

                            break;


                        case "reason":

                            if (app.Status == "Rejected")
                                response = "❌ Reason: " + (app.Remark ?? "No remark provided");

                            else
                                response = "ℹ️ Your application is not rejected.";

                            break;


                        case "next":

                            if (app.Status == "Pending")
                                response = "👉 Please wait. Admin will review your application.";

                            else if (app.Status == "Approved")
                                response = "🎉 Your ration card is approved. You can download it.";

                            else if (app.Status == "Rejected")
                                response = "⚠️ Please reapply with correct details.";

                            else
                                response = "ℹ️ No action required.";

                            break;


                        default:
                            response = "❓ Invalid question type";
                            break;
                    }

                    return Ok(response);
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpPost]
        [Route("ai/adminquestion")]
        public IHttpActionResult AskAIAdmin(AIQuestionModel model)
        {
            try
            {
                using (var db = new ERationCardDBEntities())
                {
                    var app = db.RationCardApplications
                                .FirstOrDefault(x => x.ApplicationId == model.ApplicationId);

                    if (app == null)
                        return Ok("❌ Application not found");

                    string status = (app.Status ?? "").Trim().ToLower();
                    string response = "";

                    switch (model.Type)
                    {
                        case "status":
                            response = $"📌 Status: {app.Status}";
                            break;

                        case "details":
                            response = $"📄 Application ID: {app.ApplicationId}\n" +
                                       $"Card Type: {app.CardType}\n" +
                                       $"Income: {app.AnnualIncome}\n" +
                                       $"Address: {app.Address}";
                            break;

                        case "decision":

                            if (status == "pending")
                            {
                                if (app.AnnualIncome < 100000)
                                    response = "✅ Suggestion: APPROVE (Low income)";

                                else
                                    response = "⚠️ Suggestion: VERIFY before approval";
                            }
                            else
                            {
                                response = $"ℹ️ Already {app.Status}";
                            }

                            break;

                        case "next":

                            if (status == "pending")
                                response = "👉 You can Approve or Reject this application.";

                            else if (status == "approved")
                                response = "✔️ No action needed.";

                            else if (status == "rejected")
                                response = "✔️ Already rejected.";

                            break;

                        default:
                            response = "❓ Invalid question";
                            break;
                    }

                    return Ok(response);
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpGet]
        [Route("dashboard-stats")]
        public IHttpActionResult GetDashboardStats()
        {
            try
            {
                using (var db = new ERationCardDBEntities())
                {
                    var totalApplications = db.RationCardApplications.Count();

                    var pendingCount = db.RationCardApplications
                        .Count(x => x.Status == "Pending");

                    var approvedCount = db.RationCardApplications
                        .Count(x => x.Status == "Approved");

                    var rejectedCount = db.RationCardApplications
                        .Count(x => x.Status == "Rejected");

                    return Ok(new
                    {
                        totalApplications = totalApplications,
                        pendingCount = pendingCount,
                        approvedCount = approvedCount,
                        rejectedCount = rejectedCount
                    });
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Error: " + ex.Message);
            }
        }

        [HttpGet]
        [Route("family/{applicationId}")]
        public IHttpActionResult GetFamilyMembers(int applicationId)
        {
            using (var db = new ERationCardDBEntities())
            {
                var members = db.FamilyMembers
                                .Where(m => m.ApplicationId == applicationId)
                                .Select(m => new {
                                    m.MemberId,
                                    m.MemberName,
                                    m.Age,
                                    m.Relation,
                                   // m.DocumentType
                                }).ToList();

                return Ok(members);
            }
        }
        [HttpGet]
        [Route("family/user/{userId}")]
        public IHttpActionResult GetFamilyMembersByUser(int userId)
        {
            using (var db = new ERationCardDBEntities())
            {
                var appId = db.RationCardApplications
                              .Where(a => a.UserId == userId)
                              .Select(a => a.ApplicationId)
                              .FirstOrDefault();

                var members = db.FamilyMembers
                                .Where(m => m.ApplicationId == appId)
                                .Select(m => new {
                                    m.MemberId,
                                    m.MemberName,
                                    m.Age,
                                    m.Relation,
                                    //m.DocumentType
                                }).ToList();

                return Ok(members);
            }
        }

        

    }
}