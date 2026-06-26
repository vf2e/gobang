using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Gobang.ViewModels;

namespace Gobang.Controls;

public class BoardControl : Control
{
  private const double PaddingDip = 28;
  private const double StoneInsetRatio = 0.12;

  public static readonly DependencyProperty ViewModelProperty =
      DependencyProperty.Register(nameof(ViewModel), typeof(GameViewModel), typeof(BoardControl),
          new PropertyMetadata(null, OnViewModelChanged));

  public static readonly RoutedEvent CellClickedEvent =
      EventManager.RegisterRoutedEvent(nameof(CellClicked), RoutingStrategy.Bubble,
          typeof(RoutedEventHandler), typeof(BoardControl));

  public static readonly RoutedEvent CellHoverEvent =
      EventManager.RegisterRoutedEvent(nameof(CellHover), RoutingStrategy.Bubble,
          typeof(RoutedEventHandler), typeof(BoardControl));

  private GameViewModel? _subscribedVm;

  static BoardControl()
  {
    DefaultStyleKeyProperty.OverrideMetadata(typeof(BoardControl),
        new FrameworkPropertyMetadata(typeof(BoardControl)));
  }

  public GameViewModel? ViewModel
  {
    get => (GameViewModel?)GetValue(ViewModelProperty);
    set => SetValue(ViewModelProperty, value);
  }

  public event RoutedEventHandler CellClicked
  {
    add => AddHandler(CellClickedEvent, value);
    remove => RemoveHandler(CellClickedEvent, value);
  }

  public event RoutedEventHandler CellHover
  {
    add => AddHandler(CellHoverEvent, value);
    remove => RemoveHandler(CellHoverEvent, value);
  }

  protected override void OnMouseMove(MouseEventArgs e)
  {
    base.OnMouseMove(e);
    if (ViewModel is null)
      return;

    var point = e.GetPosition(this);
    if (!TryHitTest(point, out var row, out var column))
    {
      ViewModel.UpdateHover(-1, -1, false);
      return;
    }

    ViewModel.UpdateHover(row, column, true);
    InvalidateVisual();
  }

  protected override void OnMouseLeave(MouseEventArgs e)
  {
    base.OnMouseLeave(e);
    ViewModel?.UpdateHover(-1, -1, false);
    InvalidateVisual();
  }

  protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
  {
    base.OnMouseLeftButtonDown(e);
    if (ViewModel is null || ViewModel.IsBusy)
      return;

    var point = e.GetPosition(this);
    if (!TryHitTest(point, out var row, out var column))
      return;

    RaiseEvent(new BoardCellRoutedEventArgs(CellClickedEvent, row, column));
    e.Handled = true;
  }

  protected override void OnRender(DrawingContext dc)
  {
    base.OnRender(dc);

    if (ViewModel is null)
      return;

    var size = Math.Min(ActualWidth, ActualHeight);
    if (size <= 0)
      return;

    var boardSize = ViewModel.BoardSize;
    var gridSpan = size - PaddingDip * 2;
    var cell = gridSpan / (boardSize - 1);
    var originX = (ActualWidth - gridSpan) / 2;
    var originY = (ActualHeight - gridSpan) / 2;

    var wood = (Brush)FindResource("BrushBoardWoodGradient");
    var line = (Brush)FindResource("BrushBoardLine");
  var boardRect = new Rect(originX - cell * 0.45, originY - cell * 0.45, gridSpan + cell * 0.9, gridSpan + cell * 0.9);
    dc.DrawRoundedRectangle(wood, new Pen((Brush)FindResource("BrushBoardLine"), 1.5), boardRect, 12, 12);

    var gridPen = new Pen(line, 1.2);
    for (var i = 0; i < boardSize; i++)
    {
      var x = originX + i * cell;
      var y = originY + i * cell;
      dc.DrawLine(gridPen, new Point(originX, y), new Point(originX + gridSpan, y));
      dc.DrawLine(gridPen, new Point(x, originY), new Point(x, originY + gridSpan));
    }

    DrawStarPoints(dc, boardSize, originX, originY, cell, line);

    foreach (var cellVm in ViewModel.Cells)
    {
      var center = new Point(originX + cellVm.Column * cell, originY + cellVm.Row * cell);
      var radius = cell * (0.5 - StoneInsetRatio);

      if (cellVm.Stone != Models.Stone.Empty)
        DrawStone(dc, center, radius, cellVm.Stone, cellVm.IsWinning, cellVm.IsLastMove);
      else if (cellVm.HoverStone != Models.Stone.Empty)
        DrawStone(dc, center, radius, cellVm.HoverStone, false, false, 0.45);
    }
  }

  private void DrawStarPoints(DrawingContext dc, int boardSize, double originX, double originY, double cell, Brush brush)
  {
    if (boardSize != 15)
      return;

    var points = new[] { 3, 7, 11 };
    var fill = brush;
    foreach (var row in points)
    {
      foreach (var column in points)
      {
        if (row == 7 && column == 7)
        {
          dc.DrawEllipse(fill, null, new Point(originX + column * cell, originY + row * cell), 4.2, 4.2);
        }
        else
        {
          dc.DrawEllipse(fill, null, new Point(originX + column * cell, originY + row * cell), 3.2, 3.2);
        }
      }
    }
  }

  private void DrawStone(
      DrawingContext dc,
      Point center,
      double radius,
      Models.Stone stone,
      bool isWinning,
      bool isLastMove,
      double opacity = 1)
  {
    Brush fill = stone == Models.Stone.Black
        ? (Brush)FindResource("BrushStoneBlackGradient")
        : (Brush)FindResource("BrushStoneWhiteGradient");

    var group = new DrawingGroup { Opacity = opacity };
    using (var ctx = group.Open())
    {
      ctx.DrawEllipse(fill, new Pen(Brushes.Black, isWinning ? 2.5 : 1.2), center, radius, radius);
      if (isLastMove)
      {
        var markBrush = stone == Models.Stone.Black ? Brushes.White : Brushes.Black;
        ctx.DrawEllipse(markBrush, null, center, radius * 0.22, radius * 0.22);
      }

      if (isWinning)
      {
        ctx.DrawEllipse(null, new Pen((Brush)FindResource("ClrPrimary"), 3), center, radius + 3, radius + 3);
      }
    }

    dc.DrawDrawing(group);
  }

  private bool TryHitTest(Point point, out int row, out int column)
  {
    row = -1;
    column = -1;

    if (ViewModel is null)
      return false;

    var boardSize = ViewModel.BoardSize;
    var size = Math.Min(ActualWidth, ActualHeight);
    var gridSpan = size - PaddingDip * 2;
    var cell = gridSpan / (boardSize - 1);
    var originX = (ActualWidth - gridSpan) / 2;
    var originY = (ActualHeight - gridSpan) / 2;

    var localX = point.X - originX;
    var localY = point.Y - originY;

    if (localX < -cell * 0.5 || localY < -cell * 0.5 || localX > gridSpan + cell * 0.5 || localY > gridSpan + cell * 0.5)
      return false;

    column = (int)Math.Round(localX / cell);
    row = (int)Math.Round(localY / cell);

    return row >= 0 && row < boardSize && column >= 0 && column < boardSize;
  }

  private static void OnViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
  {
    if (d is not BoardControl control)
      return;

    if (control._subscribedVm is not null)
      control._subscribedVm.PropertyChanged -= control.OnViewModelPropertyChanged;

    control._subscribedVm = e.NewValue as GameViewModel;
    if (control._subscribedVm is not null)
      control._subscribedVm.PropertyChanged += control.OnViewModelPropertyChanged;

    control.InvalidateVisual();
  }

  private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
  {
    if (e.PropertyName is nameof(GameViewModel.BoardRevision) or nameof(GameViewModel.IsBusy))
      InvalidateVisual();
  }
}

public sealed class BoardCellRoutedEventArgs : RoutedEventArgs
{
  public BoardCellRoutedEventArgs(RoutedEvent routedEvent, int row, int column)
      : base(routedEvent)
  {
    Row = row;
    Column = column;
  }

  public int Row { get; }

  public int Column { get; }
}
