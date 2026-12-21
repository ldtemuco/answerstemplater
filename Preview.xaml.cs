using System;
using System.Windows;
using System.Windows.Input;
namespace AnswersTemplater;

public partial class Preview : Window
{
    double scale = 1;
    enum Mode { Page, Width, Manual }
    Mode mode;
    Point origin;
    double x, y;
    public Preview()
    {
        InitializeComponent();
        Scroll.SizeChanged += (_, _) => ResizePage();
    }
    void ResizePage()
    {
        if (mode != Mode.Manual)
        {
            scale = (Scroll.ActualWidth - 44) / 816.16;
            if (mode == Mode.Page) scale = Math.Min(scale, (Scroll.ActualHeight - 94) / 1248.16);
            scale = Math.Clamp(scale, 0.05, 4);
        }
        Paper.Width = 816.16 * scale;
        Paper.Height = 1248.16 * scale;
        Zoom.Text = $"{scale * 100:0} %";
    }
    void Magnify(int direction, Point p)
    {
        var position = Paper.TranslatePoint(new Point(), Scroll);
        double old = scale;
        mode = Mode.Manual;
        scale = Math.Clamp(scale + direction * 0.2, Math.Min(old, .25), 4);
        ResizePage();
        Scroll.UpdateLayout();
        var next = Paper.TranslatePoint(new Point(), Scroll);
        Scroll.ScrollToHorizontalOffset(Scroll.HorizontalOffset + next.X + (p.X - position.X) * scale / old - p.X);
        Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset + next.Y + (p.Y - position.Y) * scale / old - p.Y);
    }
    Point Center => new(Scroll.ViewportWidth / 2, Scroll.ViewportHeight / 2);
    void Minus(object s, RoutedEventArgs e) => Magnify(-1, Center);
    void Plus(object s, RoutedEventArgs e) => Magnify(1, Center);
    void FitWidth(object s, RoutedEventArgs e) { mode = Mode.Width; ResizePage(); }
    void FitPage(object s, RoutedEventArgs e) { mode = Mode.Page; ResizePage(); }
    void Wheel(object s, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
        Magnify(Math.Sign(e.Delta), e.GetPosition(Scroll)); e.Handled = true;
    }
    void Pan(object s, RoutedEventArgs e) => Paper.Cursor = Hand.IsChecked == true ? Cursors.Hand : Cursors.Arrow;
    void Start(object s, MouseButtonEventArgs e)
    {
        if (Hand.IsChecked != true) return;
        origin = e.GetPosition(Scroll); x = Scroll.HorizontalOffset; y = Scroll.VerticalOffset;
        Paper.CaptureMouse();
    }
    void Drag(object s, MouseEventArgs e)
    {
        if (!Paper.IsMouseCaptured) return;
        var delta = e.GetPosition(Scroll) - origin;
        Scroll.ScrollToHorizontalOffset(x - delta.X);
        Scroll.ScrollToVerticalOffset(y - delta.Y);
    }
    void Stop(object s, MouseButtonEventArgs e) => Paper.ReleaseMouseCapture();
}
