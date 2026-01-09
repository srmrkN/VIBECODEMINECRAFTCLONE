using System;

namespace NewOpenGLProject;

public sealed class EngineTime
{
    private const float MaxDeltaSeconds = 0.1f; // prevent huge jumps on alt-tab/breakpoints

    public float DeltaSeconds { get; private set; }
    public double TotalSeconds { get; private set; }

    // FPS diagnostics
    public int FramesPerSecond { get; private set; }

    private double _fpsAccumSeconds;
    private int _fpsFrameCount;

    public EngineTime()
    {
        DeltaSeconds = 0;
        TotalSeconds = 0;
    }

    public void Advance(double deltaSeconds)
    {
        // OpenTK provides args.Time in seconds.
        float dt = (float)deltaSeconds;
        if (dt < 0) dt = 0;
        if (dt > MaxDeltaSeconds) dt = MaxDeltaSeconds;

        DeltaSeconds = dt;
        TotalSeconds += dt;

        // FPS: count frames over a measured interval, then publish integer FPS.
        _fpsAccumSeconds += dt;
        _fpsFrameCount++;

        const double fpsUpdateIntervalSeconds = 0.5;
        if (_fpsAccumSeconds >= fpsUpdateIntervalSeconds)
        {
            FramesPerSecond = (int)Math.Round(_fpsFrameCount / _fpsAccumSeconds);
            _fpsAccumSeconds = 0;
            _fpsFrameCount = 0;
        }
    }
}

