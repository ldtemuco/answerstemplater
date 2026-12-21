using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace AnswersTemplater;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Actualiza la barra de progreso y el mensaje de estado.
    /// </summary>
    public void SetProgress(double percentage, string message, int duration = 500)
    {
        StatusText.Text = message;

        double target = Math.Clamp(percentage, 0, 100);

        var animation = new DoubleAnimation
        {
            From = LoadingProgress.Value,
            To = target,
            Duration = TimeSpan.FromMilliseconds(duration),
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };

        LoadingProgress.BeginAnimation(
            System.Windows.Controls.Primitives.RangeBase.ValueProperty,
            animation
        );
    }

    /// <summary>
    /// Desvanece progresivamente la ventana de inicio.
    /// </summary>
    public Task FadeOutAsync(int duration = 500)
    {
        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        var animation = new DoubleAnimation
        {
            From = Opacity,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(duration),
            EasingFunction = new QuadraticEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };

        animation.Completed += (_, _) =>
        {
            completion.TrySetResult(true);
        };

        BeginAnimation(OpacityProperty, animation);

        return completion.Task;
    }
}