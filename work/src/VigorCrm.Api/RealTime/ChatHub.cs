using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace VigorCrm.Api.RealTime;

// Hub simple : broadcast aux membres d'un "canal" logique (ex: interaction:{GUID} ou group:{GUID})
[Authorize]
public class ChatHub : Hub
{
    public async Task JoinChannel(string channel)
        => await Groups.AddToGroupAsync(Context.ConnectionId, channel);

    public async Task LeaveChannel(string channel)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, channel);

    // Permet au serveur (après création Message) de notifier les clients
    // Méthode utilitaire : Clients.Group(channel).SendAsync("messageCreated", payload)
}
