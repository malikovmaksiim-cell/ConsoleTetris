using System.Diagnostics;
using System.Text;
using ConsoleTetris;

if (args.Contains("--self-test"))
{
    SelfTests.Run();
    return;
}

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.WriteLine("Запустите игру в интерактивном консольном окне.");
    return;
}

var game = new Game();
var clock = Stopwatch.StartNew();
long nextFall = clock.ElapsedMilliseconds + 700;
bool paused = false, quit = false;
string previousFrame = "";
bool cursorVisible = true;

try
{
    if (OperatingSystem.IsWindows()) cursorVisible = Console.CursorVisible;
    Console.CursorVisible = false;
    Console.Clear();
    while (!quit)
    {
        while (Console.KeyAvailable && !quit)
        {
            var key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.Escape) { quit = true; break; }
            if (key == ConsoleKey.R && game.GameOver)
            {
                game = new Game();
                paused = false;
                nextFall = clock.ElapsedMilliseconds + 700;
            }
            else if (key == ConsoleKey.P && !game.GameOver)
            {
                paused = !paused;
                nextFall = clock.ElapsedMilliseconds + FallDelay(game.Level);
            }
            else if (!paused && !game.GameOver)
            {
                switch (key)
                {
                    case ConsoleKey.LeftArrow: game.Move(-1); break;
                    case ConsoleKey.RightArrow: game.Move(1); break;
                    case ConsoleKey.UpArrow: game.Rotate(); break;
                    case ConsoleKey.DownArrow: game.Fall(true); break;
                    case ConsoleKey.Spacebar:
                        game.HardDrop();
                        nextFall = clock.ElapsedMilliseconds + FallDelay(game.Level);
                        break;
                }
            }
        }

        if (!paused && !game.GameOver && clock.ElapsedMilliseconds >= nextFall)
        {
            game.Fall();
            nextFall = clock.ElapsedMilliseconds + FallDelay(game.Level);
        }

        string frame = Render(game, paused);
        if (frame != previousFrame)
        {
            Console.SetCursorPosition(0, 0);
            Console.Write(frame);
            previousFrame = frame;
        }
        Thread.Sleep(15);
    }
}
finally
{
    Console.CursorVisible = cursorVisible;
    Console.ResetColor();
    Console.WriteLine();
}

static int FallDelay(int level) => Math.Max(90, 700 - (level - 1) * 55);

static string Render(Game game, bool paused)
{
    var current = game.Current.Cells().ToHashSet();
    var ghost = new Piece(game.Current.Kind)
    {
        X = game.Current.X, Y = game.LandingY(), Rotation = game.Current.Rotation
    }.Cells().ToHashSet();
    var info = new[]
    {
        "TETRIS",
        $"Score: {game.Score}",
        $"Lines: {game.Lines}",
        $"Level: {game.Level}",
        "",
        $"Next: {game.Next}",
        "",
        "Left/Right: move",
        "Up: rotate",
        "Down: soft drop",
        "Space: hard drop",
        "P: pause",
        "Esc: exit",
        "R: restart after game over",
        "",
        game.GameOver ? "GAME OVER" : paused ? "PAUSED" : ""
    };
    var frame = new StringBuilder();
    string border = "+" + new string('-', Game.Width * 2) + "+";
    frame.Append(border).AppendLine();
    for (int y = 0; y < Game.Height; y++)
    {
        frame.Append('|');
        for (int x = 0; x < Game.Width; x++)
        {
            var cell = new Cell(x, y);
            frame.Append(!game.GameOver && current.Contains(cell) ? "[]" :
                game.At(x, y).HasValue ? "##" :
                !game.GameOver && ghost.Contains(cell) ? ".." : "  ");
        }
        frame.Append('|');
        if (y < info.Length) frame.Append("  ").Append(info[y].PadRight(28));
        frame.AppendLine();
    }
    frame.Append(border);
    return frame.ToString();
}
