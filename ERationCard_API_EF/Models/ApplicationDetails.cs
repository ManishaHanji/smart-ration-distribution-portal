using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ERationCard_API_EF.Models
{
    public class ApplicationDetails
    {
        public int ApplicationId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string CardType { get; set; }
        public int FamilyMembers { get; set; }
        public decimal? AnnualIncome { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public string Remark { get; set; }
        public List<MemberModel> Members { get; set; }

        public List<GrainModel> Grains { get; set; }
    }

    public class MemberModel
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; }
        public int Age { get; set; }
        public string Relation { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
    }

    public class GrainModel
    {
        public int EntitlementId { get; set; }

        public string GrainName { get; set; }

        public string Unit { get; set; }

        public decimal MonthlyQuota { get; set; }

    }
}