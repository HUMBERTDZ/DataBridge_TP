using DataBridge_TP.Views;

namespace DataBridge_TP;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // ! RÚBRICA 7: Registro de la ruta de proveedores
        Routing.RegisterRoute("proveedores", typeof(ProveedoresPage));

        // ! RÚBRICA 7: Registro de la ruta de categorías
        Routing.RegisterRoute("categorias", typeof(CategoriasPage));

        // ! RÚBRICA 7: Registro de la ruta de productos
        Routing.RegisterRoute("productos", typeof(ProductosPage));

        // ! RÚBRICA 7: Registro de la ruta de importaciones
        Routing.RegisterRoute("importaciones", typeof(ImportacionesPage));

        // ! RÚBRICA 7: Registro de la ruta del detalle de importación
        // con parámetro de navegación para ver el detalle individual de la impoeracion de un lote
        Routing.RegisterRoute("detalle-lote", typeof(DetalleLotePage));
    }
}