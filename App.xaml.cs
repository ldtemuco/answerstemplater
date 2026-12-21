using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace AnswersTemplater;


using DispatchThread = System.Windows.Threading.Dispatcher;

public partial class App : Application
{
    private const int MinimumSplashTimeMs = 4000;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        SplashWindow? splash = null;

        try
        {
            /*
             * Mostrar SplashScreen
             */

            splash = new SplashWindow();
            splash.Show();

            var stopwatch = Stopwatch.StartNew();

            async Task WaitUntilAsync(double fraction)
            {
                int remaining = (int)(
                    MinimumSplashTimeMs * fraction
                    - stopwatch.ElapsedMilliseconds
                );

                if (remaining > 0)
                {
                    await Task.Delay(remaining);
                }
            }

            /*
             * Iniciar aplicación
             */

            splash.SetProgress(
                15,
                "Iniciando aplicación...",
                600
            );

            await WaitUntilAsync(0.15);

            /*
             * Cargar recursos
             */

            splash.SetProgress(
                40,
                "Cargando plantilla...",
                1000
            );

            await DispatchThread.Yield(
                DispatcherPriority.Background
            );

            Page.Preload();

            await WaitUntilAsync(0.40);

            /*
             * Preparar interfaz
             */

            splash.SetProgress(
                75,
                "Preparando interfaz...",
                1400
            );

            await DispatchThread.Yield(
                DispatcherPriority.Background
            );

            Editor editor = new Editor();

            MainWindow = editor;

            await WaitUntilAsync(0.75);

            /*
             * Finalizar inicialización
             */

            splash.SetProgress(
                95,
                "Finalizando inicialización...",
                700
            );

            await WaitUntilAsync(0.925);

            splash.SetProgress(
                100,
                "Carga completada.",
                300
            );

            await WaitUntilAsync(1.0);

            /*
             * Mostrar ventana principal
             */

            ShutdownMode = ShutdownMode.OnMainWindowClose;

            editor.Show();

            /*
             * Desvanecer SplashScreen
             */

            await splash.FadeOutAsync();

            splash.Close();

            stopwatch.Stop();
        }
        catch (Exception ex)
        {
            splash?.Close();

            MessageBox.Show(
                $"No se pudo iniciar la aplicación.\n\n" +
                $"{ex.GetBaseException().Message}",
                "Error de inicialización",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            Shutdown(-1);
        }
    }
}