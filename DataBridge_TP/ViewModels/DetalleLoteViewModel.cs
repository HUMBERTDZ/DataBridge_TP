
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DataBridge_TP.Importacion;
using DataBridge_TP.Importacion.Servicios;
using Microsoft.Maui.Controls;

namespace DataBridge_TP.ViewModels;

// ! RÚBRICA 6: MVVM mediante INotifyPropertyChanged
public sealed class DetalleLoteViewModel : INotifyPropertyChanged
{
    private readonly ServicioLotes _servicio;
    private readonly ServicioAplicacionLotes _aplicacion;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ! RÚBRICA 6: Colección observable para CollectionView
    public ObservableCollection<FilaDetalleLote> Filas { get; } = new();

    private DetalleLoteDatos? _lote;

    public DetalleLoteDatos? Lote
    {
        get => _lote;
        private set
        {
            if (!SetProperty(ref _lote, value))
                return;

            Notificar(nameof(Resumen));
            Notificar(nameof(Fechas));
            Notificar(nameof(PuedeAplicar));
        }
    }

    public string Resumen
    {
        get
        {
            if (Lote is null) return "Sin información.";

            int total = Lote.Filas.Count;
            int validos = Lote.Filas.Count(
                f => f.Resultado == "VALIDO");
            int rechazados = Lote.Filas.Count(
                f => f.Resultado == "RECHAZADO");

            return $"Total: {total} | " +
                   $"Válidos: {validos} | " +
                   $"Rechazados: {rechazados}";
        }
    }

    public string Fechas
    {
        get
        {
            if (Lote is null)
                return string.Empty;

            string inicio = Lote.FechaInicio
                .ToString("dd/MM/yyyy HH:mm");

            string fin = Lote.FechaFin?.ToString(
                "dd/MM/yyyy HH:mm") ?? "Pendiente";

            return $"Inicio: {inicio} | Fin: {fin}";
        }
    }

    private string _mensaje = "Consultando el detalle del lote...";

    public string Mensaje
    {
        get => _mensaje;
        private set => SetProperty(ref _mensaje, value);
    }

    private bool _estaOcupado;

    public bool EstaOcupado
    {
        get => _estaOcupado;
        private set
        {
            if (SetProperty(ref _estaOcupado, value))
                Notificar(nameof(PuedeAplicar));
        }
    }

    // ! RÚBRICA 6: Propiedad calculada mediante Data Binding
    // ! RÚBRICA 12: Controlar cuándo puede aplicarse un lote
    public bool PuedeAplicar =>
        !EstaOcupado &&
        Lote?.Estado == "VALIDADO" &&
        Lote.Filas.Any(f => f.Resultado == "VALIDO");

    // ! RÚBRICA 6: Comandos
    public ICommand AplicarCommand { get; }

    public DetalleLoteViewModel(
        ServicioLotes servicio,
        ServicioAplicacionLotes aplicacion)
    {
        _servicio = servicio;
        _aplicacion = aplicacion;

        AplicarCommand = new Command(
            async () => await AplicarAsync());
    }

    // ! RÚBRICA 7: Cargar el lote recibido mediante Shell
    public async Task CargarAsync(int loteId)
    {
        if (EstaOcupado)
            return;

        EstaOcupado = true;

        try
        {
            if (loteId <= 0)
                throw new ArgumentException(
                    "El identificador del lote no es válido.");

            await RefrescarDetalleAsync(loteId);

            Mensaje = Lote is null
                ? "El lote solicitado no existe."
                : $"Se consultaron {Filas.Count} registros.";
        }
        catch (Exception ex)
        {
            Mensaje = $"Error: {ex.Message}";
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    // ! RÚBRICA 12: Aplicar productos válidos al catálogo
    // ! RÚBRICA 8: Operación asíncrona sobre SQL Server
    private async Task AplicarAsync()
    {
        if (!PuedeAplicar || Lote is null)
            return;

        int loteId = Lote.Id;

        EstaOcupado = true;

        try
        {
            Mensaje = "Aplicando lote al catálogo...";

            ResultadoAplicacionLote resultado =
                await _aplicacion.AplicarAsync(loteId);

            // Volver a consultar el lote después de aplicarlo
            await RefrescarDetalleAsync(loteId);

            Mensaje =
                $"Lote #{resultado.LoteId} aplicado correctamente. " +
                $"Productos insertados: {resultado.Insertados}. " +
                $"Productos actualizados: {resultado.Actualizados}.";
        }
        catch (Exception ex)
        {
            Mensaje = $"Error al aplicar lote: {ex.Message}";
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    private async Task RefrescarDetalleAsync(int loteId)
    {
        var detalle = await _servicio.ObtenerDetalleAsync(loteId);

        Lote = detalle;
        Filas.Clear();

        if (detalle is not null)
        {
            foreach (var fila in detalle.Filas)
                Filas.Add(fila);
        }

        Notificar(nameof(PuedeAplicar));
    }

    private void Notificar(string propiedad)
    {
        PropertyChanged?.Invoke(
            this, new PropertyChangedEventArgs(propiedad));
    }

    // ! RÚBRICA 6: Notificación de cambios para Data Binding
    private bool SetProperty<T>(
        ref T campo,
        T valor,
        [CallerMemberName] string? propiedad = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor))
            return false;

        campo = valor;
        Notificar(propiedad!);

        return true;
    }
}
