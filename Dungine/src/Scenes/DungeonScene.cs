// 261207_code
// 261207_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The dungeon crawler: a first-person view of a grid dungeon that the party walks one cell at a time, with the
/// party's portraits, the way it faces and a message log beside it, and in debug mode a top-down map of the level. Everything it shows is set in
/// AppData/DungeonCrawler/UI/DungeonCrawlerUI.json and the floor it names.
/// </summary>
internal sealed class DungeonScene : IScene
{
    private const string SettingsFile = "DungeonCrawler/UI/DungeonCrawlerUI.json";

    // The two triangles that make up a four-cornered piece of the view.
    private static readonly int[] QuadTriangles = [0, 1, 2, 0, 2, 3];

    private readonly GraphicsDevice _device;
    private readonly DungeonSettings _settings;
    private readonly int _maxFloorSize;
    private readonly GameData _data;
    private readonly Func<IScene> _leave;
    private bool _leaving;
    private readonly Func<IScene>? _openEditor;
    private DungeonFloor _floor;
    private int _floorNumber;
    private readonly (string Name, Texture2D Portrait)[] _party;
    private readonly SpriteBatch _sprites;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly BasicEffect _effect;
    private readonly RasterizerState _clipped = new() { CullMode = CullMode.None, ScissorTestEnable = true };
    private readonly List<string> _log = [];
    private readonly bool _debugMode;
    private DungeonPosition _position;
    private DungeonPosition _drawnPosition;
    private Rectangle _drawnArea;
    private VertexPositionColorTexture[] _viewTriangles = [];
    private readonly List<(Texture2D? Texture, int Start, int Count)> _viewBatches = [];
    private readonly Texture2D _stone;
    private readonly Texture2D[] _torchFrames;
    private readonly Texture2D _door;
    private readonly Texture2D _glow;
    private double _time;
    private int _drawnTick;
    private bool _animated;
    private float _flicker = 1;
    private readonly Dictionary<(int X, int Y), RenderTarget2D> _signs = [];
    private KeyboardState _keyboardBefore;
    private GamePadState _gamePadBefore;
    private bool _inputSeen;

    /// <summary>The width in pixels of the torch picture; it is twice as tall.</summary>
    private const int TorchPictureWidth = 96;
    private const int DoorPictureSize = 512;

    /// <summary>How many heights, and how many leans, of flame are painted.</summary>
    private const int FlameSteps = 5;

    /// <summary>How many times a second the flames and the light on the walls change.</summary>
    private const int FlickerRate = 15;

    // A wandering value between -1 and 1 that never quite repeats: a few waves of different speeds added.
    private static float Wander(double t) => (float)((Math.Sin(t * 2.1) + 0.7 * Math.Sin(t * 3.7 + 1.3)
        + 0.5 * Math.Sin(t * 6.3 + 2.9) + 0.3 * Math.Sin(t * 11.3 + 0.4) + 0.2 * Math.Sin(t * 19.1)) / 2.7);

    // The picture of the flame of the torch in a cell at this moment; each torch has its own time.
    private Texture2D FlameOf((int X, int Y) cell)
    {
        double phase = (cell.X * 7.31 + cell.Y * 13.17) % 100;
        double t = _drawnTick / (double)FlickerRate + phase;
        int rise = (int)MathF.Round((Wander(t * 1.4) * 0.5f + 0.5f) * (FlameSteps - 1));
        int sway = (int)MathF.Round((Wander(t * 1.1 + 40) * 0.5f + 0.5f) * (FlameSteps - 1));
        return _torchFrames[Math.Clamp(rise, 0, FlameSteps - 1) * FlameSteps + Math.Clamp(sway, 0, FlameSteps - 1)];
    }

    // Lights a colour with the torches' light: warmer and brighter by how much light there is.
    private Color Lit(Color color, float light)
    {
        Vector3 warm = Vector3.Lerp(Vector3.One, new Vector3(1.9f, 1.4f, 0.8f), Math.Min(1, light * _flicker));
        Vector3 lit = Vector3.Clamp(color.ToVector3() * warm, Vector3.Zero, Vector3.One);
        return new Color(lit.X, lit.Y, lit.Z, color.A / 255f);
    }

    /// <summary>Loads the dungeon screen and puts the party at the floor's start.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files; its debug mode decides whether the map shows.</param>
    /// <param name="leave">Makes the screen the up stair of the top floor leads back to, the town.</param>
    /// <param name="openEditor">Makes the map editor, which a click in the view's upper-left corner opens; null where there is no Design Mode.</param>
    /// <param name="resume">The floor number and place to start at instead of the floor file's start, as when the editor closes.</param>
    /// <exception cref="InvalidDataException">The settings or the floor are not valid.</exception>
    public DungeonScene(GraphicsDevice device, GameData data, Func<IScene> leave, Func<IScene>? openEditor = null,
        (int Floor, DungeonPosition Position)? resume = null)
    {
        _device = device;
        _leave = leave;
        _openEditor = openEditor;
        _data = data;
        _debugMode = data.DebugMode;
        _settings = data.Load<DungeonSettings>(SettingsFile).Validate(SettingsFile);
        _maxFloorSize = DungeonLimits.Load(data).MaxFloorSize;
        // The floors are the source's own where there is a source, as in the editor.
        data.KeepInSource(Path.GetDirectoryName(_settings.Floor)!);
        FloorLibrary.EnsureFirst(data, _settings.Floor, _settings.BlankFloor);
        _floor = data.Load<DungeonFloorFile>(_settings.Floor).Validate(_settings.Floor, _maxFloorSize);
        if (resume is { } back)
        {
            string folder = Path.GetDirectoryName(_settings.Floor)!.Replace('\\', '/');
            string file = $"{folder}/{FloorLibrary.FileName(back.Floor)}";
            // The floor may have been removed in the editor; then the party starts where the settings say.
            if (File.Exists(data.AssetPath(file)))
                _floor = data.Load<DungeonFloorFile>(file).Validate(file, _maxFloorSize);
            else
                resume = null;
        }

        _floorNumber = _floor.Number;
        _position = new DungeonPosition(_floor.Start.X, _floor.Start.Y, _floor.Start.Facing);
        // Back from the editor, to the same square, unless the edits made it rock or took it off the floor.
        if (resume is { } spot && spot.Position.X < _floor.Width && spot.Position.Y < _floor.Height
            && _floor.CellAt(spot.Position.X, spot.Position.Y) != DungeonCell.Rock)
            _position = spot.Position;
        _party = [.. _settings.Party.Members.Select(member =>
            (data.Load<CharacterData>(member.Character).Name, data.LoadTexture(device, member.Portrait)))];
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        _stone = data.LoadMippedTexture(device, _settings.View.StoneTexture);
        // The torch's flame in every height and lean it flickers through; the view picks one for each torch each moment.
        _torchFrames = new Texture2D[FlameSteps * FlameSteps];
        for (int rise = 0; rise < FlameSteps; rise++)
        {
            for (int sway = 0; sway < FlameSteps; sway++)
            {
                var frame = new Texture2D(device, TorchPictureWidth, 2 * TorchPictureWidth);
                frame.SetData(TorchArt.Paint(TorchPictureWidth, 2 * TorchPictureWidth, rise / (FlameSteps - 1f), sway / (FlameSteps - 1f)));
                _torchFrames[rise * FlameSteps + sway] = frame;
            }
        }

        _door = GameData.CreateMipped(device, DoorPictureSize, DoorPictureSize,
            DoorArt.Paint(DoorPictureSize, _settings.View.DoorColor, _settings.View.DoorIronColor, _settings.View.DoorFrameColor));
        _glow = new Texture2D(device, 64, 64);
        _glow.SetData(TorchArt.PaintGlow(64));
        _effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            Texture = _stone,
            FogColor = _settings.View.FogColor.ToVector3(),
            FogStart = _settings.View.NearDistance,
            FogEnd = _settings.View.NearDistance + _settings.View.Depth,
        };
        _log.Add(_floor.EntryMessage);
        PrepareSigns();
    }

    /// <summary>
    /// Paints the board of every message on the floor: old wood (<see cref="WornWood"/>), the message in the board's
    /// size (<see cref="DungeonSign"/>) and a bolt in each corner. Each is kept as a picture the view draws on a wall or a signpost.
    /// </summary>
    private void PrepareSigns()
    {
        foreach (RenderTarget2D old in _signs.Values)
            old.Dispose();
        _signs.Clear();

        DungeonViewSettings view = _settings.View;
        _font.SetTransform(Matrix.Identity);
        _rounded.SetTransform(Matrix.Identity);
        foreach (((int x, int y), string text) in _floor.Messages)
        {
            DungeonSign sign = DungeonSign.Of(text);
            (int width, int height) = sign.PixelSize;
            // The words, each line as large as the board allows; the wood keeps its gaps and cracks clear of them.
            float pad = height * 0.1f;
            float lineHeight = (height - 2 * pad) / sign.Lines.Length;
            float size = Math.Min(lineHeight * 0.82f, 26);
            float widest = width - 2 * pad - 6;
            var middles = new Vector2[sign.Lines.Length];
            var words = new Rectangle[sign.Lines.Length];
            for (int i = 0; i < sign.Lines.Length; i++)
            {
                middles[i] = new Vector2(width / 2f, pad + lineHeight * (i + 0.5f));
                float length = _font.Width(sign.Lines[i], size);
                float drawn = length > widest ? size * widest / length : size;
                float wide = Math.Min(length, widest), capital = _font.CapHeightFraction * drawn;
                // From a little above the capitals to the foot of the letters that hang below the line.
                words[i] = new Rectangle((int)(middles[i].X - wide / 2) - 2, (int)(middles[i].Y - capital / 2) - 1,
                    (int)wide + 5, (int)(capital + 0.2f * drawn) + 2);
            }

            using var wood = new Texture2D(_device, width, height);
            wood.SetData(WornWood.Paint(width, height, HashCode.Combine(x, y, _floor.Number), view.SignColor, view.SignBorderColor, words));

            var picture = new RenderTarget2D(_device, width, height);
            _device.SetRenderTarget(picture);
            _device.Clear(Color.Black);
            _sprites.Begin(samplerState: SamplerState.PointClamp);
            _sprites.Draw(wood, Vector2.Zero, Color.White);

            // The words, in the ink of the sign.
            for (int i = 0; i < sign.Lines.Length; i++)
                _font.DrawMiddle(_sprites, sign.Lines[i], middles[i], size, view.SignWritingColor, widest);

            // A bolt in each corner: a dark ring with a pale glint.
            int bolt = Math.Max(3, height / 14), inset = Math.Max(6, height / 9);
            foreach ((int bx, int by) in new[] { (inset, inset), (width - inset, inset), (inset, height - inset), (width - inset, height - inset) })
            {
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 2 - 1, by - bolt / 2 - 1, bolt + 2, bolt + 2), bolt / 2 + 1, view.SignBorderColor);
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 2, by - bolt / 2, bolt, bolt), bolt / 2, new Color(150, 150, 145));
                _rounded.Fill(_sprites, new Rectangle(bx - bolt / 4 - 1, by - bolt / 4 - 1, 2, 2), 1, new Color(225, 225, 220));
            }

            _sprites.End();
            _device.SetRenderTarget(null);
            _signs[(x, y)] = picture;
        }
    }

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Dialog.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <summary>The floor the party is on and where, so a new screen can pick up from here.</summary>
    public (int Floor, DungeonPosition Position) Where => (_floorNumber, _position);

    /// <summary>The square in the view's upper-left corner, in design pixels, that opens the map editor in Design Mode.</summary>
    internal static Rectangle EditorCorner(Rectangle view, int side) => new(view.X, view.Y, side, side);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed.TotalSeconds;
        if (_openEditor is not null && input.Clicked)
        {
            Vector2 inDesign = Vector2.Transform(input.Pointer.ToVector2(), Matrix.Invert(DesignToScreen));
            if (EditorCorner(_settings.View.Bounds, _settings.View.EditorCorner).Contains(inDesign.ToPoint()))
                return _openEditor();
        }

        KeyboardState keyboard = Keyboard.GetState();
        GamePadState gamePad = GamePad.GetState(PlayerIndex.One);
        // A key already held when the screen opens, such as the click or key that got here, does not move the party.
        if (!_inputSeen)
        {
            _keyboardBefore = keyboard;
            _gamePadBefore = gamePad;
            _inputSeen = true;
        }

        foreach ((DungeonMove move, InputBinding binding) in _settings.Keys.All)
        {
            if (binding.IsDown(keyboard, gamePad) && !binding.IsDown(_keyboardBefore, _gamePadBefore))
                Move(move);
        }

        _keyboardBefore = keyboard;
        _gamePadBefore = gamePad;
        return _leaving ? _leave() : this;
    }

    /// <summary>Moves or turns the party, notes in the log when a wall is in the way, takes a stair it steps onto, and reads a message in the cell it steps into.</summary>
    /// <param name="move">The move.</param>
    private void Move(DungeonMove move)
    {
        DungeonPosition before = _position;
        (DungeonPosition next, bool blocked) = _position.Apply(_floor, move);
        _position = next;
        if (blocked)
            Say(_settings.Text.Bump);
        else if (next.X != before.X || next.Y != before.Y)
        {
            TakeStairs();
            if (_floor.MessageAt(_position.X, _position.Y) is { Length: > 0 } message)
                Say(message);
        }
    }

    /// <summary>
    /// Takes the stair the party has just stepped onto, if it is on one, to the floor below or above. The up stair of the
    /// top floor leaves the dungeon.
    /// </summary>
    private void TakeStairs()
    {
        DungeonCell cell = _floor.CellAt(_position.X, _position.Y);
        if (cell is not (DungeonCell.DownStairs or DungeonCell.UpStairs))
            return;

        bool down = cell == DungeonCell.DownStairs;
        string folder = Path.GetDirectoryName(_settings.Floor)!.Replace('\\', '/');
        string file = $"{folder}/{FloorLibrary.FileName(_floorNumber + (down ? 1 : -1))}";
        if (!File.Exists(_data.AssetPath(file)))
        {
            // No floor above is the way out; no floor below is a dead end.
            if (down)
                Say(_settings.Text.SealedDown);
            else
                _leaving = true;
            return;
        }

        _floor = _data.Load<DungeonFloorFile>(file).Validate(file, _maxFloorSize);
        PrepareSigns();
        _floorNumber = _floor.Number;
        _position = _floor.Arrive(down ? DungeonCell.UpStairs : DungeonCell.DownStairs);
        _drawnArea = Rectangle.Empty;
        Say(down ? _floor.EntryMessage : string.Format(_settings.Text.Ascend, _floor.Name));
    }

    /// <summary>Adds a line to the bottom of the message log.</summary>
    /// <param name="message">The line.</param>
    private void Say(string message)
    {
        _log.Add(message);
        if (_log.Count > _settings.Log.Lines)
            _log.RemoveAt(0);
    }

    /// <summary>The scale and offset that fit the design area in the middle of the window.</summary>
    private Matrix DesignToScreen
    {
        get
        {
            Viewport view = _device.Viewport;
            float scale = Math.Min((float)view.Width / _settings.DesignWidth, (float)view.Height / _settings.DesignHeight);
            return Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(
                MathF.Round((view.Width - _settings.DesignWidth * scale) / 2),
                MathF.Round((view.Height - _settings.DesignHeight * scale) / 2), 0);
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Matrix transform = DesignToScreen;
        _device.Clear(_settings.BackgroundColor);
        DrawView(transform);

        _font.SetTransform(transform);
        _rounded.SetTransform(transform);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
        Panel(_settings.View.Bounds, filled: false);
        DrawParty();
        DrawCompass();
        if (_debugMode)
            DrawDebugMap();
        DrawLog();
        _sprites.End();
    }

    /// <summary>Draws the first-person view, clipped to its area, with its walls fading into the distance.</summary>
    /// <param name="transform">The design-to-screen transform.</param>
    private void DrawView(Matrix transform)
    {
        DungeonViewSettings settings = _settings.View;
        Vector2 topLeft = Vector2.Transform(new Vector2(settings.X, settings.Y), transform);
        Vector2 bottomRight = Vector2.Transform(new Vector2(settings.X + settings.Width, settings.Y + settings.Height), transform);
        var area = new Rectangle((int)topLeft.X, (int)topLeft.Y, (int)(bottomRight.X - topLeft.X), (int)(bottomRight.Y - topLeft.Y));
        area = Rectangle.Intersect(area, _device.Viewport.Bounds);
        if (area.Width <= 0 || area.Height <= 0)
            return;

        // Torchlight flickers, so a view with any is built again at each tick of the flame.
        int tick = (int)(_time * FlickerRate);
        if (area != _drawnArea || _position != _drawnPosition || (_animated && tick != _drawnTick))
        {
            _drawnTick = tick;
            _flicker = 0.88f + 0.2f * Wander(tick / (double)FlickerRate * 1.7 + 3) + 0.06f * Wander(tick * 0.9);
            _viewTriangles = BuildViewTriangles(area, settings);
            _drawnArea = area;
            _drawnPosition = _position;
        }

        Viewport view = _device.Viewport;
        // Recover clip-space W from the distance stored in -Z so the texture
        // interpolates in perspective, while keeping the existing screen-space layout.
        _effect.Projection = new Matrix(
            2f / view.Width, 0, 0, 0,
            0, -2f / view.Height, 0, 0,
            1, -1, 0, -1,
            0, 0, 0, 0);
        _device.RasterizerState = _clipped;
        _device.ScissorRectangle = area;
        _device.DepthStencilState = DepthStencilState.None;
        foreach ((Texture2D? texture, int start, int count) in _viewBatches)
        {
            // Torches and doorways have clear surrounds: their pictures blend over the wall behind them, which is already drawn.
            _device.BlendState = texture == _glow ? BlendState.Additive : Array.IndexOf(_torchFrames, texture) >= 0 ? BlendState.NonPremultiplied
                : texture == _door ? BlendState.AlphaBlend : BlendState.Opaque;
            bool textured = texture is not null;
            _effect.Texture = texture ?? _stone;
            _effect.TextureEnabled = textured;
            _effect.FogEnabled = textured;
            _device.SamplerStates[0] = texture == _stone ? SamplerState.AnisotropicWrap : SamplerState.LinearClamp;
            foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawUserPrimitives(PrimitiveType.TriangleList, _viewTriangles, start, count / 3);
            }
        }
    }

    /// <summary>Builds consecutive batches of dungeon surfaces in painter order.</summary>
    /// <param name="area">The view rectangle in screen pixels.</param>
    /// <param name="settings">The projection and surface settings.</param>
    /// <returns>Triangles for the clipped view pass.</returns>
    private VertexPositionColorTexture[] BuildViewTriangles(Rectangle area, DungeonViewSettings settings)
    {
        _viewBatches.Clear();
        _animated = false;
        var vertices = new List<VertexPositionColorTexture>();
        float focalLength = area.Height * settings.NearDistance;
        foreach (DungeonFace face in DungeonViewGeometry.Build(_floor, _position, area, settings.Depth, settings.NearDistance))
        {
            Vector2[] corners = face.Corners;
            // A board is painted with its own picture; walls share the stone; the rest is flat colour.
            Texture2D? texture = face.Kind switch
            {
                DungeonFaceKind.Front or DungeonFaceKind.Side => _stone,
                DungeonFaceKind.Door or DungeonFaceKind.SideDoor => _door,
                DungeonFaceKind.SignBoard or DungeonFaceKind.SignBoardSide when face.Sign is { } cell && _signs.TryGetValue(cell, out RenderTarget2D? picture) => picture,
                DungeonFaceKind.Torch or DungeonFaceKind.TorchSide when face.Sign is { } torch => FlameOf(torch),
                DungeonFaceKind.Glow or DungeonFaceKind.GlowSide => _glow,
                _ => null,
            };
            bool wall = texture is not null;
            Color surface = wall ? ColorOf(face.Kind) : Color.Lerp(ColorOf(face.Kind), settings.FogColor, face.Fog);
            // A Darkness cell is black except where a torch's light reaches it.
            if (face.Dark)
                surface = new Color(surface.ToVector3() * face.Light) { A = surface.A };
            if (face.Light > 0)
            {
                surface = Lit(surface, face.Light);
                _animated = true;
            }
            else if (face.Kind is DungeonFaceKind.Torch or DungeonFaceKind.TorchSide or DungeonFaceKind.Glow or DungeonFaceKind.GlowSide)
            {
                _animated = true;
            }

            // The glow flickers with the light on the walls.
            if (face.Kind is DungeonFaceKind.Glow or DungeonFaceKind.GlowSide)
                surface = Color.White * Math.Clamp(0.55f + 0.7f * _flicker, 0, 1.2f);
            float leftDepth = wall ? focalLength * face.HeightCells / (corners[3].Y - corners[0].Y) : 1;
            float rightDepth = wall ? focalLength * face.HeightCells / (corners[2].Y - corners[1].Y) : 1;

            if (_viewBatches.Count > 0 && _viewBatches[^1].Texture == texture)
            {
                var batch = _viewBatches[^1];
                _viewBatches[^1] = (texture, batch.Start, batch.Count + QuadTriangles.Length);
            }
            else
            {
                _viewBatches.Add((texture, vertices.Count, QuadTriangles.Length));
            }

            foreach (int corner in QuadTriangles)
            {
                bool left = corner is 0 or 3;
                float depth = left ? leftDepth : rightDepth;
                var position = new Vector3(corners[corner] * depth, -depth);
                var uv = new Vector2(left ? face.StartU : 1, corner < 2 ? 0 : 1);
                vertices.Add(new VertexPositionColorTexture(position, surface, uv));
            }
        }

        return vertices.ToArray();
    }

    /// <summary>The colour of a piece of the view before it fades.</summary>
    /// <param name="kind">What the piece shows.</param>
    /// <returns>Its colour.</returns>
    private Color ColorOf(DungeonFaceKind kind)
    {
        DungeonViewSettings settings = _settings.View;
        return kind switch
        {
            DungeonFaceKind.Ceiling => settings.CeilingColor,
            DungeonFaceKind.Floor => settings.FloorColor,
            // A doorway's picture has its own colours, so it takes the same tint and light as the wall it is in.
            DungeonFaceKind.Front or DungeonFaceKind.Door => settings.WallColor,
            DungeonFaceKind.Side or DungeonFaceKind.SideDoor => Color.Lerp(Color.Black, settings.WallColor, settings.SideShadeFraction),
            DungeonFaceKind.SignBoard => Color.White,
            DungeonFaceKind.SignBoardSide => Color.Lerp(Color.Black, Color.White, settings.SideShadeFraction + 0.3f),
            DungeonFaceKind.Post => settings.PostColor,
            DungeonFaceKind.Torch or DungeonFaceKind.Glow or DungeonFaceKind.GlowSide => Color.White,
            DungeonFaceKind.TorchSide => Color.Lerp(Color.Black, Color.White, settings.SideShadeFraction + 0.3f),
            _ => settings.FogColor,
        };
    }

    /// <summary>Draws a panel's fill, if it has one, and its outline.</summary>
    /// <param name="area">The panel's area.</param>
    /// <param name="filled">Whether to fill it.</param>
    private void Panel(Rectangle area, bool filled = true)
    {
        if (filled)
            _rounded.Fill(_sprites, area, 6, _settings.PanelColor);
        _rounded.Outline(_sprites, area, 6, 2, _settings.PanelBorderColor);
    }

    /// <summary>Draws each member of the party: portrait on the left, name beside it.</summary>
    private void DrawParty()
    {
        DungeonPartySettings party = _settings.Party;
        for (int i = 0; i < _party.Length; i++)
        {
            var box = new Rectangle(party.X, party.Y + i * (party.MemberHeight + party.Gap), party.Width, party.MemberHeight);
            Panel(box);
            int inset = 10;
            int side = box.Height - 2 * inset;
            var portrait = new Rectangle(box.X + inset, box.Y + inset, side, side);
            _sprites.Draw(_party[i].Portrait, portrait, Color.White);
            _rounded.Outline(_sprites, portrait, 4, 2, _settings.PanelBorderColor);
            float textLeft = portrait.Right + inset * 1.5f;
            _font.DrawLeft(_sprites, _party[i].Name.ToUpperInvariant(),
                new Vector2(textLeft, box.Center.Y - _font.LineHeightFraction * party.NameSize / 2), party.NameSize,
                _settings.TextColor, box.Right - inset - textLeft);
        }
    }

    /// <summary>Draws the box that names the way the party faces.</summary>
    private void DrawCompass()
    {
        DungeonCompassSettings compass = _settings.Compass;
        Panel(compass.Bounds);
        _font.DrawMiddle(_sprites, $"{_settings.Text.Facing} {_settings.Text.NameOf(_position.Facing)}",
            compass.Bounds.Center.ToVector2(), compass.TextSize, _settings.TextColor, compass.Width - 20);
    }

    /// <summary>Draws the level from above: walls and floors, the party's cell and a mark on the side it faces.</summary>
    private void DrawDebugMap()
    {
        DungeonDebugMapSettings settings = _settings.DebugMap;
        Panel(settings.Bounds);
        (Point origin, int cell) = DungeonLayout.MapCells(settings, _floor.Width, _floor.Height);
        int line = Math.Max(1, cell / 6);
        for (int y = 0; y < _floor.Height; y++)
        {
            for (int x = 0; x < _floor.Width; x++)
            {
                var area = new Rectangle(origin.X + x * cell, origin.Y + y * cell, cell, cell);
                _rounded.Fill(_sprites, area, 0, _floor.CellAt(x, y) == DungeonCell.Rock ? settings.WallColor : settings.FloorColor);
            }
        }

        // The edges between cells: each is drawn once, from the cell on its south or east side, and the floor's
        // south and east edges from the cells beside them.
        for (int y = 0; y < _floor.Height; y++)
        {
            for (int x = 0; x < _floor.Width; x++)
            {
                int left = origin.X + x * cell, top = origin.Y + y * cell;
                DrawEdge(settings, _floor.EdgeToward(x, y, Facing.North), new Rectangle(left, top - line / 2, cell, line));
                DrawEdge(settings, _floor.EdgeToward(x, y, Facing.West), new Rectangle(left - line / 2, top, line, cell));
                if (x == _floor.Width - 1)
                    DrawEdge(settings, _floor.EdgeToward(x, y, Facing.East), new Rectangle(left + cell - line / 2, top, line, cell));
                if (y == _floor.Height - 1)
                    DrawEdge(settings, _floor.EdgeToward(x, y, Facing.South), new Rectangle(left, top + cell - line / 2, cell, line));
            }
        }

        Rectangle party = DungeonLayout.PartyMarker(origin, cell, _position.X, _position.Y);
        _rounded.Fill(_sprites, party, 0, settings.PartyColor);
        _rounded.Fill(_sprites, DungeonLayout.FacingMark(origin, cell, _position), 0, settings.FacingColor);
    }

    /// <summary>Draws one edge of the debug map in the colour of its kind; an open edge is not drawn.</summary>
    /// <param name="settings">The debug map's colours.</param>
    /// <param name="edge">What the edge is.</param>
    /// <param name="area">Where to draw it.</param>
    private void DrawEdge(DungeonDebugMapSettings settings, DungeonEdge edge, Rectangle area)
    {
        if (edge == DungeonEdge.Open)
            return;

        Color color = edge switch
        {
            DungeonEdge.Wall => settings.WallColor,
            DungeonEdge.Door => settings.DoorColor,
            _ => settings.OneWayColor,
        };
        _rounded.Fill(_sprites, area, 0, color);
    }

    /// <summary>Draws the floor's name and the latest messages, the newest at the bottom and brightest.</summary>
    private void DrawLog()
    {
        DungeonLogSettings log = _settings.Log;
        Panel(log.Bounds);
        float lineHeight = log.Height / (float)(log.Lines + 1);
        float left = log.X + 14, width = log.Width - 28;
        _font.DrawLeft(_sprites, _floor.Name, new Vector2(left, log.Y + (lineHeight - _font.LineHeightFraction * log.TextSize) / 2),
            log.TextSize, _settings.DimTextColor, width);
        int first = _settings.Log.Lines - _log.Count;
        for (int i = 0; i < _log.Count; i++)
        {
            float top = log.Y + lineHeight * (first + i + 1) + (lineHeight - _font.LineHeightFraction * log.TextSize) / 2;
            Color color = i == _log.Count - 1 ? _settings.TextColor : _settings.DimTextColor;
            _font.DrawLeft(_sprites, _log[i], new Vector2(left, top), log.TextSize, color, width);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (RenderTarget2D sign in _signs.Values)
            sign.Dispose();
        foreach (Texture2D frame in _torchFrames)
            frame.Dispose();
        _glow.Dispose();
        _door.Dispose();
        _sprites.Dispose();
        _rounded.Dispose();
        _font.Dispose();
        _effect.Dispose();
        _clipped.Dispose();
    }
}

/// <summary>Layout arithmetic for the dungeon screen that needs nothing but numbers.</summary>
internal static class DungeonLayout
{
    /// <summary>Fits a map into the debug map's area: square cells as large as will fit, the map in the middle.</summary>
    /// <param name="settings">The debug map's settings.</param>
    /// <param name="columns">The map's width in cells.</param>
    /// <param name="rows">The map's height in cells.</param>
    /// <returns>The top-left corner of the map's first cell, and the width of a cell, in design pixels.</returns>
    public static (Point Origin, int Cell) MapCells(DungeonDebugMapSettings settings, int columns, int rows)
    {
        int cell = Math.Max(1, Math.Min(
            (settings.Width - 2 * settings.Padding) / columns, (settings.Height - 2 * settings.Padding) / rows));
        return (new Point(
            settings.X + (settings.Width - cell * columns) / 2, settings.Y + (settings.Height - cell * rows) / 2), cell);
    }

    /// <summary>The square that marks the party's cell, a little smaller than the cell.</summary>
    /// <param name="origin">The top-left corner of the map's first cell.</param>
    /// <param name="cell">The width of a cell.</param>
    /// <param name="x">The party's column.</param>
    /// <param name="y">The party's row.</param>
    /// <returns>The marker's area.</returns>
    public static Rectangle PartyMarker(Point origin, int cell, int x, int y)
    {
        int inset = Math.Max(1, cell / 5);
        return new Rectangle(origin.X + x * cell + inset, origin.Y + y * cell + inset, cell - 2 * inset, cell - 2 * inset);
    }

    /// <summary>The small square on the edge of the party's cell that it faces, half inside the cell and half out.</summary>
    /// <param name="origin">The top-left corner of the map's first cell.</param>
    /// <param name="cell">The width of a cell.</param>
    /// <param name="position">Where the party is and which way it faces.</param>
    /// <returns>The mark's area.</returns>
    public static Rectangle FacingMark(Point origin, int cell, DungeonPosition position)
    {
        int size = Math.Max(2, cell / 3);
        int centreX = origin.X + position.X * cell + cell / 2;
        int centreY = origin.Y + position.Y * cell + cell / 2;
        (int dx, int dy) = position.Facing switch
        {
            Facing.North => (0, -1),
            Facing.East => (1, 0),
            Facing.South => (0, 1),
            _ => (-1, 0),
        };
        return new Rectangle(centreX + dx * (cell / 2) - size / 2, centreY + dy * (cell / 2) - size / 2, size, size);
    }
}
