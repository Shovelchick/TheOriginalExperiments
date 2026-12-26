using System.Text.Json;
using SuperFightingFight;
using SuperFightingFight.Rendering;

// "--export-poses <file>" writes the poses that sprite sets are rendered from (tools/render_sprites.py).
if (args is ["--export-poses", var poseFile])
{
    var poses = Poses.Samples().Select(p => new[] { p.Hip.X, p.Hip.Y, p.Lean, p.HandFront.X, p.HandFront.Y, p.HandBack.X, p.HandBack.Y, p.FootFront.X, p.FootFront.Y, p.FootBack.X, p.FootBack.Y, p.Spin });
    File.WriteAllText(poseFile, JsonSerializer.Serialize(poses));
    return;
}

// "--capture <folder>" renders sample screens to PNG files and exits.
var capture = args is ["--capture", var folder] ? folder : null;
using var game = new FightingGame(capture);
game.Run();
