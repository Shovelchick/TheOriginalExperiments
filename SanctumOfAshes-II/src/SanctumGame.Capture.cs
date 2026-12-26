using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshesII.Core;
using SanctumOfAshesII.Gameplay;
using SanctumOfAshesII.World;

namespace SanctumOfAshesII;

/// <summary>
/// Developer tool: <c>--capture &lt;folder&gt;</c> plays scripted scenes without touching the real
/// input devices or settings, saves a screenshot of each, then exits.
/// </summary>
public sealed partial class SanctumGame
{
    private readonly string? _captureDirectory;
    private int _captureScene;
    private int _captureFrame;
    private string? _capturePending;

    private record CaptureScene(string Name, int Frames, Action<SanctumGame> Setup, Func<int, Keys[]>? Keys = null);

    private static CaptureScene Visit(string name, Vector3 position, int frames = 90, Func<int, Keys[]>? keys = null) =>
        new(name, frames, game =>
        {
            game._screenState = GameScreenState.Playing;
            var player = game._combat!.Player;
            player.Position = position with { Y = game._map!.GetGroundHeight(position.X, position.Z) };
            player.MoveDestination = null;
            player.AttackTarget = null;
            game._camera!.SnapTo(player.Position);
        }, keys);

    private static readonly Keys[] NoKeys = [];

    // Presses each skill in turn so every effect gets exercised.
    private static Keys[] Skills(int frame) => (frame % 120) switch
    {
        10 => [Keys.G],
        30 => [Keys.V],
        45 => [Keys.X],
        60 => [Keys.E],
        75 => [Keys.C],
        >= 85 and < 100 => [Keys.Q],
        105 => [Keys.Space],
        _ => NoKeys
    };

    private static List<CaptureScene> CaptureScenes() =>
    [
        new("01-title", 90, _ => { }),
        Visit("02-town", new Vector3(0f, 0f, 3f)),
        Visit("03-moors", new Vector3(0f, 0f, -34f), 130),
        Visit("04-woods", new Vector3(36f, 0f, 0f), 130),
        Visit("05-graveyard", new Vector3(-36f, 0f, 0f), 130),
        Visit("06-cathedral", new Vector3(0f, 0f, -62f), 150),
        Visit("07-skills", new Vector3(0f, 0f, -46f), 80, Skills),
        Visit("08-frostfell", new Vector3(-92f, 0f, -92f), 150),
        Visit("09-rimebound", new Vector3(-126f, 0f, -124f), 200, Skills),
        Visit("10-wastes", new Vector3(92f, 0f, -92f), 150),
        Visit("11-colossus", new Vector3(126f, 0f, -124f), 200, Skills),
        Visit("12-fen", new Vector3(0f, 0f, 92f), 150),
        Visit("13-mother", new Vector3(0f, 0f, 130f), 200, Skills),
        new("14-throne", 200, game =>
        {
            var combat = game._combat!;
            combat.Shards.Add(WorldRegion.DrownedFen);
            game._map!.ThroneSealed = false;
            Visit("", new Vector3(0f, 0f, -137f)).Setup(game);
        }, Skills),
        new("14b-tyrant", 70, game => Visit("", new Vector3(0f, 0f, -139f)).Setup(game)),
        new("14c-slay", 420, game =>
        {
            foreach (var enemy in game._combat!.Enemies)
            {
                if (enemy.Kind == EnemyKind.CinderTyrant) enemy.Health = 1f;
            }
            Visit("", new Vector3(0f, 0f, -143f)).Setup(game);
        }, Skills),
        new("14d-after", 30, game =>
        {
            var combat = game._combat!;
            Console.WriteLine($"Victory: {combat.Victory}, screen: {game._screenState}");
            combat.Respawn(game._camera!);
            Console.WriteLine($"Respawn region position: {combat.Player.Position}");
            Console.WriteLine($"Travel to moors: {combat.TryTravel(WorldRegion.AshenMoors, game._camera!)}");
            game._screenState = GameScreenState.Playing;
            combat.PendingBoons.AddRange(
            [
                new Boon("EMBER EDGE", "+15% DAMAGE", new Color(255, 130, 60), _ => { }),
                new Boon("OAKEN HEART", "+18% MAXIMUM HEALTH", new Color(235, 80, 90), _ => { }),
                new Boon("FORKED STORM", "LIGHTNING STRIKES 3 MORE FOES", new Color(170, 150, 255), _ => { })
            ]);
        }),
        Visit("15a-town-south", new Vector3(0f, 0f, 13f)),
        new("15-map", 30, game => game._screenState = GameScreenState.Map),
        new("16-pause", 30, game => game._screenState = GameScreenState.Paused),
        new("17-settings", 30, game => game._settingsOpen = true),
    ];

    private List<CaptureScene>? _scenes;

    private void UpdateCapture()
    {
        if (_captureDirectory is null || _combat is null || _capturePending is not null) return;
        _scenes ??= CaptureScenes();
        if (_captureScene >= _scenes.Count)
        {
            Console.WriteLine($"Capture complete. Kills: {_combat.Player.Stats.Kills}, level: {_combat.Player.Stats.Level}.");
            Exit();
            return;
        }

        var scene = _scenes[_captureScene];
        var player = _combat.Player;
        if (_captureFrame == 0)
        {
            _settingsOpen = false;
            if (_captureScene > 0) player.Stats.Level = Math.Max(player.Stats.Level, 8);
            scene.Setup(this);
        }

        // Keep the hero alive and supplied so every scene can play out.
        player.Health = player.Stats.MaxHealth;
        player.Mana = player.Stats.MaxMana;
        if (_captureFrame == 1) player.Fury = GameConfig.FuryMax;
        _input.SyntheticKeys = [.. scene.Keys?.Invoke(_captureFrame) ?? NoKeys];
        if (_combat.PendingBoons.Count > 0 && _captureFrame > 2 && scene.Name != "14d-after") _combat.ChooseBoon(0);

        if (++_captureFrame >= scene.Frames)
        {
            _capturePending = scene.Name;
        }
    }

    private void SaveCapture()
    {
        if (_capturePending is null || _captureDirectory is null) return;
        int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var data = new Color[width * height];
        GraphicsDevice.GetBackBufferData(data);
        for (int i = 0; i < data.Length; i++) data[i].A = 255;

        Directory.CreateDirectory(_captureDirectory);
        using var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(data);
        using var stream = File.Create(Path.Combine(_captureDirectory, _capturePending + ".png"));
        texture.SaveAsPng(stream, width, height);
        Console.WriteLine($"Saved {_capturePending} ({_smoothedFps:0} fps)");

        _capturePending = null;
        _captureScene++;
        _captureFrame = 0;
    }
}
