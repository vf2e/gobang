using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Gobang.Controls;

public enum ButtonTone
{
    Primary,
    Secondary,
    Danger
}

public class FlatButton : Button
{
    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(nameof(Tone), typeof(ButtonTone), typeof(FlatButton),
            new PropertyMetadata(ButtonTone.Secondary));

    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(nameof(HoverBackground), typeof(Brush), typeof(FlatButton),
            new PropertyMetadata(Brushes.Transparent));

    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.Register(nameof(PressedBackground), typeof(Brush), typeof(FlatButton),
            new PropertyMetadata(Brushes.Transparent));

    static FlatButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(FlatButton),
            new FrameworkPropertyMetadata(typeof(FlatButton)));
    }

    public ButtonTone Tone
    {
        get => (ButtonTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public Brush HoverBackground
    {
        get => (Brush)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    public Brush PressedBackground
    {
        get => (Brush)GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }
}
