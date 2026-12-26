using Microsoft.Xna.Framework;
using SanctumOfAshesII.Gameplay;

namespace SanctumOfAshesII.Graphics;

/// <summary>Models for the sequel's monsters and bosses, built from and around the original rigs.</summary>
public sealed partial class WorldRenderer
{
    private void DrawSequelEnemy(
        EnemyEntity e,
        Matrix root,
        float stride,
        float stridePhase,
        float liftPhase,
        float move,
        float breathe,
        float recoil,
        bool attacking,
        float attackT,
        float totalTime,
        Func<Color, Color> tint,
        Vector3 emissive,
        float deathFall)
    {
        float swing = attacking ? EvaluateSwingCurve(attackT) : 0f;

        Func<Color, Color> Shade(Color toward, float amount) => c => Color.Lerp(tint(c), toward, amount);

        void Orbit(int count, float radius, float height, float size, Color color, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float a = totalTime * speed + i * MathHelper.TwoPi / count;
                DrawLit(_crystalMesh,
                    Matrix.CreateScale(size) * Matrix.CreateRotationY(a * 2f)
                    * Matrix.CreateTranslation(MathF.Cos(a) * radius, height + MathF.Sin(a * 3f) * 0.12f, MathF.Sin(a) * radius) * root,
                    _whiteTex, color, color.ToVector3() * 0.75f, 100f);
            }
        }

        void Tentacles(int count, float radius, float thickness, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * MathHelper.TwoPi / count + 0.3f;
                Matrix joint = Matrix.CreateRotationZ(1.25f) * Matrix.CreateRotationY(-a)
                    * Matrix.CreateTranslation(MathF.Cos(a) * radius, 0.35f, MathF.Sin(a) * radius) * root;
                for (int s = 0; s < 4; s++)
                {
                    float wave = MathF.Sin(totalTime * 3f + i * 1.9f - s * 0.9f) * 0.34f + swing * 0.2f;
                    float w = thickness * (1f - s * 0.2f);
                    joint = Matrix.CreateRotationZ(wave + 0.12f) * Matrix.CreateTranslation(0f, s == 0 ? 0f : 0.36f, 0f) * joint;
                    DrawLit(_limbMesh, Matrix.CreateScale(w, 0.46f, w) * Matrix.CreateTranslation(0f, 0.18f, 0f) * joint, _magmaSkinTex, color, emissive, 40f);
                }
            }
        }

        switch (e.Kind)
        {
            case EnemyKind.BoneArcher:
            {
                DrawSkeletonWarrior(root, stride, liftPhase, move, breathe, recoil, swing * 0.3f, deathFall, e.IsElite, Shade(new Color(140, 120, 92), 0.35f), emissive);
                Matrix bow = Matrix.CreateTranslation(-0.45f, 1.2f, 0.45f) * root;
                for (int side = -1; side <= 1; side += 2)
                {
                    DrawLit(_cylinderMesh, Matrix.CreateScale(0.07f, 0.62f, 0.07f) * Matrix.CreateTranslation(0f, side * 0.3f, 0f) * Matrix.CreateRotationX(-side * 0.22f) * bow, _timberTex, tint(new Color(150, 104, 66)), emissive, 20f);
                }
                float draw = attacking ? MathHelper.Clamp(1f - attackT * 2.2f, 0f, 1f) : 0f;
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.015f, 1.16f, 0.015f) * Matrix.CreateTranslation(0f, 0f, -0.12f - draw * 0.2f) * bow, _whiteTex, new Color(220, 214, 200), emissive, 12f);
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.11f, 0.6f, 0.11f) * Matrix.CreateRotationZ(0.5f) * Matrix.CreateTranslation(0.14f, 1.35f, -0.28f) * root, _leatherTex, tint(new Color(150, 100, 70)), emissive, 20f);
                break;
            }

            case EnemyKind.FrostRevenant:
            {
                Vector3 chill = emissive + new Vector3(0.03f, 0.12f, 0.24f);
                DrawSkeletonWarrior(root, stride * 0.8f, liftPhase, move, breathe, recoil, swing, deathFall, true, Shade(new Color(130, 196, 240), 0.62f), chill);
                for (int side = -1; side <= 1; side += 2)
                {
                    DrawLit(_crystalMesh, Matrix.CreateScale(0.75f) * Matrix.CreateRotationZ(-side * 0.6f) * Matrix.CreateTranslation(side * 0.45f, 1.75f, -0.05f) * root, _whiteTex, new Color(150, 220, 255), new Vector3(0.15f, 0.5f, 0.8f), 120f);
                }
                Orbit(3, 0.9f, 1.3f, 0.32f, new Color(130, 210, 255), 1.7f);
                break;
            }

            case EnemyKind.EmberHound:
            {
                root = Matrix.CreateScale(e.LungeTimer > 0f ? new Vector3(0.95f, 0.9f, 1.25f) : Vector3.One) * root;
                Color hide = tint(new Color(116, 62, 50));
                Vector3 heat = emissive + new Vector3(0.14f, 0.04f, 0.01f);
                float gait = MathF.Sin(e.WalkCycle) * 0.75f * move;
                DrawLit(_sphereMesh, Matrix.CreateScale(0.72f, 0.66f, 1.45f) * Matrix.CreateTranslation(0f, 0.82f, -0.05f) * root, _magmaSkinTex, hide, heat, 30f);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.8f, 0.78f, 0.7f) * Matrix.CreateTranslation(0f, 0.92f, 0.4f) * root, _magmaSkinTex, hide, heat, 30f);
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2 == 0 ? -0.3f : 0.3f;
                    float z = i < 2 ? 0.48f : -0.52f;
                    float phase = i is 0 or 3 ? gait : -gait;
                    Matrix hip = Matrix.CreateRotationX(phase) * Matrix.CreateTranslation(x, 0.76f, z) * root;
                    DrawLit(_limbMesh, Matrix.CreateScale(0.22f, 0.44f, 0.22f) * Matrix.CreateTranslation(0f, -0.2f, 0f) * hip, _magmaSkinTex, hide, heat, 24f);
                    DrawLit(_limbMesh, Matrix.CreateScale(0.15f, 0.42f, 0.15f) * Matrix.CreateRotationX(i < 2 ? -0.35f : 0.45f) * Matrix.CreateTranslation(0f, -0.55f, 0.02f) * hip, _leatherTex, tint(new Color(90, 62, 56)), emissive, 24f);
                }
                Matrix head = Matrix.CreateRotationX(swing * 0.6f - 0.1f) * Matrix.CreateTranslation(0f, 1.12f, 0.82f) * root;
                DrawLit(_demonHeadMesh, Matrix.CreateScale(0.72f) * head, _magmaSkinTex, hide, heat, 30f);
                for (int side = -1; side <= 1; side += 2)
                {
                    DrawLit(_sphereMesh, Matrix.CreateScale(0.08f) * Matrix.CreateTranslation(side * 0.1f, 0.08f, 0.26f) * head, _whiteTex, new Color(255, 210, 80), new Vector3(2.2f, 1.2f, 0.2f), 12f);
                }
                for (int i = 0; i < 5; i++)
                {
                    DrawLit(_crystalMesh, Matrix.CreateScale(0.42f - i * 0.04f) * Matrix.CreateRotationX(-0.6f) * Matrix.CreateTranslation(0f, 1.3f - i * 0.04f, 0.4f - i * 0.27f) * root, _whiteTex, new Color(255, 120, 34), new Vector3(1.4f, 0.45f, 0.05f) * (0.8f + MathF.Sin(totalTime * 9f + i) * 0.25f), 40f);
                }
                DrawLit(_limbMesh, Matrix.CreateScale(0.14f, 0.7f, 0.14f) * Matrix.CreateRotationX(1.9f + MathF.Sin(totalTime * 6f) * 0.25f) * Matrix.CreateTranslation(0f, 1.05f, -0.98f) * root, _magmaSkinTex, hide, heat, 24f);
                break;
            }

            case EnemyKind.BogSpitter:
            {
                Color slime = tint(new Color(108, 138, 78));
                float swell = 1f + breathe * 0.07f + (attacking ? MathF.Sin(attackT * MathF.PI) * 0.28f : 0f);
                DrawLit(_sphereMesh, Matrix.CreateScale(1.45f * swell, 1.2f * swell, 1.5f) * Matrix.CreateTranslation(0f, 0.72f, -0.1f) * root, _magmaSkinTex, slime, emissive, 56f);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.82f, 0.7f, 0.86f) * Matrix.CreateTranslation(0f, 1.25f, 0.55f) * root, _magmaSkinTex, slime, emissive, 56f);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.44f, 0.2f, 0.2f) * Matrix.CreateTranslation(0f, 1.12f, 0.96f) * root, _whiteTex, new Color(18, 26, 10), new Vector3(0.3f, 0.8f, 0.1f) * (attacking ? 1.8f : 0.3f), 20f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.35f;
                    DrawLit(_sphereMesh, Matrix.CreateScale(0.27f) * Matrix.CreateTranslation(MathF.Cos(a) * 0.55f, 1.15f + i % 2 * 0.2f, MathF.Sin(a) * 0.5f - 0.2f) * root, _whiteTex, new Color(176, 255, 90), new Vector3(0.4f, 1.1f, 0.15f) * (0.8f + MathF.Sin(totalTime * 4f + i) * 0.3f), 20f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    DrawLit(_sphereMesh, Matrix.CreateScale(0.13f) * Matrix.CreateTranslation(side * 0.22f, 1.46f, 0.9f) * root, _whiteTex, new Color(255, 232, 110), new Vector3(1.5f, 1.2f, 0.2f), 20f);
                }
                Tentacles(5, 0.55f, 0.2f, slime);
                break;
            }

            case EnemyKind.Wraith:
            {
                Matrix floating = Matrix.CreateTranslation(0f, 0.4f + MathF.Sin(totalTime * 2.2f + e.Id) * 0.16f, 0f) * root;
                DrawCultistWarlock(floating, stridePhase * 0.2f, 0f, breathe, recoil, swing, e.Id, totalTime, Shade(new Color(96, 74, 156), 0.58f), emissive + new Vector3(0.09f, 0.04f, 0.2f));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * MathHelper.TwoPi / 6f + totalTime * 0.8f;
                    DrawLit(_coneMesh, Matrix.CreateScale(0.2f, -0.8f, 0.2f) * Matrix.CreateTranslation(MathF.Cos(a) * 0.35f, 0.02f + MathF.Sin(totalTime * 4f + i) * 0.08f, MathF.Sin(a) * 0.35f) * floating, _clothTex, new Color(70, 48, 120), new Vector3(0.12f, 0.05f, 0.3f), 12f);
                }
                Orbit(3, 0.85f, 1.5f, 0.24f, new Color(190, 130, 255), -2.4f);
                break;
            }

            case EnemyKind.RimeboundBoss:
            {
                DrawCryptWardenBoss(root, stride, liftPhase, move, breathe, recoil, attacking, attackT, e.IsSpecialAttack, totalTime, Shade(new Color(140, 205, 250), 0.6f), emissive + new Vector3(0.03f, 0.1f, 0.22f));
                Orbit(4 + e.Phase * 2, 1.5f, 1.6f, 0.55f, new Color(140, 220, 255), 1.1f + e.Phase * 0.4f);
                DrawBossCape(e, root, new Color(90, 150, 200), emissive);
                break;
            }

            case EnemyKind.PyreColossus:
            {
                Vector3 molten = emissive + new Vector3(0.3f, 0.08f, 0.01f) * (1f + MathF.Sin(totalTime * 3f) * 0.3f + (e.Phase - 1) * 0.6f);
                DrawAbyssalBrute(root, stride, liftPhase, move, breathe, recoil, attacking ? EvaluateSlamCurve(attackT) : 0f, deathFall, Shade(new Color(255, 112, 36), 0.45f), molten);
                Orbit(5, 1.45f, 2.1f, 0.6f, new Color(255, 130, 40), 0.9f);
                break;
            }

            case EnemyKind.DrownedMother:
            {
                DrawCultistWarlock(Matrix.CreateTranslation(0f, 0.25f, 0f) * root, stridePhase, move, breathe, recoil, swing, e.Id, totalTime, Shade(new Color(84, 136, 84), 0.55f), emissive + new Vector3(0.03f, 0.12f, 0.04f));
                Tentacles(8, 0.55f, 0.3f, tint(new Color(78, 112, 70)));
                for (int i = 0; i < 7; i++)
                {
                    float a = -0.9f + i * 0.3f;
                    DrawLit(_hornMesh, Matrix.CreateScale(0.62f) * Matrix.CreateRotationY(a > 0 ? MathHelper.Pi : 0f) * Matrix.CreateRotationZ(-a * 0.7f) * Matrix.CreateTranslation(MathF.Sin(a) * 0.45f, 2.1f, -0.1f) * root, _boneTex, tint(new Color(190, 200, 150)), emissive, 30f);
                }
                Orbit(4, 1.3f, 1.4f, 0.34f, new Color(150, 255, 90), 1.4f);
                break;
            }

            case EnemyKind.CinderTyrant:
            {
                Vector3 crownFire = emissive + new Vector3(0.18f, 0.02f, 0.04f) * e.Phase;
                DrawCryptWardenBoss(root, stride, liftPhase, move, breathe, recoil, attacking, attackT, e.IsSpecialAttack, totalTime, Shade(new Color(92, 24, 34), 0.4f), crownFire);

                // Great wings of black bone with burning membranes.
                float flap = MathF.Sin(totalTime * (1.6f + e.Phase * 0.5f)) * 0.22f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Matrix shoulder = Matrix.CreateRotationZ(-side * (0.95f + flap)) * Matrix.CreateRotationY(side * 0.45f) * Matrix.CreateTranslation(side * 0.4f, 1.85f, -0.35f) * root;
                    DrawLit(_limbMesh, Matrix.CreateScale(0.17f, 1.7f, 0.17f) * Matrix.CreateTranslation(0f, 0.8f, 0f) * shoulder, _boneTex, tint(new Color(70, 48, 50)), emissive, 40f);
                    Matrix elbow = Matrix.CreateRotationZ(-side * (1.0f - flap)) * Matrix.CreateTranslation(0f, 1.6f, 0f) * shoulder;
                    DrawLit(_limbMesh, Matrix.CreateScale(0.11f, 1.6f, 0.11f) * Matrix.CreateTranslation(0f, 0.75f, 0f) * elbow, _boneTex, tint(new Color(60, 42, 46)), emissive, 40f);
                    for (int f = 0; f < 4; f++)
                    {
                        DrawLit(_crystalMesh, Matrix.CreateScale(0.55f, 1.35f - f * 0.14f, 0.1f) * Matrix.CreateRotationZ(side * 2.7f) * Matrix.CreateTranslation(side * 0.28f, 0.2f + f * 0.36f, 0f) * elbow, _magmaSkinTex, new Color(255, 70, 30), new Vector3(0.75f, 0.12f, 0.04f), 30f);
                    }
                }

                // The Cinder Crown.
                float hover = MathF.Sin(totalTime * 2f) * 0.07f;
                DrawLit(_crownMesh, Matrix.CreateScale(1.35f) * Matrix.CreateRotationY(totalTime * 0.9f) * Matrix.CreateTranslation(0f, 2.95f + hover, 0f) * root, _metalTex, new Color(255, 190, 80), new Vector3(1.6f, 0.7f, 0.12f), 110f);
                Orbit(3, 1.6f, 1.4f, 0.55f, new Color(255, 90, 60), 1.3f + e.Phase * 0.5f);
                DrawBossCape(e, root, new Color(78, 12, 24), emissive);
                break;
            }
        }
    }

    private void DrawBossCape(EnemyEntity e, Matrix root, Color color, Vector3 emissive)
    {
        if (e.IsDead) return;
        if (!_enemyCapes.TryGetValue(e.Id, out var cape))
        {
            _enemyCapes[e.Id] = cape = new Cape(_device);
        }
        // Simulate in world units so gravity matches the hero's cape.
        float s = e.Scale;
        Matrix unit = Matrix.CreateScale(1f / s) * root;
        DrawCape(cape, unit, unit, new Vector3(0f, 1.55f * s, -0.36f * s), 0.95f * s, 1.45f * s, color, emissive);
    }
}
