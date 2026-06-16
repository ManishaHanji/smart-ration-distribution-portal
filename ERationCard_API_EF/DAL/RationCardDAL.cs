using ERationCard_API_EF.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Xml.Linq;


namespace ERationCard_API_EF.DAL
{
    public class RationCardDAL
    {
        ERationCardDBEntities db = new ERationCardDBEntities();

        // APPLY RATION CARD
        public string ApplyRationCardWithDocuments(HttpContext context)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var request = context.Request;

                    int userId = Convert.ToInt32(request.Form["UserId"]);
                    string cardType = request.Form["CardType"];

                    // 🔍 Duplicate check
                    var existingApp = db.RationCardApplications
                                        .FirstOrDefault(x => x.UserId == userId);

                    if (existingApp != null)
                    {
                        transaction.Rollback();
                        return "Duplicate: You have already submitted application using this user. Kindly check application status.";
                    }

                    int familyMembers = Convert.ToInt32(request.Form["FamilyMembers"]);
                    decimal annualIncome = Convert.ToDecimal(request.Form["AnnualIncome"]);
                    string address = request.Form["Address"];

                    // Call stored procedure and get ApplicationId
                    var result = db.sp_ApplyRationCard(userId, cardType, familyMembers, annualIncome, address).FirstOrDefault();
                    int applicationId = result.HasValue ? Convert.ToInt32(result.Value) : 0;

                    int index = 0;
                    while (request.Form[$"Members[{index}].MemberName"] != null)
                    {
                        string memberName = request.Form[$"Members[{index}].MemberName"];
                        int age = Convert.ToInt32(request.Form[$"Members[{index}].Age"]);
                        string relation = request.Form[$"Members[{index}].Relation"];

                        var member = new FamilyMember
                        {
                            ApplicationId = applicationId,
                            MemberName = memberName,
                            Age = age,
                            Relation = relation
                        };

                        db.FamilyMembers.Add(member);
                        db.SaveChanges();

                        var file = request.Files[$"Members[{index}].File"];
                        if (file != null && file.ContentLength > 0)
                        {
                            string uploadsFolder = context.Server.MapPath("~/Uploads/");
                            if (!Directory.Exists(uploadsFolder))
                                Directory.CreateDirectory(uploadsFolder);

                            string fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                            string fullPath = Path.Combine(uploadsFolder, fileName);
                            file.SaveAs(fullPath);

                            var doc = new Document
                            {
                                ApplicationId = applicationId,
                                MemberId = member.MemberId,
                                DocumentType = request.Form[$"Members[{index}].DocumentType"],
                                FileName = fileName,
                                FilePath = "/Uploads/" + fileName
                            };

                            db.Documents.Add(doc);
                            db.SaveChanges();
                        }

                        index++;
                    }

                    transaction.Commit();
                    return "Application Submitted Successfully";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return "Error Occurred: " + ex.Message;
                }
            }
        }



        // GET APPLICATIONS BY USER
        public List<ApplicationDetails> GetApplicationsByUser(int userId)
        {
            return db.sp_GetApplicationsByUser(userId)
                .Select(x => new ApplicationDetails
                {
                    ApplicationId = x.ApplicationId,
                    UserId = x.UserId,
                    CardType = x.CardType,
                    AnnualIncome = x.AnnualIncome,
                    Address = x.Address,
                    Status = x.Status,
                    Remark = x.Remark
                }).ToList();
        }


        // GET APPLICATION DETAILS
        public ApplicationDetails GetApplicationById(int id)
        {

            using (var conn = db.Database.Connection)
            {
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "sp_GetApplicationDetails";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@ApplicationId", id));

                using (var reader = cmd.ExecuteReader())
                {
                    // First result set: Application
                    var app = ((IObjectContextAdapter)db)
                        .ObjectContext
                        .Translate<ApplicationDetails>(reader).FirstOrDefault();

                    // Move to next result set
                    reader.NextResult();
                    app.Members = ((IObjectContextAdapter)db)
                        .ObjectContext
                        .Translate<MemberModel>(reader).ToList();

                    // Next result set
                    reader.NextResult();
                    app.Grains = ((IObjectContextAdapter)db)
                        .ObjectContext
                        .Translate<GrainModel>(reader).ToList();

                    return app;
                }
            }

        }


        // UPDATE STATUS
        public string UpdateApplicationStatus(int applicationId, string status, string remark)
        {
            db.sp_UpdateApplicationStatus(applicationId, status, remark);
            db.SaveChanges();

            return "Status Updated Successfully";
        }


        // GET ALL APPLICATIONS (AR)
        public List<ApplicationDetails> getAllApplicationsAR(int userId)
        {
            return db.sp_GetApplicationsByUserAR(userId)
                .Select(x => new ApplicationDetails
                {
                    ApplicationId = x.ApplicationId,
                    UserId = x.UserId,
                    CardType = x.CardType,
                    AnnualIncome = x.AnnualIncome,
                    Address = x.Address,
                    Status = x.Status,
                    Remark = x.Remark
                }).ToList();
        }


        // DELETE APPLICATION
        public string DeleteApplication(int applicationId)
        {
            var result = db.sp_DeleteApplication(applicationId).FirstOrDefault();
            return result;
        }


        // GET ENTITLEMENTS
        public List<EntitlementModel> GetEntitlementByApplication(int applicationId)
        {
            return db.sp_GetEntitlementByApplication(applicationId)
                .Select(x => new EntitlementModel
                {
                    EntitlementId = x.EntitlementId,
                    GrainName = x.GrainName,
                    Unit = x.Unit,
                    MonthlyQuota = x.MonthlyQuota,
                    CreatedDate = x.CreatedDate
                }).ToList();
        }

        public string UpdateRationCardWithDocuments(int applicationId, HttpContext context)
        {
            using (var db = new ERationCardDBEntities())
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var request = context.Request;

                    // 1️⃣ Update main application
                    var app = db.RationCardApplications.FirstOrDefault(a => a.ApplicationId == applicationId);
                    if (app == null) return "Application not found";

                    app.CardType = request.Form["CardType"];
                    app.AnnualIncome = Convert.ToDecimal(request.Form["AnnualIncome"]);
                    app.Address = request.Form["Address"];
                    app.Status = "Pending";
                    app.Remark = "";

                    db.SaveChanges();

                    // 2️⃣ Handle Members
                    int index = 0;
                    var updatedMemberIds = new List<int>();

                    while (request.Form[$"Members[{index}].MemberName"] != null)
                    {
                        string memberIdValue = request.Form[$"Members[{index}].MemberId"];
                        FamilyMember member;

                        if (!string.IsNullOrEmpty(memberIdValue))
                        {
                            int memberId = Convert.ToInt32(memberIdValue);

                            member = db.FamilyMembers.FirstOrDefault(m => m.MemberId == memberId);

                            if (member != null)
                            {
                                member.MemberName = request.Form[$"Members[{index}].MemberName"];
                                member.Age = Convert.ToInt32(request.Form[$"Members[{index}].Age"]);
                                member.Relation = request.Form[$"Members[{index}].Relation"];

                                updatedMemberIds.Add(memberId);
                            }
                        }
                        else
                        {
                            member = new FamilyMember
                            {
                                ApplicationId = applicationId,
                                MemberName = request.Form[$"Members[{index}].MemberName"],
                                Age = Convert.ToInt32(request.Form[$"Members[{index}].Age"]),
                                Relation = request.Form[$"Members[{index}].Relation"]
                            };

                            db.FamilyMembers.Add(member);
                            db.SaveChanges();

                            updatedMemberIds.Add(member.MemberId);
                        }

                        // 3️⃣ Handle Documents
                        var file = request.Files[$"Members[{index}].File"];

                        if (file != null && file.ContentLength > 0)
                        {
                            string uploadsFolder = context.Server.MapPath("~/Uploads/");

                            if (!Directory.Exists(uploadsFolder))
                                Directory.CreateDirectory(uploadsFolder);

                            string fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                            string fullPath = Path.Combine(uploadsFolder, fileName);

                            file.SaveAs(fullPath);

                            // Remove old documents
                            var oldDocs = db.Documents.Where(d => d.MemberId == member.MemberId).ToList();
                            db.Documents.RemoveRange(oldDocs);
                            db.SaveChanges();

                            // Add new document
                            var doc = new Document
                            {
                                ApplicationId = applicationId,
                                MemberId = member.MemberId,
                                DocumentType = request.Form[$"Members[{index}].DocumentType"],
                                FileName = fileName,
                                FilePath = "/Uploads/" + fileName
                            };

                            db.Documents.Add(doc);
                        }

                        index++;
                    }

                    // 4️⃣ Delete removed members (FIRST delete their documents)
                    var toDelete = db.FamilyMembers
                                     .Where(m => m.ApplicationId == applicationId &&
                                                 !updatedMemberIds.Contains(m.MemberId))
                                     .ToList();

                    foreach (var member in toDelete)
                    {
                        var docs = db.Documents.Where(d => d.MemberId == member.MemberId).ToList();
                        db.Documents.RemoveRange(docs);
                    }

                    db.FamilyMembers.RemoveRange(toDelete);

                    db.SaveChanges();

                    // 5️⃣ Update Family Member Count
                    int memberCount = db.FamilyMembers
                                        .Count(m => m.ApplicationId == applicationId);

                    app.FamilyMembers = memberCount;

                    db.SaveChanges();

                    transaction.Commit();

                    return "Application Updated Successfully";
                }
                catch
                {
                    transaction.Rollback();
                    return "Error Occurred";
                }
            }
        }

        
    }
}