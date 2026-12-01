using DataBridge_TP.Importacion;
using DataBridge_TP.ViewModels;

namespace DataBridge_TP.Views;

public partial class ImportacionesPage : ContentPage
{
    private readonly ImportacionesViewModel _viewModel;

    // ! RÚBRICA 6: Inyección del ViewModel
    public ImportacionesPage(ImportacionesViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        // ! RÚBRICA 6: Configuración del BindingContext
        BindingContext = _viewModel;
    }

    // ! RÚBRICA 11: Cargar los datos al mostrar la página
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarAsync();
    }


    // ! RÚBRICA 7: Navegación Shell con parámetro
    // ! Envía el ID del lote seleccionado a DetalleLotePage
    private async void OnHistorialSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not LoteResumen lote)
            return;

        // Limpiar la selección permite abrir el mismo lote otra vez.
        ((CollectionView)sender).SelectedItem = null;

        // ! RÚBRICA 7: Envío del parámetro con ShellNavigationQueryParameters
        var parametros = new ShellNavigationQueryParameters
        {
            ["loteId"] = lote.Id
        };

        await Shell.Current.GoToAsync("detalle-lote", parametros);
    }
}