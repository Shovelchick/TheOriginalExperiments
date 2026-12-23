using GloomAndGlitter2.World;
using Microsoft.Xna.Framework;

namespace GloomAndGlitter2.Entities;

/// <summary>One frame of movement intent.</summary>
public struct MotorInput
{
    public float MoveX;
    public bool JumpPressed, JumpHeld, DashPressed, DropPressed, Down;
}

/// <summary>
/// Deterministic platforming physics for the player: run, variable jump, coyote time,
/// jump buffering, Sashay Leap (double jump), Strut Dash and one-way platforms.
/// Kept free of rendering so level reachability can be verified by simulation in tests.
/// </summary>
public sealed class PlayerMotor
{
    public const float Width = 10, Height = 24;
    public const float Gravity = 1100f, MaxFall = 380f, RunSpeed = 120f;
    public const float JumpVelocity = -360f, DoubleJumpVelocity = -320f;
    public const float DashSpeed = 300f, DashDuration = 0.18f, DashCooldownTime = 0.45f;
    public const float CoyoteTime = 0.08f, JumpBufferTime = 0.1f;
    public const float DropSpeed = 640f;

    public Vector2 Pos;
    public Vector2 Vel;
    public int Facing = 1;
    public bool OnGround;
    public bool CanDoubleJump, CanDash, CanDrop;
    /// <summary>True from the start of a Death Drop until Lux hits something.</summary>
    public bool IsDropping;
    public float SpeedMultiplier = 1f;

    public float DashTime, DashCooldown;
    private float _coyote, _jumpBuffer, _dropThrough;
    private bool _airDashUsed, _doubleJumpUsed;

    // Per-step events, consumed by the Player for effects and sounds.
    public bool Jumped, DoubleJumped, Dashed, Landed, HitCeiling;
    public bool TouchingSpikes;
    public float FallSpeedAtLanding;

    public bool IsDashing => DashTime > 0;

    public Rectangle Bounds => new((int)MathF.Floor(Pos.X), (int)MathF.Floor(Pos.Y), (int)Width, (int)Height);

    public Vector2 Center => Pos + new Vector2(Width / 2, Height / 2);

    public Vector2 Feet => Pos + new Vector2(Width / 2, Height);

    /// <summary>Places the player so their feet stand at the given point.</summary>
    public void PlaceFeet(Vector2 feet)
    {
        Pos = feet - new Vector2(Width / 2, Height);
        Vel = Vector2.Zero;
        OnGround = false;
        DashTime = 0;
        _doubleJumpUsed = false;
        _coyote = _jumpBuffer = 0;
        IsDropping = false;
    }

    public void Step(in MotorInput input, float dt, ICollisionMap map)
    {
        Jumped = DoubleJumped = Dashed = Landed = HitCeiling = false;
        if (DashCooldown > 0) DashCooldown -= dt;
        if (_dropThrough > 0) _dropThrough -= dt;
        _jumpBuffer = input.JumpPressed ? JumpBufferTime : MathF.Max(0, _jumpBuffer - dt);

        if (OnGround)
        {
            _coyote = CoyoteTime;
            _airDashUsed = false;
            _doubleJumpUsed = false;
        }
        else _coyote -= dt;

        if (input.MoveX != 0 && DashTime <= 0) Facing = MathF.Sign(input.MoveX);

        if (input.DashPressed && CanDash && DashCooldown <= 0 && !_airDashUsed && DashTime <= 0)
        {
            DashTime = DashDuration;
            DashCooldown = DashCooldownTime;
            if (!OnGround) _airDashUsed = true;
            Dashed = true;
        }

        if (input.DropPressed && CanDrop && !OnGround && !IsDropping)
        {
            IsDropping = true;
            DashTime = 0;
        }

        if (IsDropping)
        {
            Vel = new Vector2(0, DropSpeed);
        }
        else if (DashTime > 0)
        {
            DashTime -= dt;
            Vel.X = Facing * DashSpeed * MathF.Min(1.25f, SpeedMultiplier);
            Vel.Y = 0;
            if (DashTime <= 0) Vel.X = Facing * RunSpeed * SpeedMultiplier;
        }
        else
        {
            float target = input.MoveX * RunSpeed * SpeedMultiplier;
            float accel = OnGround ? 1800f : 1200f;
            Vel.X = Approach(Vel.X, target, accel * dt);

            if (_jumpBuffer > 0)
            {
                if (OnGround && input.Down && StandingOnPlatformOnly(map))
                {
                    _dropThrough = 0.25f;
                    _jumpBuffer = 0;
                    OnGround = false;
                }
                else if (OnGround || _coyote > 0)
                {
                    Vel.Y = JumpVelocity;
                    _jumpBuffer = 0;
                    _coyote = 0;
                    Jumped = true;
                }
                else if (CanDoubleJump && !_doubleJumpUsed && input.JumpPressed)
                {
                    Vel.Y = DoubleJumpVelocity;
                    _doubleJumpUsed = true;
                    _jumpBuffer = 0;
                    DoubleJumped = true;
                }
            }

            float g = Gravity;
            if (Vel.Y < 0 && !input.JumpHeld) g *= 2.6f; // short hop when jump is released early
            Vel.Y = MathF.Min(MaxFall, Vel.Y + g * dt);
        }

        bool wasGround = OnGround;
        float preFall = Vel.Y;
        MoveX(Vel.X * dt, map);
        MoveY(Vel.Y * dt, map);
        if (OnGround && !wasGround) { Landed = true; FallSpeedAtLanding = preFall; }
        if (OnGround) IsDropping = false;

        TouchingSpikes = TouchesSpikes(map);
    }

    private static float Approach(float v, float target, float delta) =>
        v < target ? MathF.Min(v + delta, target) : MathF.Max(v - delta, target);

    private bool Blocks(TileType t) =>
        t is TileType.Solid or TileType.Cracked or TileType.Barrier or TileType.Brittle || (t == TileType.Veil && !IsDashing);

    private void MoveX(float dx, ICollisionMap map)
    {
        if (dx == 0) return;
        Pos.X += dx;
        int top = (int)MathF.Floor(Pos.Y / Level.Tile);
        int bottom = (int)MathF.Floor((Pos.Y + Height - 0.01f) / Level.Tile);
        if (dx > 0)
        {
            int tx = (int)MathF.Floor((Pos.X + Width - 0.01f) / Level.Tile);
            for (int ty = top; ty <= bottom; ty++)
                if (Blocks(map.GetTile(tx, ty))) { Pos.X = tx * Level.Tile - Width; Vel.X = 0; break; }
        }
        else
        {
            int tx = (int)MathF.Floor(Pos.X / Level.Tile);
            for (int ty = top; ty <= bottom; ty++)
                if (Blocks(map.GetTile(tx, ty))) { Pos.X = (tx + 1) * Level.Tile; Vel.X = 0; break; }
        }
    }

    private void MoveY(float dy, ICollisionMap map)
    {
        float prevBottom = Pos.Y + Height;
        Pos.Y += dy;
        int left = (int)MathF.Floor(Pos.X / Level.Tile);
        int right = (int)MathF.Floor((Pos.X + Width - 0.01f) / Level.Tile);
        OnGround = false;
        if (dy > 0)
        {
            int ty = (int)MathF.Floor((Pos.Y + Height - 0.01f) / Level.Tile);
            for (int tx = left; tx <= right; tx++)
            {
                var t = map.GetTile(tx, ty);
                bool platform = t == TileType.Platform && _dropThrough <= 0 && prevBottom <= ty * Level.Tile + 0.5f;
                if (Blocks(t) || platform)
                {
                    Pos.Y = ty * Level.Tile - Height;
                    Vel.Y = 0;
                    OnGround = true;
                    break;
                }
            }
        }
        else if (dy == 0)
        {
            // Resting with no vertical motion (e.g. during a ground dash): probe just below the feet.
            int ty = (int)MathF.Floor((Pos.Y + Height + 0.5f) / Level.Tile);
            for (int tx = left; tx <= right; tx++)
            {
                var t = map.GetTile(tx, ty);
                if (Blocks(t) || (t == TileType.Platform && _dropThrough <= 0 && MathF.Abs(Pos.Y + Height - ty * Level.Tile) < 0.6f)) { OnGround = true; break; }
            }
        }
        else
        {
            int ty = (int)MathF.Floor(Pos.Y / Level.Tile);
            for (int tx = left; tx <= right; tx++)
                if (Blocks(map.GetTile(tx, ty)))
                {
                    Pos.Y = (ty + 1) * Level.Tile;
                    Vel.Y = 0;
                    HitCeiling = true;
                    break;
                }
        }
    }

    private bool StandingOnPlatformOnly(ICollisionMap map)
    {
        int ty = (int)MathF.Floor((Pos.Y + Height + 1) / Level.Tile);
        int left = (int)MathF.Floor(Pos.X / Level.Tile);
        int right = (int)MathF.Floor((Pos.X + Width - 0.01f) / Level.Tile);
        bool anyPlatform = false;
        for (int tx = left; tx <= right; tx++)
        {
            var t = map.GetTile(tx, ty);
            if (Blocks(t)) return false;
            if (t == TileType.Platform) anyPlatform = true;
        }
        return anyPlatform;
    }

    /// <summary>Spikes only occupy the lower half of their tile, so grazing the top is safe.</summary>
    private bool TouchesSpikes(ICollisionMap map)
    {
        const float inset = 3;
        int left = (int)MathF.Floor((Pos.X + inset) / Level.Tile);
        int right = (int)MathF.Floor((Pos.X + Width - inset) / Level.Tile);
        int top = (int)MathF.Floor(Pos.Y / Level.Tile);
        int bottom = (int)MathF.Floor((Pos.Y + Height - 0.5f) / Level.Tile);
        for (int ty = top; ty <= bottom; ty++)
            for (int tx = left; tx <= right; tx++)
                if (map.GetTile(tx, ty) == TileType.Spikes && Pos.Y + Height > ty * Level.Tile + 8) return true;
        return false;
    }
}
