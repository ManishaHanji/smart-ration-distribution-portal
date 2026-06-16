using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ERationCard_API_EF.Models
{
    public class UpdateStatusModel
    {
        public int ApplicationId { get; set; }
        public string Status { get; set; }
        public string Remark { get; set; }
    }
}