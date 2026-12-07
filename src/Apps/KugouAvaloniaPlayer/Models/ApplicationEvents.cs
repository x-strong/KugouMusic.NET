namespace KugouAvaloniaPlayer.Models;

public sealed record AuthStateChangedEvent(bool IsLoggedIn);

public sealed record PlaylistCollectionChangedEvent(
    PlaylistChangeKind Kind,
    string? PlaylistId = null,
    int CountDelta = 0);

public sealed record SongLocateRequest(long LocalTrackId, long Sequence);

public enum PlaylistChangeKind
{
    Created,
    Deleted,
    Renamed,
    SongsChanged,
    FullRefreshRequired
}
