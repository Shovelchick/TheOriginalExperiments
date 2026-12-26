using SurviveThis;

if (args.Contains("--audiotest"))
{
    AudioSelfTest.Run(args);
    return;
}

var options = LaunchOptions.Parse(args);
using var game = new GameMain(options);
game.Run();
