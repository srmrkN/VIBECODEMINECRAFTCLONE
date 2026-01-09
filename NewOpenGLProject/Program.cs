using NewOpenGLProject;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.Common;
using OpenTK.Mathematics;

// Centralized configuration
var config = new GameConfig
{
    Width = 1280,
    Height = 720,
    Fullscreen = false // set true to start fullscreen
};

var gameWindowSettings = new GameWindowSettings { UpdateFrequency = 120.0 };
var nativeWindowSettings = new NativeWindowSettings
{
    // ClientSize is the non-obsolete way to set initial content size
    ClientSize = new Vector2i(config.Width, config.Height),
    Title = "Voxel Prototype",
    // icon loader returns null if no icon present
    Icon = IconMaker.MakeIcon()
};

using (var game = new Game(gameWindowSettings, nativeWindowSettings, config))
{
    // Apply fullscreen setting explicitly after construction (clear intent)
    game.WindowState = config.Fullscreen ? WindowState.Fullscreen : WindowState.Normal;
    game.Run();
}