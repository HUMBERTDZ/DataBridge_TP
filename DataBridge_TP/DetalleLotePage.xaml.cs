using DataBridge_TP.ViewModels;

namespace DataBridge_TP.Views;

// ! RÚBRICA 7: Recepción de parámetros mediante IQueryAttributable.
public partial class DetalleLotePage : ContentPage, IQueryAttributable
{
    private readonly DetalleLoteViewModel _viewModel;
    private int _loteId;

    // ! RÚBRICA 6: Inyección del ViewModel.
    public DetalleLotePage(DetalleLoteViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    // ! RÚBRICA 7: Recibir el identificador del lote
    // ! enviado desde ImportacionesPage mediante Shell.
    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (query.TryGetValue("loteId", out var valor) &&
            valor is int id &&
            id > 0)
        {
            _loteId = id;
        }
        else
        {
            _loteId = 0;
        }
    }

    // ! RÚBRICA 7: Consultar el lote recibido como parámetro.
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarAsync(_loteId);
    }


    // ! RÚBRICA 12: Confirmación para aplicar el lote.
    // La vista solicita la confirmación;
    // el ViewModel ejecuta la operación.
    private async void OnAplicarClicked(object sender, EventArgs e)
    {
        if (!_viewModel.PuedeAplicar)
            return;

        bool confirmar = await DisplayAlertAsync(
            "Aplicar lote",
            "Se insertarán los productos nuevos y se " +
            "actualizarán los existentes del mismo proveedor. " +
            "¿Deseas continuar?",
            "Aplicar",
            "Cancelar");

        if (confirmar &&
            _viewModel.PuedeAplicar &&
            _viewModel.AplicarCommand.CanExecute(null))
        {
            _viewModel.AplicarCommand.Execute(null);
        }
    }
}