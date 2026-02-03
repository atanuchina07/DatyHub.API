using API.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.SignalR
{
    /// <summary>
    /// this hub is created for online and ofline status
    /// </summary>
    [Authorize]
    public class PresenceHub : Hub
    {
        private readonly ILogger<PresenceHub> _logger;

        public PresenceHub(ILogger<PresenceHub> logger)
        {
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            try
            {
                _logger.LogInformation("OnConnectedAsync start. ConnectionId: {ConnectionId}", Context.ConnectionId);

                // Dump claims to help debugging
                if (Context.User?.Identity?.IsAuthenticated == true)
                {
                    var claims = Context.User.Claims.Select(c => $"{c.Type}:{c.Value}");
                    _logger.LogInformation("Claims for connection {ConnectionId}: {Claims}", Context.ConnectionId, string.Join(", ", claims));
                }
                else
                {
                    _logger.LogWarning("Context.User is null or not authenticated for connection {ConnectionId}", Context.ConnectionId);
                }

                // Safely get username from claims (don't throw)
                string? username;
                try
                {
                    username = Context.User?.GetUserAsync(); // your method returns string synchronously
                    if (string.IsNullOrEmpty(username))
                    {
                        _logger.LogWarning("Username is null or empty for connection {ConnectionId}", Context.ConnectionId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "GetUserAsync threw for connection {ConnectionId}. Treating username as null.", Context.ConnectionId);
                    username = null;
                }

                // Only send to others if we have a username
                if (!string.IsNullOrEmpty(username))
                {
                    await Clients.Others.SendAsync("UserIsOnline", username);
                    _logger.LogInformation("Sent UserIsOnline for {Username}", username);
                }
                else
                {
                    _logger.LogWarning("Not sending UserIsOnline because username is null/empty for connection {ConnectionId}", Context.ConnectionId);
                }
            }
            catch (Exception ex)
            {
                // Log full exception — DO NOT rethrow here (rethrow would close connection with error)
                _logger.LogError(ex, "Unhandled exception in PresenceHub.OnConnectedAsync for connection {ConnectionId}", Context.ConnectionId);
            }

            // call base AFTER handling to keep default behaviour
            await base.OnConnectedAsync();
            _logger.LogInformation("OnConnectedAsync finished for connection {ConnectionId}", Context.ConnectionId);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            try
            {
                var username = Context.User?.GetUserAsync();
                _logger.LogInformation("OnDisconnectedAsync for {Username} (connection {ConnectionId})", username, Context.ConnectionId);

                if (!string.IsNullOrEmpty(username))
                {
                    await Clients.Others.SendAsync("UserIsOffline", username);
                    _logger.LogInformation("Sent UserIsOffline for {Username}", username);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in PresenceHub.OnDisconnectedAsync for connection {ConnectionId}", Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
