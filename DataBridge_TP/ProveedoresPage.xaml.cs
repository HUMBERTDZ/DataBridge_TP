using DataBridge_TP.ViewModels;

namespace DataBridge_TP;

public partial class ProveedoresPage : ContentPage
{
    private readonly ProveedoresViewModel _viewModel;

    // ! RÚBRICA 6: Inyección del ViewModel
    public ProveedoresPage(ProveedoresViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        // ! RÚBRICA 6: Configuración del BindingContext
        BindingContext = _viewModel;
    }

    // ! RÚBRICA 6: Cargar los datos al mostrar la página
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarAsync();
    }

    // ! RÚBRICA 12: Confirmación DELETE
    private async void OnEliminarClicked(object sender, EventArgs e)
    {
        if (!_viewModel.PuedeEliminar || _viewModel.EstaOcupado)
            return;

        bool confirmar = await DisplayAlertAsync(
            "Confirmar eliminación",
            "¿Deseas eliminar el proveedor seleccionado?",
            "Eliminar",
            "Cancelar");

        if (confirmar &&
            _viewModel.EliminarCommand.CanExecute(null))
        {
            _viewModel.EliminarCommand.Execute(null);
        }
    }
}