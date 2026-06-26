namespace Gobang.Models;

public sealed class GameBoard
{
    public const int DefaultSize = 15;

    private readonly Stone[] _cells;

    public GameBoard(int size = DefaultSize)
    {
        if (size < 5)
            throw new ArgumentOutOfRangeException(nameof(size), "Board size must be at least 5.");

        Size = size;
        _cells = new Stone[size * size];
    }

    private GameBoard(int size, Stone[] cells)
    {
        Size = size;
        _cells = cells;
    }

    public int Size { get; }

    public Stone this[int row, int column]
    {
        get
        {
            Validate(row, column);
            return _cells[Index(row, column)];
        }
    }

    public Stone this[BoardPosition position] => this[position.Row, position.Column];

    public Stone GetByIndex(int index) => _cells[index];

    public int Index(int row, int column) => row * Size + column;

    public bool IsEmpty(int row, int column) => this[row, column] == Stone.Empty;

    public bool IsEmpty(BoardPosition position) => IsEmpty(position.Row, position.Column);

    public int EmptyCount
    {
        get
        {
            var count = 0;
            for (var i = 0; i < _cells.Length; i++)
            {
                if (_cells[i] == Stone.Empty)
                    count++;
            }

            return count;
        }
    }

    public GameBoard Clone()
    {
        var copy = new Stone[_cells.Length];
        Array.Copy(_cells, copy, _cells.Length);
        return new GameBoard(Size, copy);
    }

    public void SetStone(BoardPosition position, Stone stone)
    {
        Validate(position.Row, position.Column);
        _cells[Index(position.Row, position.Column)] = stone;
    }

    public void SetStone(int row, int column, Stone stone)
    {
        Validate(row, column);
        _cells[Index(row, column)] = stone;
    }

    public void Clear()
    {
        Array.Clear(_cells, 0, _cells.Length);
    }

    private void Validate(int row, int column)
    {
        if (row < 0 || row >= Size || column < 0 || column >= Size)
            throw new ArgumentOutOfRangeException($"Position ({row}, {column}) is outside board.");
    }
}
