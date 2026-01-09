using System;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class Game : GameWindow
{
    private readonly InputController _input = new();
    private readonly EngineTime _time = new();
    private readonly GameConfig _config;
    private readonly BlockInteractionController _blockInteraction;
    private readonly DebugOverlayRenderer _debugOverlay = new();
    private readonly SheepWave _sheepWave = new(radius: 12f, durationSeconds: 6f);

    // Edge-triggered key handling for the surprise feature.
    private bool _wasSheepKeyDown;

    private Renderer? _renderer;
    private World? _world;
    private PlayerController? _player;

    private RaycastHit? _currentTarget;

    private Matrix4 _projection;

    /*
     * Mouse look model:
     * - OpenTK's MouseState.Delta is measured in pixels since last frame (not time-based).
     * - Convert pixels/frame -> degrees/frame by multiplying with (degrees/second/pixel) * dt.
     * This applies dt exactly once and produces frame-rate independent rotation speed.
     */

    private string _baseTitle = "Voxel Prototype";

    public Game(GameWindowSettings gameWindowSettings, NativeWindowSettings nativeWindowSettings, GameConfig config) : base(gameWindowSettings, nativeWindowSettings)
    {
        _config = config;
        _blockInteraction = new BlockInteractionController(config.BlockInteractionsPerSecond);

        if (!string.IsNullOrWhiteSpace(nativeWindowSettings.Title))
            _baseTitle = nativeWindowSettings.Title;

        VSync = VSyncMode.On;
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        GL.ClearColor(0.53f, 0.8f, 0.92f, 1.0f);
        GL.Enable(EnableCap.DepthTest);

        // Initialize engine systems
        _renderer = new Renderer();
        _renderer.Initialize();

        _debugOverlay.Initialize();

        _world = new World(_renderer);
        _player = new PlayerController(new Vector3(8.0f, 10.0f, 8.0f), _world);

        CursorState = CursorState.Grabbed;

        UpdateProjection(Size.X, Size.Y);
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        GL.Viewport(0, 0, Size.X, Size.Y);
        _renderer?.Resize(Size.X, Size.Y);

        UpdateProjection(Size.X, Size.Y);
    }

    private void UpdateProjection(int width, int height)
    {
        float aspect = MathF.Max(0.1f, width / (float)MathF.Max(1, height));
        _projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(70f), aspect, 0.1f, 1000f);
        _debugOverlay.Resize(width, height);
        _debugOverlay.SetProjection(_projection);
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);

        _time.Advance(args.Time);
        float dt = _time.DeltaSeconds;
        _blockInteraction.Update(dt);

        _input.Update(KeyboardState, MouseState);
        if (_input.ShouldClose)
            Close();

        if (_player is null || _world is null)
            return;

        // Surprise feature trigger: press 'F' to fire a "sheep wave" at the player's feet.
        var kb = _input.KeyboardState;
        bool sheepKeyDown = kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.F);
        if (sheepKeyDown && !_wasSheepKeyDown)
        {
            _sheepWave.Start(_player.Camera.Position);
        }
        _wasSheepKeyDown = sheepKeyDown;

        // Update the wave (time-based).
        _sheepWave.Update(dt, _world);

        // Camera mouse look: degrees/sec/pixel * pixels * seconds -> degrees
        var camera = _player.Camera;
        camera.Rotate(
            -_input.MouseDeltaY * _config.MouseDegreesPerSecondPerPixel * dt,
            -_input.MouseDeltaX * _config.MouseDegreesPerSecondPerPixel * dt);

        // Player movement and world interaction
        _player.Update(dt, _input);

        // Aiming target for highlight/outline (always updated, FPS-independent)
        _currentTarget = Raycaster.RaycastWorld(camera.Position, camera.Forward, _world, _config.InteractionRange);

        // Break/place blocks
        // Rate limiting is time-based (seconds), not frame-based (no FPS dependence).
        if ((_input.LeftMousePressed || _input.RightMousePressed) && _blockInteraction.TryConsume())
        {
            var hit = _currentTarget;
            if (hit != null)
            {
                if (_input.LeftMousePressed)
                {
                    _world.SetBlock(hit.Value.Position, BlockType.Air);
                }
                else
                {
                    var placePos = hit.Value.Position - hit.Value.Normal;
                    _world.SetBlock(placePos, BlockType.Dirt);
                }
            }
        }

        // FPS in window title (updates at EngineTime interval)
        if (_time.FramesPerSecond > 0)
            Title = $"{_baseTitle} — FPS: {_time.FramesPerSecond}";
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        if (_renderer is null || _world is null || _player is null)
            return;

        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        _renderer.Render(_world, _player.Camera);

        // Debug aiming aids (rendered after world, without affecting world transforms)
        _debugOverlay.RenderBlockOutline(_config, _world, _player.Camera, _currentTarget);
        _debugOverlay.RenderCrosshair(_config);

        SwapBuffers();
    }

    protected override void OnUnload()
    {
        base.OnUnload();
        _renderer?.Dispose();
        _world?.Dispose();
        _debugOverlay.Dispose();
    }
}