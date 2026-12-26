using Footballs.Sim;
using Microsoft.Xna.Framework;

namespace Footballs.Rendering;

/// <summary>Joint angles for one frame of a player. Positive pitches swing a limb forward.</summary>
internal struct Pose
{
    public float Height, BodyPitch, BodyRoll, Lean, Twist, Head;
    public float HipL, HipR, KneeL, KneeR;
    public float ShoulderL, ShoulderR, ElbowL, ElbowR, ArmOutL, ArmOutR;

    public static Pose Lerp(Pose a, Pose b, float t)
    {
        static float L(float x, float y, float t) => x + (y - x) * t;
        return new Pose
        {
            Height = L(a.Height, b.Height, t), BodyPitch = L(a.BodyPitch, b.BodyPitch, t),
            BodyRoll = L(a.BodyRoll, b.BodyRoll, t), Lean = L(a.Lean, b.Lean, t), Twist = L(a.Twist, b.Twist, t),
            Head = L(a.Head, b.Head, t), HipL = L(a.HipL, b.HipL, t), HipR = L(a.HipR, b.HipR, t),
            KneeL = L(a.KneeL, b.KneeL, t), KneeR = L(a.KneeR, b.KneeR, t),
            ShoulderL = L(a.ShoulderL, b.ShoulderL, t), ShoulderR = L(a.ShoulderR, b.ShoulderR, t),
            ElbowL = L(a.ElbowL, b.ElbowL, t), ElbowR = L(a.ElbowR, b.ElbowR, t),
            ArmOutL = L(a.ArmOutL, b.ArmOutL, t), ArmOutR = L(a.ArmOutR, b.ArmOutR, t),
        };
    }

    /// <summary>Procedural animation: a speed-driven gait with an action layered on top.</summary>
    public static Pose For(Player p, bool carryingInArms, float time)
    {
        float speed = p.Velocity.Length();
        float run = MathHelper.Clamp(speed / 7f, 0f, 1f);
        float phase = p.Stride * MathHelper.TwoPi / MathHelper.Lerp(1.6f, 3.2f, run);
        float swing = MathF.Sin(phase);
        float breathe = MathF.Sin(time * 2.2f + p.Index);
        float amount = MathF.Min(1f, speed / 1.5f);

        var pose = new Pose
        {
            Height = 1.0f - 0.03f * amount + MathF.Abs(MathF.Cos(phase)) * 0.09f * run + breathe * 0.006f,
            Lean = 0.04f + 0.3f * run,
            Twist = swing * 0.14f * run,
            HipL = swing * (0.35f * amount + 0.6f * run),
            HipR = -swing * (0.35f * amount + 0.6f * run),
            KneeL = 0.08f + MathF.Max(0f, MathF.Cos(phase)) * (0.4f * amount + 1.4f * run),
            KneeR = 0.08f + MathF.Max(0f, -MathF.Cos(phase)) * (0.4f * amount + 1.4f * run),
            ShoulderL = -swing * 1.0f * run + 0.05f,
            ShoulderR = swing * 1.0f * run + 0.05f,
            ElbowL = 0.25f + 1.35f * run,
            ElbowR = 0.25f + 1.35f * run,
            ArmOutL = 0.12f + breathe * 0.02f,
            ArmOutR = 0.12f + breathe * 0.02f,
        };

        if (carryingInArms)
        {
            // Tuck the ball.
            (pose.ShoulderR, pose.ElbowR, pose.ArmOutR) = (0.25f, 1.9f, 0.28f);
        }

        float u = p.ActionLength > 0f ? MathHelper.Clamp(p.ActionTime / p.ActionLength, 0f, 1f) : 0f;
        switch (p.Action)
        {
            case PlayerAction.Kick:
                bool back = u < 0.22f;
                pose.HipR = back ? -1.0f : u < 0.65f ? 1.35f : 0.4f;
                pose.KneeR = back ? 1.8f : u < 0.65f ? 0.15f : 0.4f;
                pose.HipL = 0.1f;
                pose.KneeL = 0.3f;
                pose.Lean = back ? 0.3f : -0.2f;
                (pose.ShoulderL, pose.ArmOutL, pose.ShoulderR, pose.ArmOutR) = (0.8f, 0.9f, -0.6f, 0.7f);
                break;
            case PlayerAction.Throw:
                bool cocked = u < 0.35f;
                (pose.ShoulderR, pose.ElbowR, pose.ArmOutR) = cocked ? (2.4f, 1.9f, 0.7f) : (1.3f, 0.15f, 0.1f);
                (pose.ShoulderL, pose.ElbowL) = cocked ? (1.4f, 0.3f) : (-0.2f, 1.2f);
                pose.Twist = cocked ? -0.6f : 0.5f;
                pose.Lean = cocked ? -0.1f : 0.35f;
                break;
            case PlayerAction.Catch:
                (pose.ShoulderL, pose.ShoulderR, pose.ElbowL, pose.ElbowR) = (1.7f, 1.7f, 0.5f, 0.5f);
                (pose.ArmOutL, pose.ArmOutR) = (0.05f, 0.05f);
                break;
            case PlayerAction.Dive:
                (pose.Height, pose.BodyPitch, pose.Lean) = (MathHelper.Lerp(0.95f, 0.3f, MathF.Min(1f, u * 1.8f)), 1.35f, 0.05f);
                (pose.ShoulderL, pose.ShoulderR, pose.ElbowL, pose.ElbowR) = (2.7f, 2.7f, 0.2f, 0.2f);
                (pose.HipL, pose.HipR, pose.KneeL, pose.KneeR, pose.Head) = (0.15f, -0.1f, 0.2f, 0.5f, -0.9f);
                break;
            case PlayerAction.Slide:
                (pose.Height, pose.BodyPitch, pose.Lean) = (0.34f, -1.0f, -0.1f);
                (pose.HipR, pose.KneeR, pose.HipL, pose.KneeL) = (0.6f, 0.05f, 0.25f, 1.5f);
                (pose.ShoulderL, pose.ShoulderR, pose.ArmOutL, pose.ArmOutR, pose.Head) = (-0.7f, -0.3f, 0.6f, 0.9f, 0.6f);
                break;
            case PlayerAction.Down:
                (pose.Height, pose.BodyPitch, pose.Lean, pose.BodyRoll) = (0.24f, 1.55f, 0f, 0.15f);
                (pose.ShoulderL, pose.ShoulderR, pose.ElbowL, pose.ElbowR) = (2.3f, 0.6f, 0.9f, 1.4f);
                (pose.HipL, pose.HipR, pose.KneeL, pose.KneeR, pose.Head) = (0.3f, -0.1f, 0.9f, 0.3f, -0.4f);
                break;
            case PlayerAction.Stumble:
                (pose.Lean, pose.Height) = (0.8f, 0.85f);
                (pose.ArmOutL, pose.ArmOutR, pose.ShoulderL, pose.ShoulderR) = (1.1f, 1.0f, 0.9f, -0.4f);
                break;
            case PlayerAction.Celebrate:
                float hop = MathF.Abs(MathF.Sin(p.ActionTime * 7f));
                (pose.Height, pose.Lean) = (1.0f + hop * 0.35f, -0.1f);
                (pose.ShoulderL, pose.ShoulderR, pose.ElbowL, pose.ElbowR) = (2.9f, 2.9f, 0.3f, 0.3f);
                (pose.ArmOutL, pose.ArmOutR, pose.KneeL, pose.KneeR) = (0.35f, 0.35f, hop, hop);
                break;
            case PlayerAction.Stance:
                (pose.Height, pose.Lean, pose.Head) = (0.7f, 1.05f, -0.8f);
                (pose.HipL, pose.HipR, pose.KneeL, pose.KneeR) = (1.15f, 0.65f, 1.7f, 1.5f);
                (pose.ShoulderR, pose.ElbowR, pose.ShoulderL, pose.ElbowL) = (1.1f, 0.05f, 0.7f, 1.3f);
                break;
            case PlayerAction.KeeperDive:
                float right = p.DiveSide * MathF.Cos(p.Facing);
                pose.BodyRoll = MathF.Sign(right) * 1.4f * MathF.Min(1f, u * 4f);
                pose.Height = 0.3f + MathF.Max(0f, MathF.Sin(MathF.Min(1f, u * 1.6f) * MathF.PI)) * 0.9f;
                (pose.ShoulderL, pose.ShoulderR, pose.ElbowL, pose.ElbowR) = (3.0f, 3.0f, 0.1f, 0.1f);
                (pose.ArmOutL, pose.ArmOutR, pose.Lean) = (0.15f, 0.15f, 0f);
                break;
        }

        return pose;
    }
}
