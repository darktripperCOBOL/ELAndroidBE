using Microsoft.AspNetCore.SignalR;

namespace LiveListsServer.Hubs;

public class ShoppingListHub : Hub
{
    public async Task JoinList(string listKey)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, listKey);
    }

    public async Task LeaveList(string listKey)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, listKey);
    }

    public async Task NotifyItemAdded(string listKey, Guid clientId, string text)
    {
        await Clients.OthersInGroup(listKey).SendAsync("ItemAdded", clientId, text);
    }

    public async Task NotifyItemToggled(string listKey, Guid clientId, bool isChecked)
    {
        await Clients.OthersInGroup(listKey).SendAsync("ItemToggled", clientId, isChecked);
    }

    public async Task NotifyItemRemoved(string listKey, Guid clientId)
    {
        await Clients.OthersInGroup(listKey).SendAsync("ItemRemoved", clientId);
    }

    public async Task NotifyListCleared(string listKey)
    {
        await Clients.OthersInGroup(listKey).SendAsync("ListCleared");
    }
}
