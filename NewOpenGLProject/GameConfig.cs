namespace NewOpenGLProject;

public sealed class GameConfig
{
    public int Width { get; set; } = 1280;
    public int Height { get; set; } = 720;
    public bool Fullscreen { get; set; } = false;

    // Input / gameplay tuning
    // Mouse look sensitivity expressed as degrees per second per pixel.
    public float MouseDegreesPerSecondPerPixel { get; set; } = 30f;

    // Block interaction tuning
    // How many block interactions per second are allowed while holding the button.
    public float BlockInteractionsPerSecond { get; set; } = 3f;

    // Aiming aids
    public bool ShowCrosshair { get; set; } = true;
    public float CrosshairSizePixels { get; set; } = 6f;
    public float CrosshairThicknessPixels { get; set; } = 2f;
    public float CrosshairColorR { get; set; } = 1f;
    public float CrosshairColorG { get; set; } = 1f;
    public float CrosshairColorB { get; set; } = 1f;

    public bool ShowBlockOutline { get; set; } = true;
    public float OutlineLineWidth { get; set; } = 2.0f;
    public float OutlineColorR { get; set; } = 1f;
    public float OutlineColorG { get; set; } = 1f;
    public float OutlineColorB { get; set; } = 0.2f;

    public float InteractionRange { get; set; } = 8f;

    // Future settings (FOV, render distance, etc.) can be added here.
}
