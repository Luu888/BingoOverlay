namespace BingoOverlay.Services;

public enum RacePhase
{
    Idle,
    Joining,
    Countdown,
    Racing,
    Finished
}

public record RacerView(
    int Lane,
    string Name,
    string? Avatar,
    int Candy,
    int Color,
    double Progress,
    int Place,
    bool Boosted,
    string? Effect);

public record RaceState(
    string Phase,
    bool Demo,
    int RemainingMs,
    int JoinedCount,
    string JoinCommand,
    string BoostCommand,
    bool BoostEnabled,
    IReadOnlyList<RacerView> Racers);

public enum RaceOpenResult
{
    Opened,
    Busy,
    Cooldown
}

public record RaceChatter(
    string Id,
    string Name,
    bool IsBroadcaster,
    bool IsModerator,
    bool IsVip,
    bool IsSubscriber);

public record RaceRules(
    string JoinCommand,
    string BoostCommand,
    bool BoostEnabled,
    int BoostCooldownSeconds,
    int JoinSeconds,
    int RaceSeconds,
    int MaxRacers,
    bool AnnounceInChat);

public record RaceStanding(string UserId, string Name, int Place);

public record RaceTick(
    RaceState State,
    bool Aborted,
    bool Announce,
    IReadOnlyList<string>? AvatarUserIds,
    IReadOnlyList<RaceStanding>? Results);
