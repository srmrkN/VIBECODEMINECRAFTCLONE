using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class PlayerController
{
    private readonly World _world;
    private readonly float _radius = 0.3f;
    private readonly float _height = 1.8f;
    private readonly float _eyeHeight = 1.6f;

    private Vector3 _feetPosition;
    private Vector3 _velocity = Vector3.Zero;
    private bool _grounded = false;

    public Camera Camera { get; }

    public PlayerController(Vector3 startPosition, World world)
    {
        _world = world;
        // Interpret provided position as eye position
        Camera = new Camera(startPosition);
        _feetPosition = startPosition - new Vector3(0, _eyeHeight, 0);
    }

    public void Update(float dt, InputController input)
    {
        // Horizontal movement relative to camera yaw
        var forward = new Vector3(Camera.Forward.X, 0, Camera.Forward.Z);
        if (forward.LengthSquared > 0.0001f) forward = forward.Normalized();
        var right = Vector3.Cross(forward, Vector3.UnitY).Normalized();

        Vector3 desired = Vector3.Zero;
        var kb = input.KeyboardState;
        if (kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.W)) desired += forward;
        if (kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.S)) desired -= forward;
        if (kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.A)) desired -= right;
        if (kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.D)) desired += right;
        if (desired.LengthSquared > 0.0001f) desired = desired.Normalized();

        float walkSpeed = 5.5f;
        Vector3 targetVel = desired * walkSpeed;

        // Simple accel
        float accel = _grounded ? 40f : 8f;
        _velocity.X = MathHelper.Lerp(_velocity.X, targetVel.X, MathF.Min(1f, accel * dt));
        _velocity.Z = MathHelper.Lerp(_velocity.Z, targetVel.Z, MathF.Min(1f, accel * dt));

        // Gravity
        const float gravity = -20f;
        _velocity.Y += gravity * dt;

        // Jump
        if (_grounded && kb.IsKeyDown(OpenTK.Windowing.GraphicsLibraryFramework.Keys.Space))
        {
            _velocity.Y = 7.0f;
            _grounded = false;
        }

        // Integrate with simple AABB collision
        Vector3 newFeet = _feetPosition;

        // X
        newFeet.X += _velocity.X * dt;
        ResolveCollisionsAxis(ref newFeet, 0, _velocity.X);

        // Y
        newFeet.Y += _velocity.Y * dt;
        ResolveCollisionsAxis(ref newFeet, 1, _velocity.Y);

        // Z
        newFeet.Z += _velocity.Z * dt;
        ResolveCollisionsAxis(ref newFeet, 2, _velocity.Z);

        _feetPosition = newFeet;

        Camera.SetPosition(_feetPosition + new Vector3(0, _eyeHeight, 0));
    }

    private void ResolveCollisionsAxis(ref Vector3 feetPos, int axis, float velAlongAxis)
    {
        // Compute AABB for player at feetPos
        float minX = feetPos.X - _radius;
        float maxX = feetPos.X + _radius;
        float minY = feetPos.Y;
        float maxY = feetPos.Y + _height;
        float minZ = feetPos.Z - _radius;
        float maxZ = feetPos.Z + _radius;

        int ix0 = (int)MathF.Floor(minX);
        int iy0 = (int)MathF.Floor(minY);
        int iz0 = (int)MathF.Floor(minZ);
        int ix1 = (int)MathF.Floor(maxX);
        int iy1 = (int)MathF.Floor(maxY);
        int iz1 = (int)MathF.Floor(maxZ);

        const float eps = 0.001f;

        for (int x = ix0; x <= ix1; x++)
        for (int y = iy0; y <= iy1; y++)
        for (int z = iz0; z <= iz1; z++)
        {
            if (_world.GetBlock(x, y, z) == BlockType.Air) continue;

            // There is a solid block intersecting the player's AABB. Resolve along the specified axis.
            if (axis == 0)
            {
                if (velAlongAxis > 0)
                {
                    // moving +X, push to left of block
                    feetPos.X = x - _radius - eps;
                }
                else if (velAlongAxis < 0)
                {
                    feetPos.X = (x + 1) + _radius + eps;
                }
                _velocity.X = 0;
            }
            else if (axis == 1)
            {
                if (velAlongAxis > 0)
                {
                    // moving up, hit ceiling
                    feetPos.Y = y - _height - eps;
                    _velocity.Y = 0;
                }
                else if (velAlongAxis < 0)
                {
                    // moving down, land on block
                    feetPos.Y = y + 1 + eps;
                    _velocity.Y = 0;
                    _grounded = true;
                }
            }
            else if (axis == 2)
            {
                if (velAlongAxis > 0)
                {
                    // moving +Z
                    feetPos.Z = z - _radius - eps;
                }
                else if (velAlongAxis < 0)
                {
                    feetPos.Z = (z + 1) + _radius + eps;
                }
                _velocity.Z = 0;
            }
        }
    }
}

