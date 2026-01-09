namespace NewOpenGLProject;

public sealed class BlockInteractionController
{
    private readonly float _cooldownSeconds;
    private float _timeUntilNext;

    public BlockInteractionController(float interactionsPerSecond)
    {
        _cooldownSeconds = interactionsPerSecond <= 0 ? 0 : 1.0f / interactionsPerSecond;
        _timeUntilNext = 0;
    }

    public void Update(float deltaSeconds)
    {
        if (_timeUntilNext > 0)
            _timeUntilNext = MathF.Max(0, _timeUntilNext - deltaSeconds);
    }

    public bool TryConsume()
    {
        if (_cooldownSeconds <= 0)
            return true;

        if (_timeUntilNext > 0)
            return false;

        _timeUntilNext = _cooldownSeconds;
        return true;
    }
}

