using MauiSkiaUi;
using DrawnUi.Draw;
using Microsoft.Extensions.Logging;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSkiaUi()
            .UseDrawnUi()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // DrawnUi CPU pre-rendering runs an extra synchronous measure+draw on the main thread when an
        // accelerated canvas first gets its size, at a run-loop point that varies; turn it off so the
        // benchmark times exactly the first GPU frame.
        Super.IsPrerenderingEnabled = false;

#if ANDROID
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<TableCellLabel, TableCellLabelHandler>());
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
