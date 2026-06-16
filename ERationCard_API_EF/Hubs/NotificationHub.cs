using Microsoft.AspNet.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

namespace ERationCard_API_EF.Hubs
{
    public class NotificationHub : Hub
    {
        public override Task OnConnected()
        {
            var userId = Context.QueryString["userId"];
            var role = Context.QueryString["role"];

            if (!string.IsNullOrEmpty(userId))
            {
                Groups.Add(Context.ConnectionId, userId);
            }

            if (role == "Admin")
            {
                Groups.Add(Context.ConnectionId, "Admin");
            }

            return base.OnConnected();
        }
    }
}