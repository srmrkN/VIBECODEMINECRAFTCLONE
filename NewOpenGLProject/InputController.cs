using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace NewOpenGLProject;

public class InputController
{
    // Basic high-level input state used by other systems
    public KeyboardState KeyboardState { get; private set; }
    public MouseState MouseState { get; private set; }
    public bool ShouldClose { get; private set; }

    // Relative mouse delta since last update (pixels)
    public float MouseDeltaX { get; private set; }
    public float MouseDeltaY { get; private set; }

    // Mouse buttons
    public bool LeftMousePressed { get; private set; }
    public bool RightMousePressed { get; private set; }

    public void Update(KeyboardState keyboard, MouseState mouse)
    {
        // Preserve raw states
        KeyboardState = keyboard;
        MouseState = mouse;

        // Close request
        if (keyboard.IsKeyDown(Keys.Escape))
            ShouldClose = true;

        // Mouse delta
        MouseDeltaX = mouse.Delta.X;
        MouseDeltaY = mouse.Delta.Y;

        // Buttons (pressed this frame)
        LeftMousePressed = mouse.IsButtonDown(MouseButton.Button1);
        RightMousePressed = mouse.IsButtonDown(MouseButton.Button2);
    }
}