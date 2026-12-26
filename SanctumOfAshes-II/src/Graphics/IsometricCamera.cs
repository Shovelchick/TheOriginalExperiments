using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshesII.Core;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// True 3D isometric perspective camera tuned for Diablo 3/4 and Path of Exile framing,
/// with smooth follow damping, zoom, screen shake, and ground-plane ray picking.
/// </summary>
public sealed class IsometricCamera
{
    private Vector3 _target;
    private float _distance = GameConfig.DefaultCameraDistance;
    private float _targetDistance = GameConfig.DefaultCameraDistance;
    private float _shakeTime;
    private float _shakeIntensity;
    private readonly Random _rng = new(2026);

    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }
    public Vector3 Position { get; private set; }
    public Vector3 Target => _target;

    public Vector3 ForwardFlat { get; private set; }
    public Vector3 RightFlat { get; private set; }

    public IsometricCamera(Viewport viewport)
    {
        UpdateProjection(viewport);
        SnapTo(Vector3.Zero);
    }

    public void SnapTo(Vector3 target)
    {
        _target = target;
        RebuildView();
    }

    public bool ScreenShakeEnabled { get; set; } = true;
    public float ZoomSpeedMultiplier { get; set; } = 1.0f;

    public void AddShake(float intensity, float duration)
    {
        if (!ScreenShakeEnabled)
        {
            return;
        }
        _shakeIntensity = MathF.Max(_shakeIntensity, intensity);
        _shakeTime = MathF.Max(_shakeTime, duration);
    }

    public void AdjustZoom(float delta)
    {
        _targetDistance = Math.Clamp(_targetDistance - delta * 1.8f * ZoomSpeedMultiplier, GameConfig.MinCameraDistance, GameConfig.MaxCameraDistance);
    }

    public void Update(float dt, Vector3 desiredTarget, Viewport viewport)
    {
        float followAlpha = 1f - MathF.Exp(-8.5f * dt);
        _target = Vector3.Lerp(_target, desiredTarget, followAlpha);

        float zoomAlpha = 1f - MathF.Exp(-10f * dt);
        _distance = MathHelper.Lerp(_distance, _targetDistance, zoomAlpha);

        if (_shakeTime > 0f)
        {
            _shakeTime = MathF.Max(0f, _shakeTime - dt);
            if (_shakeTime <= 0f)
            {
                _shakeIntensity = 0f;
            }
        }

        UpdateProjection(viewport);
        RebuildView();
    }

    public void UpdateProjection(Viewport viewport)
    {
        float aspect = viewport.Height > 0 ? viewport.Width / (float)viewport.Height : 16f / 9f;
        Projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(GameConfig.CameraFieldOfViewDegrees),
            aspect,
            0.5f,
            160f);
    }

    private void RebuildView()
    {
        float pitch = MathHelper.ToRadians(GameConfig.CameraPitchDegrees);
        float yaw = MathHelper.ToRadians(GameConfig.CameraYawDegrees);

        float horiz = MathF.Cos(pitch) * _distance;
        float vert = MathF.Sin(pitch) * _distance;

        var offset = new Vector3(
            MathF.Sin(yaw) * horiz,
            vert,
            MathF.Cos(yaw) * horiz);

        Vector3 shakeOffset = Vector3.Zero;
        if (_shakeTime > 0f && _shakeIntensity > 0f)
        {
            float scale = _shakeIntensity * (_shakeTime / 0.25f);
            scale = MathF.Min(scale, _shakeIntensity);
            shakeOffset = new Vector3(
                ((float)_rng.NextDouble() * 2f - 1f) * scale,
                ((float)_rng.NextDouble() * 2f - 1f) * scale * 0.5f,
                ((float)_rng.NextDouble() * 2f - 1f) * scale);
        }

        Vector3 lookAt = _target + new Vector3(0f, 0.9f, 0f) + shakeOffset;
        Position = lookAt + offset;
        View = Matrix.CreateLookAt(Position, lookAt, Vector3.Up);

        var forward = Vector3.Normalize(new Vector3(-offset.X, 0f, -offset.Z));
        ForwardFlat = forward;
        RightFlat = Vector3.Normalize(Vector3.Cross(forward, Vector3.Up));
    }

    public bool TryScreenToGroundPlane(Vector2 screenPos, Viewport viewport, float planeY, out Vector3 worldPoint)
    {
        var nearSource = new Vector3(screenPos.X, screenPos.Y, 0f);
        var farSource = new Vector3(screenPos.X, screenPos.Y, 1f);

        Vector3 nearPoint = viewport.Unproject(nearSource, Projection, View, Matrix.Identity);
        Vector3 farPoint = viewport.Unproject(farSource, Projection, View, Matrix.Identity);

        Vector3 dir = farPoint - nearPoint;
        if (MathF.Abs(dir.Y) < 0.0001f)
        {
            worldPoint = Vector3.Zero;
            return false;
        }

        float t = (planeY - nearPoint.Y) / dir.Y;
        if (t < 0f)
        {
            worldPoint = Vector3.Zero;
            return false;
        }

        worldPoint = nearPoint + dir * t;
        return true;
    }

    public bool TryWorldToScreen(Vector3 worldPos, Viewport viewport, out Vector2 screenPos)
    {
        Vector3 projected = viewport.Project(worldPos, Projection, View, Matrix.Identity);
        if (projected.Z < 0f || projected.Z > 1f)
        {
            screenPos = Vector2.Zero;
            return false;
        }

        screenPos = new Vector2(projected.X, projected.Y);
        return true;
    }
}
