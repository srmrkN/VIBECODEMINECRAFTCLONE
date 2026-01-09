using OpenTK.Mathematics;

namespace NewOpenGLProject;

public class Camera
{
    public Vector3 Position { get; private set; }
    private float _pitch;
    private float _yaw;

    public Vector3 Forward => new Vector3(
        MathF.Cos(MathHelper.DegreesToRadians(_pitch)) * MathF.Cos(MathHelper.DegreesToRadians(_yaw)),
        MathF.Sin(MathHelper.DegreesToRadians(_pitch)),
        MathF.Cos(MathHelper.DegreesToRadians(_pitch)) * MathF.Sin(MathHelper.DegreesToRadians(_yaw))
    ).Normalized();

    public Matrix4 ViewMatrix => Matrix4.LookAt(Position, Position + Forward, Vector3.UnitY);

    public Camera(Vector3 position, float pitch = 0, float yaw = -90f)
    {
        Position = position;
        _pitch = pitch;
        _yaw = yaw;
    }

    public void Move(Vector3 delta)
    {
        Position += delta;
    }

    public void SetPosition(Vector3 position)
    {
        Position = position;
    }

    public void Rotate(float pitchDelta, float yawDelta)
    {
        _pitch = MathHelper.Clamp(_pitch + pitchDelta, -89f, 89f);
        _yaw = (_yaw - yawDelta) % 360f;
    }
}

