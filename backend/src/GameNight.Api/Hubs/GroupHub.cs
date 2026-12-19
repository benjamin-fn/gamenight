using GameNight.Api.Auth;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GameNight.Api.Hubs;

/// <summary>
/// The live connection between the browser and the server. SignalR normally uses a WebSocket, which stays
/// open in both directions, so the server can speak first. With plain HTTP every browser would have to
/// keep asking "has anything happened?".
/// </summary>
/// <remarks>
/// The hub only handles subscriptions. Writes go through the REST API, so there is one way to change data,
/// with one set of validation and error handling.
/// </remarks>
[Authorize]
public class GroupHub(GroupAccess access) : Hub
{
    /// <summary>
    /// Starts sending updates for a group to this connection. Being logged in is not enough: without the
    /// membership check, anyone who knows a group id could listen in.
    /// </summary>
    public async Task JoinGroup(Guid groupId)
    {
        if (!await access.IsMemberAsync(groupId, Context.User!.GetUserId(), Context.ConnectionAborted))
            throw new HubException("Group not found.");

        await Groups.AddToGroupAsync(Context.ConnectionId, ChannelName(groupId));
    }

    public Task LeaveGroup(Guid groupId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, ChannelName(groupId));

    public static string ChannelName(Guid groupId) => $"group:{groupId}";
}
