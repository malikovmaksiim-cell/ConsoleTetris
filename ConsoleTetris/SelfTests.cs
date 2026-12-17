namespace ConsoleTetris;

internal static class SelfTests
{
    public static void Run()
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        foreach (var kind in Enum.GetValues<Tetromino>())
        {
            var piece = new Piece(kind);
            var initial = piece.Cells().ToHashSet();
            Check(initial.Count == 4, $"{kind}: expected four cells");
            Check(initial.SetEquals(piece.Cells(4)), $"{kind}: rotation cycle");
            for (int rotation = 0; rotation < 4; rotation++)
                Check(piece.Cells(rotation).Distinct().Count() == 4, $"{kind}: overlapping cells");
        }

        var game = new Game(new Random(123));
        for (int i = 0; i < 20; i++) game.Move(-1);
        Check(!game.Move(-1), "Left wall collision");
        for (int i = 0; i < 20; i++) game.Move(1);
        Check(!game.Move(1), "Right wall collision");
        int landing = game.LandingY();
        int distance = landing - game.Current.Y;
        var landed = new Piece(game.Current.Kind)
        {
            X = game.Current.X, Y = landing, Rotation = game.Current.Rotation
        }.Cells().ToArray();
        game.HardDrop();
        Check(landed.All(c => game.At(c.X, c.Y).HasValue), "Hard drop locks piece");
        Check(game.Score == distance * 2, "Hard drop score");
        for (int i = 0; i < 100 && !game.GameOver; i++) game.HardDrop();
        Check(game.GameOver, "Stacking must end the game");

        // Prepare two nearly complete rows for an O piece.
        var clearGame = new Game(new Random(1));
        var boardField = typeof(Game).GetField("board",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var board = (Tetromino?[,])boardField.GetValue(clearGame)!;
        var currentField = typeof(Game).GetProperty(nameof(Game.Current))!;
        currentField.SetValue(clearGame, new Piece(Tetromino.O) { X = 3, Y = -1 });
        for (int y = Game.Height - 2; y < Game.Height; y++)
            for (int x = 0; x < Game.Width; x++)
                if (x != 4 && x != 5) board[y, x] = Tetromino.I;
        clearGame.HardDrop();
        Check(clearGame.Lines == 2, "Two lines cleared");
        Check(clearGame.Score == 300 + 2 * (Game.Height - 1), "Line and drop scoring");
        Check(board.Cast<Tetromino?>().All(c => !c.HasValue), "Cleared rows removed");
        Console.WriteLine("All self-tests passed.");
    }
}
