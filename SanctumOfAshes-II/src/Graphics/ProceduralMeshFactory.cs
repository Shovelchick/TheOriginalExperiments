using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshesII.Graphics;

/// <summary>
/// Builds rich, properly-normaled 3D procedural meshes for characters, gothic architecture,
/// weapons, spells, and loot effects.
/// </summary>
public static class ProceduralMeshFactory
{
    public static MeshData CreateBox(GraphicsDevice device, float width = 1f, float height = 1f, float depth = 1f, float uvScale = 1f)
    {
        float hx = width * 0.5f;
        float hy = height * 0.5f;
        float hz = depth * 0.5f;

        var verts = new List<VertexPositionNormalTexture>(24);
        var indices = new List<int>(36);

        void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, float uMax, float vMax)
        {
            int start = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(0, vMax)));
            verts.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(uMax, vMax)));
            verts.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(uMax, 0)));
            verts.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(0, 0)));
            // Clockwise front-facing winding for MonoGame CullCounterClockwise
            indices.AddRange([start, start + 2, start + 1, start, start + 3, start + 2]);
        }

        AddFace(new(-hx, -hy, hz), new(hx, -hy, hz), new(hx, hy, hz), new(-hx, hy, hz), Vector3.Backward, width * uvScale, height * uvScale);
        AddFace(new(hx, -hy, -hz), new(-hx, -hy, -hz), new(-hx, hy, -hz), new(hx, hy, -hz), Vector3.Forward, width * uvScale, height * uvScale);
        AddFace(new(-hx, -hy, -hz), new(-hx, -hy, hz), new(-hx, hy, hz), new(-hx, hy, -hz), Vector3.Left, depth * uvScale, height * uvScale);
        AddFace(new(hx, -hy, hz), new(hx, -hy, -hz), new(hx, hy, -hz), new(hx, hy, hz), Vector3.Right, depth * uvScale, height * uvScale);
        AddFace(new(-hx, hy, hz), new(hx, hy, hz), new(hx, hy, -hz), new(-hx, hy, -hz), Vector3.Up, width * uvScale, depth * uvScale);
        AddFace(new(-hx, -hy, -hz), new(hx, -hy, -hz), new(hx, -hy, hz), new(-hx, -hy, hz), Vector3.Down, width * uvScale, depth * uvScale);

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Builds a 3D fortified stone wall bay grounded at Y = 0 and centered along X/Z, featuring
    /// genuine carved masonry relief: staggered protruding beveled ashlar stone blocks on both faces,
    /// stepped cyclopean foundation plinth, overhanging beveled coping cornice, and crenelated merlons.
    /// </summary>
    public static MeshData CreateReliefStoneWallBay(
        GraphicsDevice device,
        float length = 4.65f,
        float height = 4.0f,
        float thickness = 1.6f,
        bool withBattlements = true)
    {
        var verts = new List<VertexPositionNormalTexture>(2048);
        var indices = new List<int>(3072);

        const float uvScale = 0.24f;

        void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u0, float v0, float u1, float v1)
        {
            Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
            Vector3 normal = cross.LengthSquared() > 1e-10f ? Vector3.Normalize(cross) : Vector3.Up;
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(u0, v1)));
            verts.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(u1, v1)));
            verts.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(u1, v0)));
            verts.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(u0, v0)));
            // Clockwise front-facing winding for MonoGame CullCounterClockwise
            indices.AddRange([s, s + 2, s + 1, s, s + 3, s + 2]);
        }

        // Protruding 3D chamfered stone block mounted on +Z (faceSign = +1) or -Z (faceSign = -1)
        void AddReliefStone(float x0, float x1, float y0, float y1, float zBase, float protrusion, float bevel, float faceSign, float uOff, float vOff)
        {
            float w = x1 - x0;
            float h = y1 - y0;
            float bx = MathF.Min(bevel, w * 0.28f);
            float by = MathF.Min(bevel, h * 0.28f);
            float zOut = zBase + faceSign * protrusion;

            Vector3 b0 = new(x0, y0, zBase);
            Vector3 b1 = new(x1, y0, zBase);
            Vector3 b2 = new(x1, y1, zBase);
            Vector3 b3 = new(x0, y1, zBase);

            Vector3 f0 = new(x0 + bx, y0 + by, zOut);
            Vector3 f1 = new(x1 - bx, y0 + by, zOut);
            Vector3 f2 = new(x1 - bx, y1 - by, zOut);
            Vector3 f3 = new(x0 + bx, y1 - by, zOut);

            float uA = uOff;
            float uB = uOff + w * uvScale;
            float vA = vOff;
            float vB = vOff + h * uvScale;
            float bu = bx * uvScale;
            float bv = by * uvScale;

            if (faceSign > 0f)
            {
                // Front face + 4 angled bevels
                AddQuad(f0, f1, f2, f3, uA + bu, vA + bv, uB - bu, vB - bv);
                AddQuad(f3, f2, b2, b3, uA + bu, vA, uB - bu, vA + bv);
                AddQuad(b0, b1, f1, f0, uA + bu, vB - bv, uB - bu, vB);
                AddQuad(b0, f0, f3, b3, uA, vA + bv, uA + bu, vB - bv);
                AddQuad(f1, b1, b2, f2, uB - bu, vA + bv, uB, vB - bv);
            }
            else
            {
                // Mirrored winding for -Z face
                AddQuad(f1, f0, f3, f2, uA + bu, vA + bv, uB - bu, vB - bv);
                AddQuad(f2, f3, b3, b2, uA + bu, vA, uB - bu, vA + bv);
                AddQuad(b1, b0, f0, f1, uA + bu, vB - bv, uB - bu, vB);
                AddQuad(f0, b0, b3, f3, uA, vA + bv, uA + bu, vB - bv);
                AddQuad(b1, f1, f2, b2, uB - bu, vA + bv, uB, vB - bv);
            }
        }

        // Freestanding 3D stone slab with chamfered top crown (for plinths, coping ledges, and merlons)
        void AddBeveledSlab(float cx, float yBottom, float cz, float sx, float sy, float sz, float topBevel, float uOff, float vOff)
        {
            float hx = sx * 0.5f;
            float hz = sz * 0.5f;
            float bev = MathF.Min(topBevel, MathF.Min(sx, MathF.Min(sy, sz)) * 0.25f);
            float yMid = yBottom + sy - bev;
            float yTop = yBottom + sy;

            float xL = cx - hx;
            float xR = cx + hx;
            float zB = cz - hz;
            float zF = cz + hz;

            float txL = xL + bev;
            float txR = xR - bev;
            float tzB = zB + bev;
            float tzF = zF - bev;

            float uW = sx * uvScale;
            float uD = sz * uvScale;
            float vH = (sy - bev) * uvScale;
            float vB = bev * uvScale;

            // Vertical lower faces
            AddQuad(new(xL, yBottom, zF), new(xR, yBottom, zF), new(xR, yMid, zF), new(xL, yMid, zF), uOff, vOff, uOff + uW, vOff + vH);
            AddQuad(new(xR, yBottom, zB), new(xL, yBottom, zB), new(xL, yMid, zB), new(xR, yMid, zB), uOff, vOff, uOff + uW, vOff + vH);
            AddQuad(new(xL, yBottom, zB), new(xL, yBottom, zF), new(xL, yMid, zF), new(xL, yMid, zB), uOff, vOff, uOff + uD, vOff + vH);
            AddQuad(new(xR, yBottom, zF), new(xR, yBottom, zB), new(xR, yMid, zB), new(xR, yMid, zF), uOff, vOff, uOff + uD, vOff + vH);

            // 4 sloped top bevels catching overhead directional light
            AddQuad(new(xL, yMid, zF), new(xR, yMid, zF), new(txR, yTop, tzF), new(txL, yTop, tzF), uOff, vOff, uOff + uW, vOff + vB);
            AddQuad(new(xR, yMid, zB), new(xL, yMid, zB), new(txL, yTop, tzB), new(txR, yTop, tzB), uOff, vOff, uOff + uW, vOff + vB);
            AddQuad(new(xL, yMid, zB), new(xL, yMid, zF), new(txL, yTop, tzF), new(txL, yTop, tzB), uOff, vOff, uOff + uD, vOff + vB);
            AddQuad(new(xR, yMid, zF), new(xR, yMid, zB), new(txR, yTop, tzB), new(txR, yTop, tzF), uOff, vOff, uOff + uD, vOff + vB);

            // Flat top & bottom caps
            AddQuad(new(txL, yTop, tzF), new(txR, yTop, tzF), new(txR, yTop, tzB), new(txL, yTop, tzB), uOff, vOff, uOff + uW, vOff + uD);
            AddQuad(new(xL, yBottom, zB), new(xR, yBottom, zB), new(xR, yBottom, zF), new(xL, yBottom, zF), uOff, vOff, uOff + uW, vOff + uD);
        }

        static float Hash(int a, int b, int c)
        {
            int n = a * 374761393 + b * 668265263 + c * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }

        float halfL = length * 0.5f;
        float coreHalfZ = (thickness - 0.22f) * 0.5f;
        float plinthH = MathF.Min(0.64f, height * 0.16f);
        float copingH = 0.32f;
        float copingY = height - copingH;

        // 1. Continuous heavy cyclopean foundation plinth grounded cleanly above town floor (Y = 0.025)
        AddBeveledSlab(
            0f,
            0.025f,
            0f,
            length,
            plinthH - 0.025f,
            thickness + 0.22f,
            topBevel: 0.085f,
            uOff: 0.15f,
            vOff: 0.1f);

        // 2. Staggered 3D ashlar stone courses on both +Z and -Z faces, embedded 0.05f inside the mortar core
        //    so stone backs never share a coplanar Z-plane with the core (eliminates all Z-fighting/flicker)
        float coursesStartY = plinthH - 0.01f;
        float coursesSpanY = copingY - coursesStartY + 0.01f;
        int rowCount = Math.Max(4, (int)MathF.Round(coursesSpanY / 0.52f));
        float rowH = coursesSpanY / rowCount;
        const float mortarGap = 0.036f;

        for (int faceIdx = 0; faceIdx < 2; faceIdx++)
        {
            float faceSign = faceIdx == 0 ? 1f : -1f;
            float zBase = faceSign * (coreHalfZ - 0.05f);

            for (int row = 0; row < rowCount; row++)
            {
                float y0 = coursesStartY + row * rowH + mortarGap * 0.5f;
                float y1 = coursesStartY + (row + 1) * rowH - mortarGap * 0.5f;

                // Alternate 4 and 5 stones per course for authentic running-bond stagger
                int cols = (row % 2 == 0) ? 4 : 5;
                float[] weights = new float[cols];
                float wSum = 0f;
                for (int c = 0; c < cols; c++)
                {
                    float w = 0.78f + Hash(c, row, faceIdx * 17 + 11) * 0.48f;
                    // Shorter end-stones on odd rows create staggered half-bond joints
                    if (row % 2 == 1 && (c == 0 || c == cols - 1))
                    {
                        w *= 0.62f;
                    }
                    weights[c] = w;
                    wSum += w;
                }

                float cursorX = -halfL;
                for (int c = 0; c < cols; c++)
                {
                    float span = (weights[c] / wSum) * length;
                    float x0 = cursorX + mortarGap * 0.5f;
                    float x1 = cursorX + span - mortarGap * 0.5f;
                    cursorX += span;

                    float h1 = Hash(c * 13 + 3, row * 7 + 5, faceIdx * 31 + 2);
                    float h2 = Hash(c * 29 + 1, row * 11 + 9, faceIdx * 19 + 4);

                    // Strong varied stone relief (0.08f..0.18f proud of mortar core) + crisp chamfered bevels
                    float protrusion = 0.13f + h1 * 0.10f;
                    float bevel = 0.044f + h2 * 0.024f;

                    AddReliefStone(x0, x1, y0, y1, zBase, protrusion, bevel, faceSign, h1 * 0.8f, h2 * 0.8f);
                }
            }
        }

        // 3. Continuous overhanging beveled coping cornice ledge sealing the top of the wall
        AddBeveledSlab(
            0f,
            copingY,
            0f,
            length,
            copingH,
            thickness + 0.26f,
            topBevel: 0.07f,
            uOff: 0.2f,
            vOff: 0.3f);

        // 4. Crenelated medieval battlements placed cleanly on top of Y = height with zero overlap
        if (withBattlements)
        {
            float merlonBaseY = height;
            float merlonH = 0.72f;
            float merlonW = length * 0.30f;
            float merlonD = thickness * 0.66f;

            float leftMerlonX = -length * 0.25f;
            float rightMerlonX = length * 0.25f;
            float[] merlonOffsets = [leftMerlonX, rightMerlonX];

            for (int m = 0; m < merlonOffsets.Length; m++)
            {
                float mx = merlonOffsets[m];
                float jm = Hash(m, 17, 41);

                // Solid merlon body
                AddBeveledSlab(mx, merlonBaseY, 0f, merlonW, merlonH, merlonD, topBevel: 0.05f, uOff: jm * 0.5f, vOff: 0.15f);

                // Sloped overhanging stone capstone resting cleanly atop the merlon
                AddBeveledSlab(
                    mx,
                    merlonBaseY + merlonH,
                    0f,
                    merlonW + 0.14f,
                    0.18f,
                    merlonD + 0.16f,
                    topBevel: 0.07f,
                    uOff: jm * 0.8f,
                    vOff: 0.5f);
            }

            // Three separate low embrasure sills strictly in the gaps between merlons (zero overlap)
            float sillD = merlonD * 0.88f;
            float sillH = 0.20f;
            float leftEdge = leftMerlonX - merlonW * 0.5f;
            float leftInner = leftMerlonX + merlonW * 0.5f;
            float rightInner = rightMerlonX - merlonW * 0.5f;
            float rightEdge = rightMerlonX + merlonW * 0.5f;

            float sideSpan = leftEdge - (-halfL);
            if (sideSpan > 0.04f)
            {
                AddBeveledSlab((-halfL + leftEdge) * 0.5f, merlonBaseY, 0f, sideSpan, sillH, sillD, topBevel: 0.04f, uOff: 0.1f, vOff: 0.4f);
                AddBeveledSlab((rightEdge + halfL) * 0.5f, merlonBaseY, 0f, sideSpan, sillH, sillD, topBevel: 0.04f, uOff: 0.5f, vOff: 0.4f);
            }

            float centerSpan = rightInner - leftInner;
            if (centerSpan > 0.04f)
            {
                AddBeveledSlab(0f, merlonBaseY, 0f, centerSpan, sillH, sillD, topBevel: 0.04f, uOff: 0.3f, vOff: 0.4f);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Builds a grounded 3D fortified stone buttress pier with battered plinth, stacked quoined ashlar
    /// blocks, and a sloped weather-cap to break up long curtain wall runs.
    /// </summary>
    public static MeshData CreateStoneButtress(GraphicsDevice device, float width = 0.92f, float height = 4.18f, float depth = 2.26f)
    {
        var verts = new List<VertexPositionNormalTexture>(512);
        var indices = new List<int>(768);
        const float uvScale = 0.24f;

        void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u0, float v0, float u1, float v1)
        {
            Vector3 cross = Vector3.Cross(p1 - p0, p2 - p0);
            Vector3 normal = cross.LengthSquared() > 1e-10f ? Vector3.Normalize(cross) : Vector3.Up;
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(u0, v1)));
            verts.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(u1, v1)));
            verts.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(u1, v0)));
            verts.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(u0, v0)));
            // Clockwise front-facing winding for MonoGame CullCounterClockwise
            indices.AddRange([s, s + 2, s + 1, s, s + 3, s + 2]);
        }

        void AddQuoin(float yBottom, float sx, float sy, float sz, float topBevel, float uOff, float vOff)
        {
            float hx = sx * 0.5f;
            float hz = sz * 0.5f;
            float bev = MathF.Min(topBevel, MathF.Min(sx, MathF.Min(sy, sz)) * 0.25f);
            float yMid = yBottom + sy - bev;
            float yTop = yBottom + sy;

            float uW = sx * uvScale;
            float uD = sz * uvScale;
            float vH = (sy - bev) * uvScale;
            float vB = bev * uvScale;

            AddQuad(new(-hx, yBottom, hz), new(hx, yBottom, hz), new(hx, yMid, hz), new(-hx, yMid, hz), uOff, vOff, uOff + uW, vOff + vH);
            AddQuad(new(hx, yBottom, -hz), new(-hx, yBottom, -hz), new(-hx, yMid, -hz), new(hx, yMid, -hz), uOff, vOff, uOff + uW, vOff + vH);
            AddQuad(new(-hx, yBottom, -hz), new(-hx, yBottom, hz), new(-hx, yMid, hz), new(-hx, yMid, -hz), uOff, vOff, uOff + uD, vOff + vH);
            AddQuad(new(hx, yBottom, hz), new(hx, yBottom, -hz), new(hx, yMid, -hz), new(hx, yMid, hz), uOff, vOff, uOff + uD, vOff + vH);

            AddQuad(new(-hx, yMid, hz), new(hx, yMid, hz), new(hx - bev, yTop, hz - bev), new(-hx + bev, yTop, hz - bev), uOff, vOff, uOff + uW, vOff + vB);
            AddQuad(new(hx, yMid, -hz), new(-hx, yMid, -hz), new(-hx + bev, yTop, -hz + bev), new(hx - bev, yTop, -hz + bev), uOff, vOff, uOff + uW, vOff + vB);
            AddQuad(new(-hx, yMid, -hz), new(-hx, yMid, hz), new(-hx + bev, yTop, hz - bev), new(-hx + bev, yTop, -hz + bev), uOff, vOff, uOff + uD, vOff + vB);
            AddQuad(new(hx, yMid, hz), new(hx, yMid, -hz), new(hx - bev, yTop, -hz + bev), new(hx - bev, yTop, hz - bev), uOff, vOff, uOff + uD, vOff + vB);

            AddQuad(new(-hx + bev, yTop, hz - bev), new(hx - bev, yTop, hz - bev), new(hx - bev, yTop, -hz + bev), new(-hx + bev, yTop, -hz + bev), uOff, vOff, uOff + uW, vOff + uD);
        }

        // Heavy battered base footing seated cleanly above town floor (Y = 0.025)
        AddQuoin(0.025f, width + 0.26f, 0.695f, depth + 0.34f, 0.10f, 0.1f, 0.1f);

        // Solid stacked alternating quoined stone courses tapering slightly upward (no hollow gaps)
        int tiers = 5;
        float startY = 0.72f;
        float tierH = (height - 0.36f - startY) / tiers;
        for (int t = 0; t < tiers; t++)
        {
            float frac = t / (float)(tiers - 1);
            float taper = MathHelper.Lerp(1.0f, 0.88f, frac);
            float alt = (t % 2 == 0) ? 0.05f : -0.04f;
            AddQuoin(startY + t * tierH, width * taper + alt, tierH, depth * taper - alt * 0.8f, 0.05f, t * 0.23f, t * 0.19f);
        }

        // Carved overhanging pier cap sitting cleanly proud of the wall coping
        AddQuoin(height - 0.36f, width + 0.16f, 0.36f, depth * 0.94f + 0.16f, 0.095f, 0.4f, 0.3f);

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateFloorQuad(GraphicsDevice device, float size, float uvRepeat)
    {
        float h = size * 0.5f;
        var verts = new[]
        {
            new VertexPositionNormalTexture(new Vector3(-h, 0f, h), Vector3.Up, new Vector2(0f, uvRepeat)),
            new VertexPositionNormalTexture(new Vector3(h, 0f, h), Vector3.Up, new Vector2(uvRepeat, uvRepeat)),
            new VertexPositionNormalTexture(new Vector3(h, 0f, -h), Vector3.Up, new Vector2(uvRepeat, 0f)),
            new VertexPositionNormalTexture(new Vector3(-h, 0f, -h), Vector3.Up, new Vector2(0f, 0f)),
        };
        // Clockwise front-facing winding when viewed from +Y
        int[] indices = [0, 2, 1, 0, 3, 2];
        return new MeshData(device, verts, indices);
    }

    /// <summary>
    /// Grounded vertical billboard quad centered on X (-width/2..+width/2) rising from Y = 0 to Y = height.
    /// </summary>
    public static MeshData CreateVerticalQuad(GraphicsDevice device, float width = 1f, float height = 1f)
    {
        float hw = width * 0.5f;
        var verts = new[]
        {
            new VertexPositionNormalTexture(new Vector3(-hw, 0f, 0f), Vector3.Backward, new Vector2(0f, 1f)),
            new VertexPositionNormalTexture(new Vector3(hw, 0f, 0f), Vector3.Backward, new Vector2(1f, 1f)),
            new VertexPositionNormalTexture(new Vector3(hw, height, 0f), Vector3.Backward, new Vector2(1f, 0f)),
            new VertexPositionNormalTexture(new Vector3(-hw, height, 0f), Vector3.Backward, new Vector2(0f, 0f)),
        };
        int[] indices = [0, 2, 1, 0, 3, 2];
        return new MeshData(device, verts, indices);
    }

    /// <summary>
    /// Grounded 3-plane crossed grass clump (0°, 60°, 120°) anchored at Y = 0 rising to Y = height,
    /// using upward terrain-matched normals so blades blend smoothly with the grass ground.
    /// </summary>
    public static MeshData CreateGrassTuft(GraphicsDevice device, float width = 1f, float height = 1f)
    {
        var verts = new List<VertexPositionNormalTexture>(12);
        var indices = new List<int>(18);
        float hw = width * 0.5f;

        for (int i = 0; i < 3; i++)
        {
            float angle = i * (MathF.PI / 3f);
            float dx = MathF.Cos(angle) * hw;
            float dz = MathF.Sin(angle) * hw;
            int s = verts.Count;

            verts.Add(new VertexPositionNormalTexture(new Vector3(-dx, 0f, -dz), Vector3.Up, new Vector2(0f, 1f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(dx, 0f, dz), Vector3.Up, new Vector2(1f, 1f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(dx, height, dz), Vector3.Up, new Vector2(1f, 0f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(-dx, height, -dz), Vector3.Up, new Vector2(0f, 0f)));
            indices.AddRange([s, s + 2, s + 1, s, s + 3, s + 2]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Builds a normalized 1x1 tileable 3D road bay (X: -0.5..+0.5 road width, Z: -0.5..+0.5 road length)
    /// with 1:1 UVs (U across width, V along length), a gentle cambered roadbed crown, and optional
    /// chamfered 3D stone curbstones flanking the outer margins.
    /// </summary>
    public static MeshData CreateRoadSegmentTile(GraphicsDevice device, bool withStoneCurbs)
    {
        var verts = new List<VertexPositionNormalTexture>(64);
        var indices = new List<int>(96);

        // Cross-section profile points (x, y) from left (-0.5) to right (+0.5)
        (float x, float y)[] profile = withStoneCurbs
            ? [
                (-0.500f, 0.000f),
                (-0.492f, 0.068f),
                (-0.440f, 0.068f),
                (-0.430f, 0.026f),
                (-0.240f, 0.032f),
                ( 0.000f, 0.038f),
                ( 0.240f, 0.032f),
                ( 0.430f, 0.026f),
                ( 0.440f, 0.068f),
                ( 0.492f, 0.068f),
                ( 0.500f, 0.000f),
            ]
            : [
                (-0.500f, 0.000f),
                (-0.420f, 0.018f),
                (-0.220f, 0.024f),
                ( 0.000f, 0.030f),
                ( 0.220f, 0.024f),
                ( 0.420f, 0.018f),
                ( 0.500f, 0.000f),
            ];

        for (int i = 0; i < profile.Length - 1; i++)
        {
            var (x0, y0) = profile[i];
            var (x1, y1) = profile[i + 1];

            Vector3 p0 = new(x0, y0, 0.5f);
            Vector3 p1 = new(x1, y1, 0.5f);
            Vector3 p2 = new(x1, y1, -0.5f);
            Vector3 p3 = new(x0, y0, -0.5f);

            Vector3 cross = Vector3.Cross(p2 - p0, p1 - p0);
            Vector3 normal = cross.LengthSquared() > 1e-10f ? Vector3.Normalize(cross) : Vector3.Up;

            float u0 = x0 + 0.5f;
            float u1 = x1 + 0.5f;

            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(u0, 1f)));
            verts.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(u1, 1f)));
            verts.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(u1, 0f)));
            verts.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(u0, 0f)));
            // Clockwise front-facing winding when viewed from +Y
            indices.AddRange([s, s + 2, s + 1, s, s + 3, s + 2]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateCylinder(GraphicsDevice device, float bottomRadius, float topRadius, float height, int segments = 16, bool capped = true)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float halfH = height * 0.5f;
        float slope = (bottomRadius - topRadius) / MathF.Max(0.001f, height);

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * MathHelper.TwoPi;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            var normal = Vector3.Normalize(new Vector3(cos, slope, sin));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * bottomRadius, -halfH, sin * bottomRadius), normal, new Vector2(u * 2f, 1f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * topRadius, halfH, sin * topRadius), normal, new Vector2(u * 2f, 0f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int b0 = i * 2;
            int t0 = b0 + 1;
            int b1 = b0 + 2;
            int t1 = b0 + 3;
            indices.AddRange([b0, b1, t1, b0, t1, t0]);
        }

        if (capped)
        {
            if (topRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new VertexPositionNormalTexture(new Vector3(0f, halfH, 0f), Vector3.Up, new Vector2(0.5f, 0.5f)));
                int ringStart = verts.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (i / (float)segments) * MathHelper.TwoPi;
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    verts.Add(new VertexPositionNormalTexture(
                        new Vector3(cos * topRadius, halfH, sin * topRadius),
                        Vector3.Up,
                        new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f)));
                }
                for (int i = 0; i < segments; i++)
                {
                    indices.AddRange([centerIdx, ringStart + i, ringStart + i + 1]);
                }
            }

            if (bottomRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new VertexPositionNormalTexture(new Vector3(0f, -halfH, 0f), Vector3.Down, new Vector2(0.5f, 0.5f)));
                int ringStart = verts.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (i / (float)segments) * MathHelper.TwoPi;
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    verts.Add(new VertexPositionNormalTexture(
                        new Vector3(cos * bottomRadius, -halfH, sin * bottomRadius),
                        Vector3.Down,
                        new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f)));
                }
                for (int i = 0; i < segments; i++)
                {
                    indices.AddRange([centerIdx, ringStart + i + 1, ringStart + i]);
                }
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateSphere(GraphicsDevice device, float radius = 0.5f, int slices = 16, int stacks = 12)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int stack = 0; stack <= stacks; stack++)
        {
            float v = stack / (float)stacks;
            float phi = v * MathHelper.Pi;
            float y = MathF.Cos(phi);
            float r = MathF.Sin(phi);

            for (int slice = 0; slice <= slices; slice++)
            {
                float u = slice / (float)slices;
                float theta = u * MathHelper.TwoPi;
                float x = r * MathF.Cos(theta);
                float z = r * MathF.Sin(theta);

                var normal = new Vector3(x, y, z);
                verts.Add(new VertexPositionNormalTexture(normal * radius, normal, new Vector2(u, v)));
            }
        }

        int stride = slices + 1;
        for (int stack = 0; stack < stacks; stack++)
        {
            for (int slice = 0; slice < slices; slice++)
            {
                int a = stack * stride + slice;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, b, d, d, b, c]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateFlatRing(GraphicsDevice device, float innerRadius, float outerRadius, int segments = 32)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * MathHelper.TwoPi;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * innerRadius, 0f, sin * innerRadius), Vector3.Up, new Vector2(u, 0f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * outerRadius, 0f, sin * outerRadius), Vector3.Up, new Vector2(u, 1f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = i * 2;
            int o0 = i0 + 1;
            int i1 = i0 + 2;
            int o1 = i0 + 3;
            indices.AddRange([i0, o0, o1, i0, o1, i1]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateCrescentArc(GraphicsDevice device, float innerRadius, float outerRadius, float arcAngleRadians, int segments = 18)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float halfArc = arcAngleRadians * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angle = -halfArc + t * arcAngleRadians;
            float taper = MathF.Sin(t * MathF.PI);
            float rIn = MathHelper.Lerp(outerRadius, innerRadius, taper);
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * rIn, 0f, sin * rIn), Vector3.Up, new Vector2(t, 0f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * outerRadius, 0.08f * taper, sin * outerRadius), Vector3.Up, new Vector2(t, 1f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = i * 2;
            int o0 = i0 + 1;
            int i1 = i0 + 2;
            int o1 = i0 + 3;
            indices.AddRange([i0, o0, o1, i0, o1, i1]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateCrystalShard(GraphicsDevice device, float radius = 0.25f, float height = 1.2f)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        int sides = 6;
        float midY = height * 0.35f;

        Vector3 top = new(0f, height, 0f);
        Vector3 bottom = Vector3.Zero;

        for (int i = 0; i < sides; i++)
        {
            float a0 = (i / (float)sides) * MathHelper.TwoPi;
            float a1 = ((i + 1) / (float)sides) * MathHelper.TwoPi;

            Vector3 p0 = new(MathF.Cos(a0) * radius, midY, MathF.Sin(a0) * radius);
            Vector3 p1 = new(MathF.Cos(a1) * radius, midY, MathF.Sin(a1) * radius);

            Vector3 nTop = Vector3.Normalize(Vector3.Cross(p1 - top, p0 - top));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(top, nTop, new Vector2(0.5f, 0f)));
            verts.Add(new VertexPositionNormalTexture(p1, nTop, new Vector2(1f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p0, nTop, new Vector2(0f, 0.6f)));
            indices.AddRange([s, s + 2, s + 1]);

            Vector3 nBot = Vector3.Normalize(Vector3.Cross(p0 - bottom, p1 - bottom));
            int s2 = verts.Count;
            verts.Add(new VertexPositionNormalTexture(bottom, nBot, new Vector2(0.5f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p0, nBot, new Vector2(0f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p1, nBot, new Vector2(1f, 0.6f)));
            indices.AddRange([s2, s2 + 2, s2 + 1]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted anatomical torso (broad chest, tapered waist, flared hip) using lofted elliptical rings.
    /// Centered vertically from Y = -0.5 to +0.5.
    /// </summary>
    public static MeshData CreateTaperedTorso(GraphicsDevice device, int radialSegments = 16)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.50f, 0.28f, 0.22f),
            (-0.36f, 0.36f, 0.26f),
            (-0.14f, 0.31f, 0.23f),
            (0.16f, 0.44f, 0.31f),
            (0.38f, 0.48f, 0.29f),
            (0.50f, 0.24f, 0.20f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Smoothly rounded, slightly tapered capsule for armored or muscular limbs.
    /// Runs vertically from Y = -0.5 to +0.5.
    /// </summary>
    public static MeshData CreateLimbCapsule(GraphicsDevice device, float bottomRadius = 0.28f, float topRadius = 0.38f, int radialSegments = 12)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.50f, 0.04f, 0.04f),
            (-0.42f, bottomRadius * 0.85f, bottomRadius * 0.85f),
            (-0.24f, bottomRadius, bottomRadius),
            (0.18f, topRadius, topRadius * 0.96f),
            (0.42f, topRadius * 0.82f, topRadius * 0.82f),
            (0.50f, 0.04f, 0.04f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Flared medieval robe / battle skirt with organic vertical cloth drapery pleats.
    /// Runs from Y = 0 (hem) to Y = 1 (waist).
    /// </summary>
    public static MeshData CreatePleatedRobe(GraphicsDevice device, float hemRadius = 0.58f, float waistRadius = 0.30f, int radialSegments = 24)
    {
        (float y, float rx, float rz)[] profile =
        [
            (0.00f, hemRadius, hemRadius * 0.96f),
            (0.22f, MathHelper.Lerp(hemRadius, waistRadius, 0.22f), MathHelper.Lerp(hemRadius, waistRadius, 0.22f) * 0.95f),
            (0.52f, MathHelper.Lerp(hemRadius, waistRadius, 0.55f), MathHelper.Lerp(hemRadius, waistRadius, 0.55f) * 0.94f),
            (0.82f, MathHelper.Lerp(hemRadius, waistRadius, 0.85f), MathHelper.Lerp(hemRadius, waistRadius, 0.85f) * 0.92f),
            (1.00f, waistRadius, waistRadius * 0.90f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0.045f, pleatFrequency: 7);
    }

    /// <summary>
    /// Curved domed gothic shoulder pauldron shell.
    /// </summary>
    public static MeshData CreateSculptedPauldron(GraphicsDevice device, int radialSegments = 14)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.34f, 0.56f, 0.50f),
            (-0.12f, 0.50f, 0.46f),
            (0.12f, 0.42f, 0.40f),
            (0.32f, 0.24f, 0.24f),
            (0.42f, 0.03f, 0.03f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Smoothly sweeping tapered 3D horn curving upward and outward (+X, +Y).
    /// </summary>
    public static MeshData CreateCurvedHorn(GraphicsDevice device, int lengthSteps = 10, int radialSegments = 10)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int i = 0; i <= lengthSteps; i++)
        {
            float t = i / (float)lengthSteps;
            float r = MathHelper.Lerp(0.16f, 0.015f, MathF.Pow(t, 0.85f));
            Vector3 center = new(MathF.Sin(t * 1.35f) * 0.42f, t * 0.78f, -MathF.Pow(t, 2f) * 0.22f);

            float tNext = Math.Min(1f, t + 0.05f);
            Vector3 next = new(MathF.Sin(tNext * 1.35f) * 0.42f, tNext * 0.78f, -MathF.Pow(tNext, 2f) * 0.22f);
            Vector3 tangent = Vector3.Normalize(next - center + new Vector3(0.0001f, 0.01f, 0f));
            Vector3 right = Vector3.Normalize(Vector3.Cross(tangent, Vector3.Forward));
            Vector3 up = Vector3.Normalize(Vector3.Cross(right, tangent));

            for (int j = 0; j <= radialSegments; j++)
            {
                float u = j / (float)radialSegments;
                float a = u * MathHelper.TwoPi;
                Vector3 normal = Vector3.Normalize(right * MathF.Cos(a) + up * MathF.Sin(a));
                verts.Add(new VertexPositionNormalTexture(center + normal * r, normal, new Vector2(u, t)));
            }
        }

        int stride = radialSegments + 1;
        for (int i = 0; i < lengthSteps; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int a = i * stride + j;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, b, d, d, b, c]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Forged 3D greatsword blade (diamond cross-section tapering to a sharp point along +Y).
    /// Origin at base of blade (Y = 0), tip at Y = 1.85.
    /// </summary>
    public static MeshData CreateGreatswordBlade(GraphicsDevice device)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        (float y, float hw, float ht)[] stations =
        [
            (0.00f, 0.115f, 0.038f),
            (0.35f, 0.105f, 0.036f),
            (1.42f, 0.075f, 0.028f),
            (1.85f, 0.004f, 0.004f)
        ];

        void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float v0, float v1)
        {
            Vector3 n = Vector3.Normalize(Vector3.Cross(p1 - p0, p3 - p0));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, n, new Vector2(0f, v0)));
            verts.Add(new VertexPositionNormalTexture(p1, n, new Vector2(1f, v0)));
            verts.Add(new VertexPositionNormalTexture(p2, n, new Vector2(1f, v1)));
            verts.Add(new VertexPositionNormalTexture(p3, n, new Vector2(0f, v1)));
            indices.AddRange([s, s + 2, s + 1, s, s + 3, s + 2]);
        }

        for (int i = 0; i < stations.Length - 1; i++)
        {
            var a = stations[i];
            var b = stations[i + 1];
            float v0 = a.y / 1.85f;
            float v1 = b.y / 1.85f;

            Vector3 aL = new(-a.hw, a.y, 0f);
            Vector3 aR = new(a.hw, a.y, 0f);
            Vector3 aF = new(0f, a.y, a.ht);
            Vector3 aB = new(0f, a.y, -a.ht);

            Vector3 bL = new(-b.hw, b.y, 0f);
            Vector3 bR = new(b.hw, b.y, 0f);
            Vector3 bF = new(0f, b.y, b.ht);
            Vector3 bB = new(0f, b.y, -b.ht);

            AddQuad(aL, aF, bF, bL, v0, v1);
            AddQuad(aF, aR, bR, bF, v0, v1);
            AddQuad(aR, aB, bB, bR, v0, v1);
            AddQuad(aB, aL, bL, bB, v0, v1);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted medieval heater / kite shield facing +X (outer convex face along +X).
    /// </summary>
    public static MeshData CreateKiteShield(GraphicsDevice device)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        Vector2[] contour =
        [
            new(0.00f, -0.52f),
            new(-0.26f, -0.14f),
            new(-0.32f, 0.30f),
            new(-0.24f, 0.44f),
            new(0.24f, 0.44f),
            new(0.32f, 0.30f),
            new(0.26f, -0.14f)
        ];

        Vector3 frontCenter = new(0.09f, 0.05f, 0f);
        Vector3 backCenter = new(-0.04f, 0.05f, 0f);

        int nCount = contour.Length;
        for (int i = 0; i < nCount; i++)
        {
            Vector2 c0 = contour[i];
            Vector2 c1 = contour[(i + 1) % nCount];

            Vector3 f0 = new(0.03f, c0.Y, c0.X);
            Vector3 f1 = new(0.03f, c1.Y, c1.X);
            Vector3 b0 = new(-0.04f, c0.Y, c0.X);
            Vector3 b1 = new(-0.04f, c1.Y, c1.X);

            Vector3 nf = Vector3.Normalize(Vector3.Cross(f1 - frontCenter, f0 - frontCenter));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(frontCenter, nf, new Vector2(0.5f, 0.5f)));
            verts.Add(new VertexPositionNormalTexture(f1, nf, new Vector2(0.5f + c1.X, 0.5f - c1.Y)));
            verts.Add(new VertexPositionNormalTexture(f0, nf, new Vector2(0.5f + c0.X, 0.5f - c0.Y)));
            indices.AddRange([s, s + 2, s + 1]);

            Vector3 nb = Vector3.Normalize(Vector3.Cross(b0 - backCenter, b1 - backCenter));
            int sb = verts.Count;
            verts.Add(new VertexPositionNormalTexture(backCenter, nb, new Vector2(0.5f, 0.5f)));
            verts.Add(new VertexPositionNormalTexture(b0, nb, new Vector2(0.5f + c0.X, 0.5f - c0.Y)));
            verts.Add(new VertexPositionNormalTexture(b1, nb, new Vector2(0.5f + c1.X, 0.5f - c1.Y)));
            indices.AddRange([sb, sb + 2, sb + 1]);

            Vector3 nr = Vector3.Normalize(Vector3.Cross(f0 - b0, b1 - b0));
            int sr = verts.Count;
            verts.Add(new VertexPositionNormalTexture(b0, nr, new Vector2(0f, 0f)));
            verts.Add(new VertexPositionNormalTexture(f0, nr, new Vector2(1f, 0f)));
            verts.Add(new VertexPositionNormalTexture(f1, nr, new Vector2(1f, 1f)));
            verts.Add(new VertexPositionNormalTexture(b1, nr, new Vector2(0f, 1f)));
            indices.AddRange([sr, sr + 2, sr + 1, sr, sr + 3, sr + 2]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Gothic spiked crown ring for the Crypt Warden Boss.
    /// </summary>
    public static MeshData CreateSpikedCrown(GraphicsDevice device, int spikes = 8)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float rBase = 0.34f;
        float rTop = 0.38f;
        int steps = spikes * 2;

        for (int i = 0; i < steps; i++)
        {
            float a0 = (i / (float)steps) * MathHelper.TwoPi;
            float a1 = ((i + 1) / (float)steps) * MathHelper.TwoPi;
            float h0 = (i % 2 == 0) ? 0.32f : 0.14f;
            float h1 = ((i + 1) % 2 == 0) ? 0.32f : 0.14f;

            Vector3 p0 = new(MathF.Cos(a0) * rBase, 0f, MathF.Sin(a0) * rBase);
            Vector3 p1 = new(MathF.Cos(a1) * rBase, 0f, MathF.Sin(a1) * rBase);
            Vector3 p2 = new(MathF.Cos(a1) * rTop, h1, MathF.Sin(a1) * rTop);
            Vector3 p3 = new(MathF.Cos(a0) * rTop, h0, MathF.Sin(a0) * rTop);

            Vector3 nOut = Vector3.Normalize(new Vector3(MathF.Cos((a0 + a1) * 0.5f), 0.15f, MathF.Sin((a0 + a1) * 0.5f)));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, nOut, new Vector2(0f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p1, nOut, new Vector2(1f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p2, nOut, new Vector2(1f, 0f)));
            verts.Add(new VertexPositionNormalTexture(p3, nOut, new Vector2(0f, 0f)));
            indices.AddRange([s, s + 1, s + 2, s, s + 2, s + 3]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted medieval Gothic knight armet/sallet helmet facing +Z:
    /// pointed angular visor prow, recessed eye-slit channel, overhanging brow,
    /// central crown keel, tapered bevor chin, and flared back neck-guard.
    /// </summary>
    public static MeshData CreateKnightHelm(GraphicsDevice device, int slices = 24, int stacks = 18)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float x = nx * 0.205f;
            float y = ny * 0.265f;
            float z = nz * 0.225f;

            // Taper lower jaw/bevor inward toward chin while keeping front chin sharp
            if (ny < 0f)
            {
                float jawT = Math.Clamp(-ny, 0f, 1f);
                x *= MathHelper.Lerp(1f, 0.72f, jawT * 0.85f);
                if (nz > 0f)
                {
                    z += nz * jawT * 0.045f * (1f - absX * 0.6f);
                }
            }

            // Pointed Gothic visor prow along +Z centerline
            if (nz > 0.12f)
            {
                float front = (nz - 0.12f) / 0.88f;
                float centerRidge = MathF.Pow(MathF.Max(0f, 1f - absX * 1.45f), 1.4f);
                float visorBand = MathF.Exp(-MathF.Pow((ny + 0.12f) / 0.44f, 2f));
                z += front * centerRidge * visorBand * 0.085f;

                // Recessed horizontal eye-slit channel
                float slitBand = MathF.Exp(-MathF.Pow((ny - 0.09f) / 0.11f, 2f));
                float slitWidth = MathF.Max(0f, 1f - MathF.Pow(absX / 0.72f, 2f));
                z -= front * slitBand * slitWidth * 0.036f;

                // Overhanging armored brow ridge above visor
                float browBand = MathF.Exp(-MathF.Pow((ny - 0.27f) / 0.11f, 2f));
                z += front * browBand * 0.032f;
            }

            // Subtle central crown keel ridge along top of helm
            if (ny > 0.25f)
            {
                float keel = MathF.Exp(-MathF.Pow(absX / 0.22f, 2f)) * ((ny - 0.25f) / 0.75f);
                y += keel * 0.032f;
                z += nz * keel * 0.018f;
            }

            // Flared Gothic sallet neck-guard at back-bottom (-Z)
            if (nz < -0.10f && ny < -0.15f)
            {
                float back = Math.Clamp((-nz - 0.10f) / 0.90f, 0f, 1f);
                float low = Math.Clamp((-ny - 0.15f) / 0.85f, 0f, 1f);
                z -= back * low * 0.075f;
                x *= 1f + back * low * 0.16f;
                y -= back * low * 0.03f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Anatomical 3D humanoid skull facing +Z:
    /// elongated cranium, pinched temples, overhanging brow ridge, deeply recessed eye sockets,
    /// flared zygomatic cheekbones, hollowed cheeks, nasal bridge/cavity, and tapered mandible.
    /// </summary>
    public static MeshData CreateSculptedSkull(GraphicsDevice device, int slices = 26, int stacks = 20)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float x = nx * 0.185f;
            float y = ny * 0.235f;
            float z = nz * 0.215f;

            // Fuller occipital cranium at upper back (-Z)
            if (nz < 0f && ny > -0.15f)
            {
                float back = -nz;
                float upper = Math.Clamp((ny + 0.15f) / 1.15f, 0f, 1f);
                z -= back * upper * 0.035f;
            }

            // Pinched temples on sides of forehead
            if (absX > 0.55f && ny > 0.05f && ny < 0.65f && nz > -0.15f)
            {
                float temple = MathF.Exp(-MathF.Pow((ny - 0.30f) / 0.22f, 2f)) * ((absX - 0.55f) / 0.45f);
                x -= MathF.Sign(nx) * temple * 0.018f;
            }

            // Dramatic skull-base cutaway at back-bottom & narrow tapered jaw/mandible in front
            if (ny < 0f)
            {
                float low = -ny;
                if (nz < 0.10f)
                {
                    // Base of cranium curves up sharply behind jaw
                    float back = Math.Clamp((0.10f - nz) / 1.10f, 0f, 1f);
                    y += back * low * 0.075f;
                    z += back * low * 0.055f;
                    x *= MathHelper.Lerp(1f, 0.55f, back * low);
                }
                else
                {
                    // Narrow mandible & protruding chin
                    float front = Math.Clamp((nz - 0.10f) / 0.90f, 0f, 1f);
                    x *= MathHelper.Lerp(1f, 0.60f, MathF.Pow(low, 0.85f));
                    z += front * low * 0.055f * (1f - absX * 0.45f);
                    y -= front * low * 0.035f;
                }
            }

            // Facial sculpting on front hemisphere (+Z)
            if (nz > 0.15f)
            {
                float front = (nz - 0.15f) / 0.85f;

                // Prominent brow ridge
                float brow = MathF.Exp(-MathF.Pow((ny - 0.24f) / 0.11f, 2f)) * MathF.Max(0f, 1f - MathF.Pow(absX / 0.82f, 2f));
                z += front * brow * 0.034f;

                // Deeply recessed left & right eye sockets
                float dxEye = absX - 0.35f;
                float dyEye = ny - 0.04f;
                float eyeSocket = MathF.Exp(-(dxEye * dxEye / 0.032f + dyEye * dyEye / 0.022f));
                z -= front * eyeSocket * 0.072f;

                // Prominent zygomatic cheekbones below outer eyes
                float dxCheek = absX - 0.64f;
                float dyCheek = ny + 0.11f;
                float cheekBone = MathF.Exp(-(dxCheek * dxCheek / 0.045f + dyCheek * dyCheek / 0.025f));
                x += MathF.Sign(nx) * front * cheekBone * 0.032f;
                z += front * cheekBone * 0.028f;

                // Hollowed cheeks beneath cheekbones
                float dxHollow = absX - 0.50f;
                float dyHollow = ny + 0.34f;
                float hollow = MathF.Exp(-(dxHollow * dxHollow / 0.045f + dyHollow * dyHollow / 0.035f));
                x -= MathF.Sign(nx) * front * hollow * 0.028f;
                z -= front * hollow * 0.022f;

                // Nasal bridge and dark recessed piriform nasal cavity
                float noseBridge = MathF.Exp(-(absX * absX / 0.015f + MathF.Pow(ny - 0.05f, 2f) / 0.018f));
                z += front * noseBridge * 0.026f;

                float noseCavity = MathF.Exp(-(absX * absX / 0.016f + MathF.Pow(ny + 0.14f, 2f) / 0.016f));
                z -= front * noseCavity * 0.038f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted medieval pointed cultist hood/cowl facing +Z:
    /// flared draped collar, peaked overhanging Gothic front arch, deeply recessed shadowed face opening,
    /// soft cloth folds, and a sweeping pointed back tail.
    /// </summary>
    public static MeshData CreateCultistHood(GraphicsDevice device, int slices = 24, int stacks = 18)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float x = nx * 0.225f;
            float y = ny * 0.255f;
            float z = nz * 0.245f;

            // Flared collar draping over shoulders at bottom
            if (ny < -0.30f)
            {
                float collar = Math.Clamp((-ny - 0.30f) / 0.70f, 0f, 1f);
                float angle = MathF.Atan2(nz, nx);
                float fold = MathF.Sin(angle * 6f) * 0.014f * collar;
                x *= 1f + collar * 0.42f;
                z *= 1f + collar * 0.35f;
                x += nx * fold;
                z += nz * fold;
            }

            // Pointed overhanging Gothic cowl peak above the brow (+Z, +Y)
            if (nz > 0.10f)
            {
                float front = (nz - 0.10f) / 0.90f;
                float archPeak = MathF.Exp(-MathF.Pow(absX / 0.45f, 2f)) * MathF.Exp(-MathF.Pow((ny - 0.42f) / 0.28f, 2f));
                z += front * archPeak * 0.105f;
                y += front * archPeak * 0.055f;

                // Deeply recessed shadowed face opening inside the cowl
                float faceOpen = MathF.Exp(-(absX * absX / 0.24f + MathF.Pow(ny + 0.06f, 2f) / 0.18f));
                z -= front * faceOpen * 0.105f;
            }

            // Sweeping pointed medieval hood tail extending backward (-Z)
            if (nz < 0.05f && ny > -0.25f)
            {
                float back = Math.Clamp((0.05f - nz) / 1.05f, 0f, 1f);
                float tailHeight = MathF.Exp(-MathF.Pow((ny - 0.36f) / 0.46f, 2f));
                float taper = MathF.Pow(back, 1.35f) * tailHeight;
                z -= taper * 0.27f;
                y += taper * 0.07f;
                x *= MathHelper.Lerp(1f, 0.38f, taper * 0.85f);
            }

            // Subtle vertical cloth drapery creases on hood sides
            float sideCrease = MathF.Sin(ny * 9f + absX * 5f) * 0.009f * (1f - MathF.Abs(ny));
            x += MathF.Sign(nx) * sideCrease;

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted feral demon head facing +Z (for the Abyssal Brute):
    /// heavy sloped cranium with sagittal bone crest, thick V-shaped overhanging brows,
    /// recessed molten eye sockets, flared cheekbones, and a brutal jutting underbite jaw.
    /// </summary>
    public static MeshData CreateDemonHead(GraphicsDevice device, int slices = 24, int stacks = 18)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float x = nx * 0.245f;
            float y = ny * 0.245f;
            float z = nz * 0.255f;

            // Narrower, sloped armored crown with central sagittal bone ridge
            if (ny > 0.20f)
            {
                float top = (ny - 0.20f) / 0.80f;
                x *= MathHelper.Lerp(1f, 0.72f, top);
                float crest = MathF.Exp(-MathF.Pow(absX / 0.24f, 2f)) * top;
                y += crest * 0.048f;
            }

            // Thick hunched bull-neck merging at back-bottom (-Z)
            if (nz < -0.10f && ny < 0.15f)
            {
                float back = Math.Clamp((-nz - 0.10f) / 0.90f, 0f, 1f);
                float low = Math.Clamp((0.15f - ny) / 1.15f, 0f, 1f);
                z -= back * low * 0.08f;
                x *= 1f + back * low * 0.18f;
            }

            // Heavy front facial anatomy: V-brow, recessed eyes, flared jaw, jutting snout/underbite
            if (nz > 0.10f)
            {
                float front = (nz - 0.10f) / 0.90f;

                // Angry V-shaped overhanging brow (dips toward center nose)
                float browY = 0.20f + absX * 0.14f;
                float brow = MathF.Exp(-MathF.Pow((ny - browY) / 0.11f, 2f)) * MathF.Max(0f, 1f - MathF.Pow(absX / 0.85f, 2f));
                z += front * brow * 0.062f;
                y += front * brow * 0.015f;

                // Deeply recessed feral eye sockets
                float dxEye = absX - 0.36f;
                float dyEye = ny - 0.04f;
                float eyeSocket = MathF.Exp(-(dxEye * dxEye / 0.036f + dyEye * dyEye / 0.022f));
                z -= front * eyeSocket * 0.060f;

                // Brutal jutting snout & heavy underbite mandible
                if (ny < 0.02f)
                {
                    float jawT = Math.Clamp((0.02f - ny) / 1.02f, 0f, 1f);
                    float snout = MathF.Exp(-MathF.Pow((ny + 0.34f) / 0.34f, 2f)) * MathF.Max(0f, 1f - absX * 0.65f);
                    z += front * snout * 0.105f;
                    y -= front * jawT * 0.035f;
                }

                // Wide angular jaw hinges / cheekbones
                float jawFlare = MathF.Exp(-(MathF.Pow(absX - 0.68f, 2f) / 0.055f + MathF.Pow(ny + 0.24f, 2f) / 0.055f));
                x += MathF.Sign(nx) * front * jawFlare * 0.042f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted medieval Gothic plate cuirass torso facing +Z:
    /// broad forged pectoral plates, central sternum keel ridge, tapered wasp-waist,
    /// subtle abdominal lames, flared hip fauld rim, and contoured shoulder blades in back.
    /// </summary>
    public static MeshData CreateCuirassTorso(GraphicsDevice device, int slices = 24, int stacks = 18)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float y = ny * 0.50f;

            float chestCurve = MathF.Exp(-MathF.Pow((ny - 0.32f) / 0.52f, 2f));
            float hipFlare = MathF.Exp(-MathF.Pow((ny + 0.78f) / 0.28f, 2f));
            float waistPinch = MathF.Exp(-MathF.Pow((ny + 0.38f) / 0.32f, 2f));

            float rx = 0.34f + chestCurve * 0.16f + hipFlare * 0.06f - waistPinch * 0.06f;
            float rz = 0.23f + chestCurve * 0.10f + hipFlare * 0.03f - waistPinch * 0.04f;

            float x = nx * rx;
            float z = nz * rz;

            // Front breastplate keel ridge & sculpted pectoral bevels (+Z)
            if (nz > 0.08f)
            {
                float front = (nz - 0.08f) / 0.92f;
                float keel = MathF.Exp(-MathF.Pow(absX / 0.22f, 2f)) * MathF.Exp(-MathF.Pow((ny - 0.18f) / 0.58f, 2f));
                z += front * keel * 0.055f;

                float pec = MathF.Exp(-(MathF.Pow(absX - 0.44f, 2f) / 0.09f + MathF.Pow(ny - 0.32f, 2f) / 0.07f));
                z += front * pec * 0.028f;

                if (ny < -0.15f && ny > -0.82f)
                {
                    float lame = MathF.Sin(ny * 26f) * 0.008f;
                    z += front * lame;
                }
            }

            // Sculpted backplate shoulder blades & central spine channel (-Z)
            if (nz < -0.10f)
            {
                float back = (-nz - 0.10f) / 0.90f;
                float scapula = MathF.Exp(-(MathF.Pow(absX - 0.42f, 2f) / 0.08f + MathF.Pow(ny - 0.30f, 2f) / 0.09f));
                z -= back * scapula * 0.024f;
                float spineGroove = MathF.Exp(-MathF.Pow(absX / 0.14f, 2f)) * (1f - MathF.Abs(ny));
                z += back * spineGroove * 0.015f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted anatomical human head facing +Z for Town NPCs:
    /// natural cranium, brow ridge, recessed eye sockets, defined nose bridge and tip,
    /// cheekbones, tapered jawline and chin, and subtle ears.
    /// </summary>
    public static MeshData CreateHumanHead(GraphicsDevice device, int slices = 24, int stacks = 18)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float absX = MathF.Abs(nx);
            float x = nx * 0.175f;
            float y = ny * 0.225f;
            float z = nz * 0.200f;

            // Fuller back cranium
            if (nz < 0f && ny > -0.20f)
            {
                z -= (-nz) * Math.Clamp((ny + 0.20f) / 1.20f, 0f, 1f) * 0.028f;
            }

            // Taper lower face into realistic jawline and chin
            if (ny < -0.05f)
            {
                float low = Math.Clamp((-ny - 0.05f) / 0.95f, 0f, 1f);
                x *= MathHelper.Lerp(1f, 0.62f, MathF.Pow(low, 0.9f));
                if (nz > 0.10f)
                {
                    float chin = MathF.Exp(-(absX * absX / 0.09f + MathF.Pow(ny + 0.72f, 2f) / 0.05f));
                    z += chin * 0.032f;
                }
                else
                {
                    float back = Math.Clamp((0.10f - nz) / 1.10f, 0f, 1f);
                    y += back * low * 0.045f;
                }
            }

            // Facial features on front (+Z)
            if (nz > 0.15f)
            {
                float front = (nz - 0.15f) / 0.85f;

                float brow = MathF.Exp(-MathF.Pow((ny - 0.22f) / 0.10f, 2f)) * MathF.Max(0f, 1f - MathF.Pow(absX / 0.78f, 2f));
                z += front * brow * 0.022f;

                float dxEye = absX - 0.34f;
                float dyEye = ny - 0.06f;
                float eyeSocket = MathF.Exp(-(dxEye * dxEye / 0.035f + dyEye * dyEye / 0.022f));
                z -= front * eyeSocket * 0.026f;

                float nose = MathF.Exp(-(absX * absX / 0.014f + MathF.Pow(ny + 0.08f, 2f) / 0.032f));
                z += front * nose * 0.042f;

                float cheek = MathF.Exp(-(MathF.Pow(absX - 0.56f, 2f) / 0.045f + MathF.Pow(ny + 0.12f, 2f) / 0.032f));
                x += MathF.Sign(nx) * front * cheek * 0.016f;
                z += front * cheek * 0.014f;

                float lips = MathF.Exp(-(absX * absX / 0.055f + MathF.Pow(ny + 0.38f, 2f) / 0.015f));
                z += front * lips * 0.018f;
            }

            // Subtle ears on sides
            if (absX > 0.78f && MathF.Abs(ny + 0.02f) < 0.28f && MathF.Abs(nz + 0.05f) < 0.26f)
            {
                float ear = MathF.Exp(-(MathF.Pow(ny + 0.02f, 2f) / 0.022f + MathF.Pow(nz + 0.05f, 2f) / 0.018f));
                x += MathF.Sign(nx) * ear * 0.026f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted medieval full beard hanging from the jaw (+Z front, tapering down along -Y).
    /// </summary>
    public static MeshData CreateBeard(GraphicsDevice device, int slices = 16, int stacks = 12)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float t = (1f - ny) * 0.5f;
            float taper = MathHelper.Lerp(1.0f, 0.28f, MathF.Pow(t, 1.15f));
            float x = nx * 0.155f * taper;
            float y = -t * 0.30f;
            float z = nz * 0.105f * taper + 0.05f * (1f - t * 0.4f);

            float lockWave = MathF.Sin(nx * 14f) * 0.008f * (1f - t * 0.5f);
            z += MathF.Max(0f, nz) * lockWave;

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Curved, softly rippled double-sided cloth cape segment hanging from Y = 0 down to Y = -1.
    /// Replaces flat box slabs with organic medieval drapery folds.
    /// </summary>
    public static MeshData CreateSculptedCapeSegment(GraphicsDevice device, int widthSegs = 12, int heightSegs = 6)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        const float halfThick = 0.022f;

        Vector3 EvalCenter(float u, float v)
        {
            float sx = u - 0.5f;
            float arch = (1f - 4f * sx * sx) * 0.05f;
            float fold = MathF.Sin(u * MathHelper.TwoPi * 2.5f) * (0.018f + v * 0.030f);
            float y = -v;
            float z = -arch + fold;
            return new Vector3(sx, y, z);
        }

        void AddSurface(bool backFace)
        {
            int baseIdx = verts.Count;
            int stride = widthSegs + 1;
            float zSign = backFace ? -1f : 1f;

            for (int r = 0; r <= heightSegs; r++)
            {
                float v = r / (float)heightSegs;
                for (int c = 0; c <= widthSegs; c++)
                {
                    float u = c / (float)widthSegs;
                    Vector3 p = EvalCenter(u, v);
                    Vector3 pU = EvalCenter(Math.Min(1f, u + 0.02f), v) - EvalCenter(Math.Max(0f, u - 0.02f), v);
                    Vector3 pV = EvalCenter(u, Math.Min(1f, v + 0.02f)) - EvalCenter(u, Math.Max(0f, v - 0.02f));
                    Vector3 n = Vector3.Normalize(Vector3.Cross(pV, pU));
                    if (n.Z < 0f) n = -n;
                    n *= zSign;

                    verts.Add(new VertexPositionNormalTexture(p + n * halfThick, n, new Vector2(u, v)));
                }
            }

            for (int r = 0; r < heightSegs; r++)
            {
                for (int c = 0; c < widthSegs; c++)
                {
                    int a = baseIdx + r * stride + c;
                    int b = a + stride;
                    int d = a + 1;
                    int e = b + 1;
                    if (!backFace)
                    {
                        indices.AddRange([a, e, d, a, b, e]);
                    }
                    else
                    {
                        indices.AddRange([a, d, e, a, e, b]);
                    }
                }
            }
        }

        AddSurface(backFace: false);
        AddSurface(backFace: true);

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted medieval armored sabaton / heavy leather boot facing +Z:
    /// sturdy heel, arched instep, and tapered pointed toe-cap.
    /// </summary>
    public static MeshData CreateSculptedSabaton(GraphicsDevice device, int slices = 16, int stacks = 12)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float x = nx * 0.125f;
            float y = ny * 0.095f;
            float z = nz * 0.215f + 0.04f;

            if (ny < -0.25f)
            {
                y = MathHelper.Lerp(y, -0.075f, Math.Clamp((-ny - 0.25f) / 0.75f, 0f, 1f));
            }

            if (nz > 0.10f)
            {
                float toe = (nz - 0.10f) / 0.90f;
                x *= MathHelper.Lerp(1f, 0.56f, toe * toe);
                y *= MathHelper.Lerp(1f, 0.62f, toe);
                z += toe * 0.045f;
            }
            else if (nz < -0.15f && ny > 0f)
            {
                y += (-nz - 0.15f) * ny * 0.055f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Sculpted medieval articulated gauntlet / armored fist with flared wrist cuff and knuckle ridge.
    /// </summary>
    public static MeshData CreateSculptedGauntlet(GraphicsDevice device, int slices = 14, int stacks = 12)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float x = nx * 0.105f;
            float y = ny * 0.145f;
            float z = nz * 0.115f;

            if (ny > 0.20f)
            {
                float cuff = (ny - 0.20f) / 0.80f;
                x *= 1f + cuff * 0.28f;
                z *= 1f + cuff * 0.24f;
            }
            else if (ny < -0.10f && nz > 0.15f)
            {
                float knuckle = MathF.Exp(-MathF.Pow((ny + 0.35f) / 0.25f, 2f)) * nz;
                z += knuckle * 0.032f;
            }

            return new Vector3(x, y, z);
        });
    }

    /// <summary>
    /// Fluted gothic layered shoulder pauldron with overlapping lame ridges and raised neck-guard lip.
    /// </summary>
    public static MeshData CreateLayeredPauldron(GraphicsDevice device, int slices = 18, int stacks = 14)
    {
        return BuildSculptedHeadMesh(device, slices, stacks, static (nx, ny, nz) =>
        {
            float y = ny * 0.34f;
            float flare = ny < 0f ? 1f + (-ny) * 0.24f : 1f - ny * 0.14f;
            float x = nx * 0.44f * flare;
            float z = nz * 0.42f * flare;

            float lameStep = MathF.Sin(ny * 20f) * 0.018f * (1f - MathF.Abs(ny));
            x += nx * lameStep;
            z += nz * lameStep;

            float flute = MathF.Exp(-MathF.Pow(nz / 0.26f, 2f)) * MathF.Max(0f, ny + 0.35f);
            y += flute * 0.045f;

            return new Vector3(x, y, z);
        });
    }

    private static MeshData BuildSculptedHeadMesh(
        GraphicsDevice device,
        int slices,
        int stacks,
        Func<float, float, float, Vector3> sculptPoint)
    {
        int stride = slices + 1;
        int vertCount = (stacks + 1) * stride;
        var positions = new Vector3[vertCount];
        var uvs = new Vector2[vertCount];
        var normals = new Vector3[vertCount];

        for (int r = 0; r <= stacks; r++)
        {
            float v = r / (float)stacks;
            // r = 0 is bottom (phi = Pi, ny = -1), r = stacks is top (phi = 0, ny = +1)
            float phi = (1f - v) * MathHelper.Pi;
            float ny = MathF.Cos(phi);
            float sinPhi = MathF.Sin(phi);

            for (int s = 0; s <= slices; s++)
            {
                float u = s / (float)slices;
                float angle = u * MathHelper.TwoPi;
                float nx = MathF.Cos(angle) * sinPhi;
                float nz = MathF.Sin(angle) * sinPhi;

                int idx = r * stride + s;
                positions[idx] = sculptPoint(nx, ny, nz);
                uvs[idx] = new Vector2(u * 2f, 1f - v);
            }
        }

        var indices = new List<int>(stacks * slices * 6);
        for (int r = 0; r < stacks; r++)
        {
            for (int s = 0; s < slices; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;

                // Clockwise front-facing winding (matches BuildLoftedMesh & CreateCylinder)
                AddTriangleWithNormal(a, d, c);
                AddTriangleWithNormal(a, c, b);
            }
        }

        void AddTriangleWithNormal(int i0, int i1, int i2)
        {
            indices.Add(i0);
            indices.Add(i1);
            indices.Add(i2);

            // Outward area-weighted normal for clockwise front-facing triangles in right-handed space
            Vector3 faceNormal = Vector3.Cross(positions[i2] - positions[i0], positions[i1] - positions[i0]);
            if (faceNormal.LengthSquared() > 1e-10f)
            {
                normals[i0] += faceNormal;
                normals[i1] += faceNormal;
                normals[i2] += faceNormal;
            }
        }

        // Weld seam normals (s = 0 and s = slices) so lighting wraps smoothly with no crease
        for (int r = 0; r <= stacks; r++)
        {
            int first = r * stride;
            int last = first + slices;
            Vector3 avg = normals[first] + normals[last];
            normals[first] = avg;
            normals[last] = avg;
        }

        // Average pole normals across the ring
        Vector3 bottomSum = Vector3.Zero;
        Vector3 topSum = Vector3.Zero;
        int topStart = stacks * stride;
        for (int s = 0; s <= slices; s++)
        {
            bottomSum += normals[s];
            topSum += normals[topStart + s];
        }
        Vector3 bottomNorm = bottomSum.LengthSquared() > 1e-8f ? Vector3.Normalize(bottomSum) : Vector3.Down;
        Vector3 topNorm = topSum.LengthSquared() > 1e-8f ? Vector3.Normalize(topSum) : Vector3.Up;

        var verts = new VertexPositionNormalTexture[vertCount];
        for (int i = 0; i < vertCount; i++)
        {
            Vector3 n = i < stride
                ? bottomNorm
                : i >= topStart
                    ? topNorm
                    : normals[i].LengthSquared() > 1e-8f
                        ? Vector3.Normalize(normals[i])
                        : Vector3.Up;
            verts[i] = new VertexPositionNormalTexture(positions[i], n, uvs[i]);
        }

        return new MeshData(device, verts, [.. indices]);
    }

    private static MeshData BuildLoftedMesh(
        GraphicsDevice device,
        (float y, float rx, float rz)[] profile,
        int radialSegments,
        float pleatAmplitude,
        int pleatFrequency)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        int ringCount = profile.Length;
        for (int r = 0; r < ringCount; r++)
        {
            float v = r / (float)(ringCount - 1);
            var (y, rx, rz) = profile[r];

            int rPrev = Math.Max(0, r - 1);
            int rNext = Math.Min(ringCount - 1, r + 1);
            float dy = MathF.Max(0.001f, profile[rNext].y - profile[rPrev].y);
            float dr = ((profile[rNext].rx + profile[rNext].rz) - (profile[rPrev].rx + profile[rPrev].rz)) * 0.5f;
            float ny = -dr / dy;

            float pleatWeight = 1f - v * 0.8f;

            for (int s = 0; s <= radialSegments; s++)
            {
                float u = s / (float)radialSegments;
                float angle = u * MathHelper.TwoPi;
                float pleat = pleatFrequency > 0 ? MathF.Sin(angle * pleatFrequency) * pleatAmplitude * pleatWeight : 0f;

                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);
                float x = cos * (rx + pleat);
                float z = sin * (rz + pleat);

                Vector3 normal = Vector3.Normalize(new Vector3(cos / MathF.Max(0.05f, rx), ny, sin / MathF.Max(0.05f, rz)));
                verts.Add(new VertexPositionNormalTexture(new Vector3(x, y, z), normal, new Vector2(u * 2f, 1f - v)));
            }
        }

        int stride = radialSegments + 1;
        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int s = 0; s < radialSegments; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, d, c, a, c, b]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }
}
