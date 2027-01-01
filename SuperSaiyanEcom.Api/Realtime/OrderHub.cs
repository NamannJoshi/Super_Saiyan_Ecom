using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SuperSaiyanEcom.Api.Extensions;

namespace SuperSaiyanEcom.Api.Realtime;

// Server-to-browser only: clients can't call anything here.
[Authorize]
public class OrderHub : Hub
{
  public const string AdminsGroup = "admins";

  public override async Task OnConnectedAsync()
  {
    if (this.Context.User?.IsAdmin() == true)
      await this.Groups.AddToGroupAsync(this.Context.ConnectionId, AdminsGroup);

    await base.OnConnectedAsync();
  }
}

// Clients.User(id) uses this. The default reads the NameIdentifier claim; our tokens carry "sub".
public class SubjectUserIdProvider : IUserIdProvider
{
  public string? GetUserId(HubConnectionContext connection) =>
    connection.User.TryGetUserId(out var id) ? id.ToString() : null;
}
