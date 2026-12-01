using DataBridge_TP.ViewModels;

namespace DataBridge_TP.Views;

public partial class CategoriasPage : ContentPage
{
    private readonly CategoriasViewModel _viewModel;

    // ! RÚBRICA 6: Inyección del ViewModel
    public CategoriasPage(CategoriasViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        // ! RÚBRICA 6: Configuración del BindingContext
        BindingContext = _viewModel;
    }

    // ! RÚBRICA 6: Cargar datos cuando se muestra la página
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
            "¿Deseas eliminar la categoría seleccionada?",
            "Eliminar",
            "Cancelar");

        if (confirmar &&
            _viewModel.EliminarCommand.CanExecute(null))
        {
            _viewModel.EliminarCommand.Execute(null);
        }
    }
}