namespace DataBridge_TP;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    // ! RÚBRICA 7 (PARCIAL): Navegación Shell hacia proveedores.
    private async void OnProveedoresClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("proveedores");
    }

    // ! RÚBRICA 7 (PARCIAL): Navegación Shell hacia categorías.
    private async void OnCategoriasClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("categorias");
    }

    // ! RÚBRICA 7 (PARCIAL): Navegación Shell hacia productos.
    private async void OnProductosClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("productos");
    }


    // ! RÚBRICA 7 (PARCIAL): Acceso al módulo de importación.
    private async void OnImportacionesClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("importaciones");
    }

}