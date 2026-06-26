using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Gobang.Models;
using Gobang.Services;

namespace Gobang.ViewModels;

public sealed class GameViewModel : INotifyPropertyChanged
{
    private readonly IGameAiService _aiService;
    private readonly GameEngine _engine;
    private CancellationTokenSource? _aiCts;

    private string _statusText = "准备开始";
    private string _hintText = "黑棋先行，点击棋盘落子";
    private bool _isBusy;
    private bool _isHumanBlack = true;
    private AiDifficulty _difficulty = AiDifficulty.Normal;
    private Stone _hoverStone = Stone.Empty;
    private int _hoverRow = -1;
    private bool _enableForbiddenMoves;

    public GameViewModel(IGameAiService aiService)
    {
        _aiService = aiService;
        _engine = new GameEngine();
        _engine.Configure(CreateOptions());
        Cells = new ObservableCollection<CellViewModel>();

        for (var row = 0; row < _engine.Board.Size; row++)
        {
            for (var column = 0; column < _engine.Board.Size; column++)
                Cells.Add(new CellViewModel(row, column));
        }

        NewGameCommand = new RelayCommand(StartNewGame);
        UndoCommand = new RelayCommand(UndoMove, () => CanUndo);
        PlaceStoneCommand = new AsyncRelayCommand(() => PlaceAtAsync(HoverRow, HoverColumn), () => CanPlaceAt(HoverRow, HoverColumn));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<CellViewModel> Cells { get; }

    public ICommand NewGameCommand { get; }

    public ICommand UndoCommand { get; }

    public ICommand PlaceStoneCommand { get; }

    public int BoardSize => _engine.Board.Size;

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string HintText
    {
        get => _hintText;
        private set => SetProperty(ref _hintText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                ((RelayCommand)UndoCommand).RaiseCanExecuteChanged();
                ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsHumanBlack
    {
        get => _isHumanBlack;
        set
        {
            if (SetProperty(ref _isHumanBlack, value))
                StartNewGame();
        }
    }

    public AiDifficulty Difficulty
    {
        get => _difficulty;
        set => SetProperty(ref _difficulty, value);
    }

    public int HoverRow
    {
        get => _hoverRow;
        set
        {
            if (SetProperty(ref _hoverRow, value))
                ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();
        }
    }

    public int HoverColumn
    {
        get => _hoverColumn;
        set
        {
            if (SetProperty(ref _hoverColumn, value))
                ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();
        }
    }

    private int _hoverColumn = -1;

    public bool EnableForbiddenMoves
    {
        get => _enableForbiddenMoves;
        set
        {
            if (SetProperty(ref _enableForbiddenMoves, value))
            {
                _engine.Configure(CreateOptions());
                StartNewGame();
            }
        }
    }

    private int _boardRevision;

    public int BoardRevision
    {
        get => _boardRevision;
        private set => SetProperty(ref _boardRevision, value);
    }

    public IReadOnlyList<BoardPosition> WinningLine => _engine.WinningLine;

    public bool CanUndo => _engine.Moves.Count > 0 && !IsBusy && _engine.Phase == GamePhase.InProgress;

    public void StartNewGame()
    {
        CancelAi();
        var humanStone = IsHumanBlack ? Stone.Black : Stone.White;
        _engine.NewGame(Stone.Black);
        RefreshBoard();
        UpdateStatus();

        if (!IsHumanTurn(humanStone))
            _ = RunAiTurnAsync();
    }

    public void UpdateHover(int row, int column, bool isInside)
    {
        if (!isInside)
        {
            HoverRow = -1;
            HoverColumn = -1;
            SetHoverPreview(Stone.Empty);
            return;
        }

        HoverRow = row;
        HoverColumn = column;
        if (CanPlaceAt(row, column))
            SetHoverPreview(_engine.CurrentPlayer);
        else
            SetHoverPreview(Stone.Empty);
    }

    public async Task PlaceAtAsync(int row, int column)
    {
        if (!CanPlaceAt(row, column))
            return;

        var position = new BoardPosition(row, column);
        if (!_engine.TryPlay(position, out var error))
        {
            HintText = error ?? "无法落子";
            return;
        }

        RefreshBoard();
        UpdateStatus();

        if (_engine.Phase != GamePhase.InProgress)
            return;

        await RunAiTurnAsync();
    }

    private async Task RunAiTurnAsync()
    {
        if (_engine.Phase != GamePhase.InProgress)
            return;

        var current = _engine.CurrentPlayer;
        if (IsHumanStone(current))
            return;

        CancelAi();
        _aiCts = new CancellationTokenSource();
        var timeoutMs = Difficulty switch
        {
            AiDifficulty.Beginner => 1000,
            AiDifficulty.Normal => 1800,
            AiDifficulty.Expert => 3500,
            AiDifficulty.Master => 6000,
            _ => 1800
        };
        _aiCts.CancelAfter(timeoutMs);
        IsBusy = true;
        HintText = "电脑思考中…";
        ((RelayCommand)UndoCommand).RaiseCanExecuteChanged();
        ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();

        try
        {
            var move = await _aiService.GetBestMoveAsync(
                _engine.Board.Clone(),
                current,
                Difficulty,
                CreateOptions(),
                _aiCts.Token);

            if (move is null || _engine.Phase != GamePhase.InProgress)
            {
                HintText = "电脑未能落子，请重试或悔棋。";
                return;
            }

            if (!_engine.TryPlay(move.Value, out var playError))
            {
                HintText = playError ?? "电脑落子失败。";
                return;
            }
            RefreshBoard();
            UpdateStatus();
        }
        catch (OperationCanceledException)
        {
            // AI 内部时限或外部取消时，Search 已返回当前最优解；此处仅兜底提示
        }
        catch (Exception)
        {
            HintText = "电脑思考异常，请重新开始对局。";
        }
        finally
        {
            IsBusy = false;
            ((RelayCommand)UndoCommand).RaiseCanExecuteChanged();
            ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();
        }
    }

    private void UndoMove()
    {
        if (!CanUndo)
            return;

        CancelAi();

        var humanStone = IsHumanBlack ? Stone.Black : Stone.White;
        var undoCount = IsHumanStone(_engine.CurrentPlayer) ? 1 : 2;

        for (var i = 0; i < undoCount; i++)
        {
            if (!_engine.TryUndo(out _))
                break;
        }

        RefreshBoard();
        UpdateStatus();
        HintText = IsHumanStone(_engine.CurrentPlayer)
            ? "已悔棋，请继续落子"
            : "已悔棋";
    }

    private GameOptions CreateOptions()
        => EnableForbiddenMoves ? GameOptions.WithForbiddenMoves : GameOptions.Standard;

    private void CancelAi()
    {
        if (_aiCts is null)
            return;

        _aiCts.Cancel();
        _aiCts.Dispose();
        _aiCts = null;
    }

    private bool CanPlaceAt(int row, int column)
    {
        if (IsBusy || row < 0 || column < 0)
            return false;

        if (!IsHumanStone(_engine.CurrentPlayer))
            return false;

        return _engine.CanPlayAt(new BoardPosition(row, column));
    }

    private bool IsHumanStone(Stone stone)
        => stone == (IsHumanBlack ? Stone.Black : Stone.White);

    private bool IsHumanTurn(Stone stone) => IsHumanStone(stone);

    private void RefreshBoard()
    {
        foreach (var cell in Cells)
        {
            var stone = _engine.Board[cell.Row, cell.Column];
            cell.Stone = stone;
            cell.IsWinning = _engine.WinningLine.Any(p => p.Row == cell.Row && p.Column == cell.Column);
            cell.IsLastMove = _engine.LastMove is { } last
                              && last.Row == cell.Row
                              && last.Column == cell.Column;
            cell.IsHover = cell.Row == HoverRow && cell.Column == HoverColumn;
            cell.HoverStone = cell.IsHover ? _hoverStone : Stone.Empty;
        }

        OnPropertyChanged(nameof(WinningLine));
        BoardRevision++;
    }

    private void SetHoverPreview(Stone stone)
    {
        _hoverStone = stone;
        foreach (var cell in Cells)
        {
            cell.IsHover = cell.Row == HoverRow && cell.Column == HoverColumn;
            cell.HoverStone = cell.IsHover ? stone : Stone.Empty;
        }

        BoardRevision++;
    }

    private void UpdateStatus()
    {
        StatusText = _engine.Phase switch
        {
            GamePhase.Ready => "准备开始",
            GamePhase.InProgress => _engine.CurrentPlayer == Stone.Black ? "轮到黑棋" : "轮到白棋",
            GamePhase.BlackWins => "黑棋获胜！",
            GamePhase.WhiteWins => "白棋获胜！",
            GamePhase.Draw => "平局",
            _ => StatusText
        };

        HintText = _engine.Phase switch
        {
            GamePhase.InProgress when IsHumanStone(_engine.CurrentPlayer) && EnableForbiddenMoves && _engine.CurrentPlayer == Stone.Black
                => "请在棋盘上点击落子（黑棋需遵守禁手规则）",
            GamePhase.InProgress when IsHumanStone(_engine.CurrentPlayer) => "请在棋盘上点击落子",
            GamePhase.InProgress => "电脑思考中…",
            GamePhase.BlackWins => IsHumanBlack ? "恭喜你获胜！" : "电脑获胜，再来一局？",
            GamePhase.WhiteWins => !IsHumanBlack ? "恭喜你获胜！" : "电脑获胜，再来一局？",
            GamePhase.Draw => "棋盘已满，不分胜负",
            _ => HintText
        };

        ((RelayCommand)UndoCommand).RaiseCanExecuteChanged();
        ((AsyncRelayCommand)PlaceStoneCommand).RaiseCanExecuteChanged();
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class CellViewModel : INotifyPropertyChanged
{
    private Stone _stone;
    private Stone _hoverStone;
    private bool _isWinning;
    private bool _isLastMove;
    private bool _isHover;

    public CellViewModel(int row, int column)
    {
        Row = row;
        Column = column;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Row { get; }

    public int Column { get; }

    public Stone Stone
    {
        get => _stone;
        set
        {
            if (_stone == value)
                return;
            _stone = value;
            OnPropertyChanged();
        }
    }

    public Stone HoverStone
    {
        get => _hoverStone;
        set
        {
            if (_hoverStone == value)
                return;
            _hoverStone = value;
            OnPropertyChanged();
        }
    }

    public bool IsWinning
    {
        get => _isWinning;
        set
        {
            if (_isWinning == value)
                return;
            _isWinning = value;
            OnPropertyChanged();
        }
    }

    public bool IsLastMove
    {
        get => _isLastMove;
        set
        {
            if (_isLastMove == value)
                return;
            _isLastMove = value;
            OnPropertyChanged();
        }
    }

    public bool IsHover
    {
        get => _isHover;
        set
        {
            if (_isHover == value)
                return;
            _isHover = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
