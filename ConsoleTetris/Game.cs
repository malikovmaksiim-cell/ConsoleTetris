namespace ConsoleTetris;

public enum Tetromino { I, O, T, S, Z, J, L }

public readonly record struct Cell(int X, int Y);

public sealed class Piece
{
    private static readonly Dictionary<Tetromino, Cell[]> Shapes = new()
    {
        [Tetromino.I] = [new(0, 1), new(1, 1), new(2, 1), new(3, 1)],
        [Tetromino.O] = [new(1, 0), new(2, 0), new(1, 1), new(2, 1)],
        [Tetromino.T] = [new(1, 0), new(0, 1), new(1, 1), new(2, 1)],
        [Tetromino.S] = [new(1, 0), new(2, 0), new(0, 1), new(1, 1)],
        [Tetromino.Z] = [new(0, 0), new(1, 0), new(1, 1), new(2, 1)],
        [Tetromino.J] = [new(0, 0), new(0, 1), new(1, 1), new(2, 1)],
        [Tetromino.L] = [new(2, 0), new(0, 1), new(1, 1), new(2, 1)]
    };

    public Tetromino Kind { get; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Rotation { get; set; }

    public Piece(Tetromino kind) => Kind = kind;

    public IEnumerable<Cell> Cells(int? rotation = null)
    {
        int turns = ((rotation ?? Rotation) % 4 + 4) % 4;
        int size = Kind == Tetromino.I ? 4 : 3;
        foreach (var original in Shapes[Kind])
        {
            int x = original.X, y = original.Y;
            if (Kind != Tetromino.O)
                for (int i = 0; i < turns; i++)
                    (x, y) = (size - 1 - y, x);
            yield return new Cell(X + x, Y + y);
        }
    }
}

public sealed class Game
{
    public const int Width = 10, Height = 20;
    private readonly Tetromino?[,] board = new Tetromino?[Height, Width];
    private readonly Queue<Tetromino> bag = new();
    private readonly Random random;

    public Piece Current { get; private set; } = null!;
    public Tetromino Next => bag.Peek();
    public int Score { get; private set; }
    public int Lines { get; private set; }
    public int Level => 1 + Lines / 10;
    public bool GameOver { get; private set; }
    public Tetromino? At(int x, int y) => board[y, x];

    public Game(Random? random = null)
    {
        this.random = random ?? new Random();
        Spawn();
    }

    private void FillBag()
    {
        if (bag.Count > 0) return;
        var pieces = Enum.GetValues<Tetromino>();
        random.Shuffle(pieces);
        foreach (var kind in pieces) bag.Enqueue(kind);
    }

    private void Spawn()
    {
        FillBag();
        Current = new Piece(bag.Dequeue()) { X = 3, Y = -1 };
        FillBag();
        if (!Fits(Current.X, Current.Y, Current.Rotation)) GameOver = true;
    }

    private bool Fits(int x, int y, int rotation)
    {
        int oldX = Current.X, oldY = Current.Y;
        Current.X = x;
        Current.Y = y;
        bool fits = Current.Cells(rotation).All(c =>
            c.X >= 0 && c.X < Width && c.Y < Height &&
            (c.Y < 0 || board[c.Y, c.X] is null));
        Current.X = oldX;
        Current.Y = oldY;
        return fits;
    }

    public bool Move(int dx)
    {
        if (GameOver || !Fits(Current.X + dx, Current.Y, Current.Rotation)) return false;
        Current.X += dx;
        return true;
    }

    public bool Rotate()
    {
        if (GameOver) return false;
        int rotation = (Current.Rotation + 1) % 4;
        // Try small offsets to allow rotation near walls and the floor.
        foreach (var offset in new Cell[] { new(0, 0), new(-1, 0), new(1, 0), new(-2, 0), new(2, 0), new(0, -1) })
        {
            if (!Fits(Current.X + offset.X, Current.Y + offset.Y, rotation)) continue;
            Current.X += offset.X;
            Current.Y += offset.Y;
            Current.Rotation = rotation;
            return true;
        }
        return false;
    }

    public void Fall(bool softDrop = false)
    {
        if (GameOver) return;
        if (Fits(Current.X, Current.Y + 1, Current.Rotation))
        {
            Current.Y++;
            if (softDrop) Score++;
        }
        else Lock();
    }

    public void HardDrop()
    {
        if (GameOver) return;
        while (Fits(Current.X, Current.Y + 1, Current.Rotation))
        {
            Current.Y++;
            Score += 2;
        }
        Lock();
    }

    private void Lock()
    {
        var cells = Current.Cells().ToArray();
        if (cells.Any(c => c.Y < 0))
        {
            GameOver = true;
            return;
        }
        foreach (var c in cells) board[c.Y, c.X] = Current.Kind;
        int cleared = 0;
        for (int y = Height - 1; y >= 0; y--)
        {
            bool full = true;
            for (int x = 0; x < Width; x++) full &= board[y, x].HasValue;
            if (!full) continue;
            cleared++;
            for (int row = y; row > 0; row--)
                for (int x = 0; x < Width; x++) board[row, x] = board[row - 1, x];
            for (int x = 0; x < Width; x++) board[0, x] = null;
            y++;
        }
        Score += cleared switch { 1 => 100, 2 => 300, 3 => 500, 4 => 800, _ => 0 } * Level;
        Lines += cleared;
        Spawn();
    }

    public int LandingY()
    {
        int y = Current.Y;
        while (Fits(Current.X, y + 1, Current.Rotation)) y++;
        return y;
    }
}
