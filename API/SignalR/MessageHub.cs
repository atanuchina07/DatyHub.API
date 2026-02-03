using API.Extensions;
using API.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using System.Text.RegularExpressions;

namespace API.SignalR
{
    public class MessageHub(IMessageRepository _messages) : Hub
    {
        public override async Task OnConnectedAsync()

        {
            var httpContext = Context.GetHttpContext();

            string otherUser = httpContext?.Request.Query["userId"].ToString() ?? throw new HubException("Other user not found");
            var groupName = GetGroupName(GetUserId(), otherUser);

            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            var messages = await _messages.GetMessageThread(GetUserId(), otherUser);

            await Clients.Group(groupName).SendAsync("ReadMessageThread", messages);


        }
        public override async Task OnDisconnectedAsync(Exception? ex) {
             await base.OnDisconnectedAsync(ex);
        }


        private string GetGroupName(string currentUser, string otherUser)
        {
            var comparedName = string.CompareOrdinal(currentUser, otherUser) < 0;

            return comparedName ? $"{currentUser} - {otherUser}" : $"{otherUser} - {currentUser}";
        }

        private string GetUserId()
        {
            return Context?.User?.GetUsername() ?? throw new Exception("Can not get Username");
        }
    }
}
