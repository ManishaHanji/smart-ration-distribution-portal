using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ERationCard_API_EF.Models
{
    public class EntitlementModel
    {
        public int EntitlementId { get; set; }
        public string GrainName { get; set; }
        public string Unit { get; set; }
        public decimal? MonthlyQuota { get; set; }
        public DateTime? CreatedDate { get; set; }
    }
}