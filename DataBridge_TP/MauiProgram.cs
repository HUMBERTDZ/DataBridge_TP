using Microsoft.Extensions.Logging;
using DataBridge.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;


namespace DataBridge_TP;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif


        using var stream = typeof(MauiProgram).Assembly
                               .GetManifestResourceStream("DataBridge.Config")
                           ?? throw new InvalidOperationException(
                               "No se encontró appsettings.json.");

        using var json = JsonDocument.Parse(stream);

        var connectionString = json.RootElement
                                   .GetProperty("ConnectionStrings")
                                   .GetProperty("DataBridge")
                                   .GetString()
                               ?? throw new InvalidOperationException(
                                   "No se encontró la cadena de conexión DataBridge.");

// Registrar la fábrica de contextos de EF Core
        builder.Services.AddDbContextFactory<DataBridgeContext>(options => options.UseSqlServer(connectionString));

// Registrar MainPage para inyección de dependencias
        builder.Services.AddTransient<MainPage>();


        return builder.Build();
    }
}