namespace BingoOverlay.Services;

public class RaceRuntime
{
    public const int CountdownMs = 3000;
    public const int PodiumMs = 12000;
    private const int AfterWinnerMs = 6000;
    private const int BoostMs = 1000;
    private const int NoticeGapSeconds = 30;
    private const int MaxJoined = 500;
    private const int CandyKinds = 6;

    private sealed class Racer
    {
        public required string UserId { get; init; }
        public required string Name { get; init; }
        public string? Avatar { get; set; }
        public int Lane { get; set; }
        public int Candy { get; set; }
        public int Color { get; set; }
        public double Progress { get; set; }
        public double Pace { get; set; } = 1;
        public string? Effect { get; set; }
        public DateTime NextPaceAt { get; set; }
        public DateTime BoostUntil { get; set; }
        public DateTime NextBoostAt { get; set; }
        public int Place { get; set; }
    }

    private readonly object _gate = new();
    private readonly Random _random;
    private readonly List<Racer> _racers = [];

    private RacePhase _phase = RacePhase.Idle;
    private RaceRules _rules = new("!jade", "!go", true, 3, 30, 25, 10, true);
    private bool _demo;
    private DateTime _phaseEndsAt;
    private DateTime _lastTick;
    private DateTime? _winnerAt;
    private DateTime? _openedAt;
    private DateTime _noticeAt;

    public RaceRuntime() : this(Random.Shared)
    {
    }

    public RaceRuntime(Random random)
    {
        _random = random;
    }

    public RaceOpenResult TryOpen(RaceRules rules, bool demo, DateTime now, TimeSpan cooldown = default)
    {
        lock (_gate)
        {
            var free = _phase is RacePhase.Idle or RacePhase.Finished || (_demo && !demo);

            if (!free)
                return RaceOpenResult.Busy;

            if (!demo && CooldownLeftUnlocked(cooldown, now) > TimeSpan.Zero)
                return RaceOpenResult.Cooldown;

            if (!demo)
                _openedAt = now;

            _rules = rules;
            _demo = demo;
            _winnerAt = null;
            _racers.Clear();
            _phase = RacePhase.Joining;
            _phaseEndsAt = demo ? now : now.AddSeconds(rules.JoinSeconds);

            if (demo)
            {
                string[] bots = ["Landrynka", "Toffik", "Miętus", "Żelek", "Krówka", "Lizaczek", "Pianka", "Draża"];

                foreach (var bot in bots.Take(rules.MaxRacers))
                    _racers.Add(new Racer { UserId = $"demo-{bot}", Name = bot });
            }

            return RaceOpenResult.Opened;
        }
    }

    public TimeSpan CooldownLeft(TimeSpan cooldown, DateTime now)
    {
        lock (_gate)
            return CooldownLeftUnlocked(cooldown, now);
    }

    public bool TryClaimNotice(DateTime now)
    {
        lock (_gate)
        {
            if (now < _noticeAt.AddSeconds(NoticeGapSeconds))
                return false;

            _noticeAt = now;

            return true;
        }
    }

    private TimeSpan CooldownLeftUnlocked(TimeSpan cooldown, DateTime now)
    {
        var left = _openedAt == null ? TimeSpan.Zero : _openedAt.Value + cooldown - now;

        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public bool TryJoin(string userId, string name)
    {
        lock (_gate)
        {
            if (_phase != RacePhase.Joining || _demo || _racers.Count >= MaxJoined
                || _racers.Any(x => x.UserId == userId))
                return false;

            _racers.Add(new Racer { UserId = userId, Name = name });

            return true;
        }
    }

    public bool TryBoost(string userId, DateTime now)
    {
        lock (_gate)
        {
            if (_phase != RacePhase.Racing || !_rules.BoostEnabled)
                return false;

            var racer = _racers.FirstOrDefault(x => x.UserId == userId);

            return racer != null && Boost(racer, now);
        }
    }

    public bool Cancel()
    {
        lock (_gate)
        {
            if (_phase == RacePhase.Idle)
                return false;

            _phase = RacePhase.Idle;
            _racers.Clear();

            return true;
        }
    }

    public (string JoinCommand, string BoostCommand)? ActiveCommands
    {
        get
        {
            lock (_gate)
                return _phase == RacePhase.Idle ? null : (_rules.JoinCommand, _rules.BoostCommand);
        }
    }

    public void SetAvatars(IReadOnlyDictionary<string, string> avatars)
    {
        lock (_gate)
        {
            foreach (var racer in _racers)
            {
                if (avatars.TryGetValue(racer.UserId, out var url))
                    racer.Avatar = url;
            }
        }
    }

    public RaceState Snapshot(DateTime now)
    {
        lock (_gate)
            return BuildState(now);
    }

    public RaceTick? Tick(DateTime now)
    {
        lock (_gate)
        {
            if (_phase == RacePhase.Idle)
                return null;

            var aborted = false;
            IReadOnlyList<string>? avatarIds = null;
            IReadOnlyList<RaceStanding>? results = null;
            var announce = _rules.AnnounceInChat && !_demo;

            switch (_phase)
            {
                case RacePhase.Joining when now >= _phaseEndsAt:
                    if (_racers.Count == 0)
                    {
                        aborted = true;
                        _phase = RacePhase.Idle;
                        _racers.Clear();
                        break;
                    }

                    LineUp();
                    _phase = RacePhase.Countdown;
                    _phaseEndsAt = now.AddMilliseconds(CountdownMs);

                    if (!_demo)
                        avatarIds = _racers.Select(x => x.UserId).ToList();

                    break;

                case RacePhase.Countdown when now >= _phaseEndsAt:
                    _phase = RacePhase.Racing;
                    _lastTick = now;
                    break;

                case RacePhase.Racing:
                    if (Advance(now))
                    {
                        _phase = RacePhase.Finished;
                        _phaseEndsAt = now.AddMilliseconds(PodiumMs);

                        if (!_demo)
                            results = _racers
                                .OrderBy(x => x.Place)
                                .Select(x => new RaceStanding(x.UserId, x.Name, x.Place))
                                .ToList();
                    }

                    break;

                case RacePhase.Finished when now >= _phaseEndsAt:
                    _phase = RacePhase.Idle;
                    _racers.Clear();
                    break;
            }

            return new RaceTick(BuildState(now), aborted, announce, avatarIds, results);
        }
    }

    private void LineUp()
    {
        var chosen = _racers.OrderBy(_ => _random.Next()).Take(_rules.MaxRacers).ToList();
        var colors = Enumerable.Range(0, 12).OrderBy(_ => _random.Next()).ToList();
        var candyOffset = _random.Next(CandyKinds);

        _racers.Clear();

        for (var i = 0; i < chosen.Count; i++)
        {
            chosen[i].Lane = i;
            chosen[i].Color = colors[i];
            chosen[i].Candy = (candyOffset + i) % CandyKinds;
            _racers.Add(chosen[i]);
        }
    }

    private bool Boost(Racer racer, DateTime now)
    {
        if (racer.Place > 0 || now < racer.NextBoostAt)
            return false;

        racer.BoostUntil = now.AddMilliseconds(BoostMs);
        racer.NextBoostAt = now.AddSeconds(_rules.BoostCooldownSeconds);

        return true;
    }

    private bool Advance(DateTime now)
    {
        var seconds = Math.Clamp((now - _lastTick).TotalSeconds, 0, 0.5);
        _lastTick = now;

        var baseSpeed = 1.0 / _rules.RaceSeconds;
        var arrived = new List<(Racer Racer, double Overshoot)>();

        foreach (var racer in _racers.Where(x => x.Place == 0))
        {
            if (now >= racer.NextPaceAt)
                ChangePace(racer, now);

            if (_demo && _rules.BoostEnabled && _random.NextDouble() < 0.04)
                Boost(racer, now);

            racer.Progress += baseSpeed * racer.Pace * seconds;

            if (racer.Progress >= 1)
                arrived.Add((racer, racer.Progress - 1));
        }

        var place = _racers.Count(x => x.Place > 0);

        foreach (var (racer, _) in arrived.OrderByDescending(x => x.Overshoot))
        {
            racer.Place = ++place;
            racer.Progress = 1;
            racer.Effect = null;
            _winnerAt ??= now;
        }

        var timedOut = _winnerAt != null && now >= _winnerAt.Value.AddMilliseconds(AfterWinnerMs);

        if (place < _racers.Count && !timedOut)
            return false;

        foreach (var racer in _racers.Where(x => x.Place == 0).OrderByDescending(x => x.Progress))
        {
            racer.Place = ++place;
            racer.Effect = null;
        }

        return true;
    }

    private void ChangePace(Racer racer, DateTime now)
    {
        var roll = _random.NextDouble();

        if (roll < 0.08)
        {
            racer.Effect = "caramel";
            racer.Pace = 0.35;
        }
        else if (roll < 0.16)
        {
            racer.Effect = "fizz";
            racer.Pace = 1.9;
        }
        else
        {
            racer.Effect = null;
            racer.Pace = 0.6 + _random.NextDouble() * 0.8;
        }

        racer.NextPaceAt = now.AddMilliseconds(900 + _random.Next(900));
    }

    private RaceState BuildState(DateTime now)
    {
        var remaining = _phase is RacePhase.Joining or RacePhase.Countdown
            ? (int)Math.Max(0, (_phaseEndsAt - now).TotalMilliseconds)
            : 0;

        var racing = _phase == RacePhase.Racing;

        var racers = _racers
            .Select(x => new RacerView(
                x.Lane,
                x.Name,
                x.Avatar,
                x.Candy,
                x.Color,
                Math.Round(x.Progress, 4),
                x.Place,
                racing && x.Place == 0 && now < x.BoostUntil,
                racing ? x.Effect : null))
            .ToList();

        if (_phase == RacePhase.Joining)
            racers = racers.TakeLast(30).ToList();

        return new RaceState(
            _phase.ToString().ToLowerInvariant(),
            _demo,
            remaining,
            _racers.Count,
            _rules.JoinCommand,
            _rules.BoostCommand,
            _rules.BoostEnabled,
            racers);
    }
}
