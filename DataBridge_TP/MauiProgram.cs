using Microsoft.Extensions.Logging;
using DataBridge.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using DataBridge_TP.Services;
using DataBridge_TP.ViewModels;
using DataBridge_TP.Views;
using DataBridge_TP.Importacion.Servicios;
using DataBridge_TP.Views;
using DataBridge_TP.ViewModels;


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


        // ! RÚBRICA 6: Inyección de servicios y ViewModels.
        builder.Services.AddTransient<ProveedorService>();
        builder.Services.AddTransient<ProveedoresViewModel>();

        builder.Services.AddTransient<CategoriaService>();
        builder.Services.AddTransient<CategoriasViewModel>();

        builder.Services.AddTransient<ProductoService>();
        builder.Services.AddTransient<ProductosViewModel>();

        // ! RÚBRICA 6: Registro de las páginas con dependencias.
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<ProveedoresPage>();
        builder.Services.AddTransient<CategoriasPage>();
        builder.Services.AddTransient<ProductosPage>();

        // ! RÚBRICA 8, 9 y 10: Servicio de procesamiento asíncrono, progreso, cancelación y sincronización
        // ! RÚBRICA 11 y 12: Persistencia e historial SQL
        builder.Services.AddTransient<ServicioLotes>();

        builder.Services.AddTransient<ServicioPrevisualizacion>();
        builder.Services.AddTransient<ImportacionesViewModel>();
        builder.Services.AddTransient<ImportacionesPage>();

        // ! RÚBRICA 6: Registro del ViewModel y su página
        // ! RÚBRICA 7: Página de destino para la navegación parametrizada
        builder.Services.AddTransient<DetalleLoteViewModel>();
        builder.Services.AddTransient<DetalleLotePage>();


        // ! RÚBRICA 5: Utilización de consultas genéricas.
        // ! RÚBRICA 11: Aplicación transaccional sobre SQL Server.
        // ! RÚBRICA 12: INSERT y UPDATE de productos desde lotes.
        builder.Services.AddTransient<ServicioAplicacionLotes>();


        // Registrar MainPage para inyección de dependencias
        builder.Services.AddTransient<MainPage>();


        return builder.Build();
    }
}