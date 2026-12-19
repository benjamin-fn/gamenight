using Microsoft.AspNetCore.SignalR;

namespace GameNight.Api.Hubs;

public record MatchLoggedEvent(Guid GroupId, Guid GameId, long MatchId, string Summary);

public record TournamentUpdatedEvent(Guid GroupId, Guid TournamentId);

public record GroupChangedEvent(Guid GroupId);

/// <summary>Sends events to everyone who is looking at a group. Hides the hub details from the services.</summary>
/// <remarks>
/// The events say what changed but do not carry new leaderboards. Each browser refetches the views it has
/// open through the normal API. That costs an extra request, but it means one code path for reading data,
/// the same access checks, and no risk that a late message overwrites newer numbers.
///
/// Always call this after the transaction has committed. Otherwise a fast browser could refetch before the
/// new data is visible. No CancellationToken is passed on purpose: if the person who logged the match
/// closes the tab, everyone else should still get the update.
/// </remarks>
public class GroupNotifier(IHubContext<GroupHub> hub)
{
    public Task MatchLoggedAsync(MatchLoggedEvent e) => SendAsync(e.GroupId, "MatchLogged", e);

    public Task TournamentUpdatedAsync(TournamentUpdatedEvent e) => SendAsync(e.GroupId, "TournamentUpdated", e);

    public Task GroupChangedAsync(Guid groupId) => SendAsync(groupId, "GroupChanged", new GroupChangedEvent(groupId));

    private Task SendAsync(Guid groupId, string eventName, object payload) =>
        hub.Clients.Group(GroupHub.ChannelName(groupId)).SendAsync(eventName, payload);
}
