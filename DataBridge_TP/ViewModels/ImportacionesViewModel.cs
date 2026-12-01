
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DataBridge.Data.Entities;
using DataBridge_TP.Importacion;
using DataBridge_TP.Importacion.contrato;
using DataBridge_TP.Importacion.Servicios;
using DataBridge_TP.Services;

namespace DataBridge_TP.ViewModels;

// ! RÚBRICA 6: Implementación de MVVM con INotifyPropertyChanged
public sealed class ImportacionesViewModel : INotifyPropertyChanged
{
    private readonly ServicioLotes _lotes;
    private readonly ProveedorService _proveedores;

    private FileResult? _archivoSeleccionado;
    private CancellationTokenSource? _cancelacion;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ! RÚBRICA 6: Colecciones observables para Data Binding
    public ObservableCollection<Proveedores> ListaProveedores { get; } = new();

    public ObservableCollection<ResultadoFilaRevision> Resultados { get; } = new();

    public ObservableCollection<LoteResumen> Historial { get; } = new();

    private Proveedores? _proveedorSeleccionado;

    public Proveedores? ProveedorSeleccionado
    {
        get => _proveedorSeleccionado;
        set
        {
            if (SetProperty(ref _proveedorSeleccionado, value))
                Notificar(nameof(PuedeProcesar));
        }
    }

    private string _nombreArchivo = "Ningún archivo seleccionado";

    public string NombreArchivo
    {
        get => _nombreArchivo;
        private set => SetProperty(ref _nombreArchivo, value);
    }

    private string _mensaje = "Selecciona un proveedor activo y un archivo.";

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
            if (!SetProperty(ref _estaOcupado, value))
                return;

            Notificar(nameof(PuedeProcesar));
            Notificar(nameof(PuedeCancelar));
            Notificar(nameof(PuedeSeleccionar));
        }
    }

    private double _progreso;

    // ! RÚBRICA 9: Valor enlazado a ProgressBar
    public double Progreso
    {
        get => _progreso;
        private set => SetProperty(ref _progreso, value);
    }

    public bool PuedeProcesar =>
        !EstaOcupado &&
        _archivoSeleccionado is not null &&
        ProveedorSeleccionado is not null;

    public bool PuedeCancelar => EstaOcupado && _cancelacion is not null;

    public bool PuedeSeleccionar => !EstaOcupado;

    // ! RÚBRICA 6: Comandos MVVM
    public ICommand SeleccionarArchivoCommand { get; }
    public ICommand ProcesarCommand { get; }
    public ICommand CancelarCommand { get; }

    public ImportacionesViewModel(
        ServicioLotes lotes,
        ProveedorService proveedores)
    {
        _lotes = lotes;
        _proveedores = proveedores;

        SeleccionarArchivoCommand = new Command(async () => await SeleccionarArchivoAsync());

        ProcesarCommand = new Command(async () => await ProcesarAsync());

        CancelarCommand = new Command(Cancelar);
    }

    // ! RÚBRICA 11: Consultar proveedores e historial SQL.
    public async Task CargarAsync()
    {
        if (EstaOcupado)
            return;

        EstaOcupado = true;

        try
        {
            var proveedores = await _proveedores.ObtenerTodosAsync();

            ListaProveedores.Clear();

            // Solo los proveedores activos pueden importar.
            foreach (var proveedor in proveedores.Where(p => p.Activo))
                ListaProveedores.Add(proveedor);

            ProveedorSeleccionado = null;

            await RefrescarHistorialAsync();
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

    private async Task SeleccionarArchivoAsync()
    {
        if (EstaOcupado)
            return;

        try
        {
            var archivo = await FilePicker.Default.PickAsync(
                new PickOptions
                {
                    PickerTitle = "Seleccionar catálogo CSV, JSON o XML"
                });

            if (archivo is null)
                return;

            string extension = Path.GetExtension(archivo.FileName)
                .ToLowerInvariant();

            if (extension is not (".csv" or ".json" or ".xml"))
            {
                Mensaje = "Selecciona un archivo CSV, JSON o XML.";
                return;
            }

            _archivoSeleccionado = archivo;
            NombreArchivo = archivo.FileName;

            Resultados.Clear();
            Progreso = 0;

            Mensaje = "Archivo seleccionado. Listo para validar.";

            Notificar(nameof(PuedeProcesar));
        }
        catch (Exception ex)
        {
            Mensaje = $"Error al seleccionar archivo: {ex.Message}";
        }
    }

    // ! RÚBRICA 8: Operación asíncrona de larga duración
    // ! RÚBRICA 9: IProgress<T> y CancellationTokenSource
    private async Task ProcesarAsync()
    {
        if (!PuedeProcesar || _archivoSeleccionado is null || ProveedorSeleccionado is null)
            return;

        _cancelacion = new CancellationTokenSource();

        EstaOcupado = true;
        Progreso = 0;
        Resultados.Clear();

        try
        {
            int proveedorId = ProveedorSeleccionado.Id;
            var archivo = _archivoSeleccionado;

            // ! RÚBRICA 9: Recibir información de progreso
            // ! RÚBRICA 10: Cambios visuales en el hilo principal
            IProgress<AvanceLote> progreso =
                new Progress<AvanceLote>(avance =>
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (!EstaOcupado)
                            return;

                        Progreso = avance.Proporcion;
                        Mensaje = avance.Etapa;
                    });
                });

            await using var stream = await archivo.OpenReadAsync();

            var resultado = await _lotes.ProcesarYGuardarAsync(
                stream,
                archivo.FileName,
                proveedorId,
                progreso,
                _cancelacion.Token);

            // ! RÚBRICA 6: Reflejar resultados en CollectionView
            foreach (var fila in resultado.Filas.Take(100))
                Resultados.Add(fila);

            int validos = resultado.Filas.Count(f => f.EsValido);
            int rechazados = resultado.Filas.Count - validos;

            Progreso = 1;

            Mensaje =
                $"Lote #{resultado.Id} validado y registrado. " +
                $"Válidos: {validos}. " +
                $"Rechazados: {rechazados}. " +
                $"Mostrando {Resultados.Count} filas.";

            await RefrescarHistorialAsync();
        }
        catch (OperationCanceledException)
        {
            Mensaje =
                "Procesamiento cancelado. " +
                "Si el lote ya se había creado, quedó registrado " +
                "con estado CANCELADO.";

            await RefrescarHistorialSeguroAsync();
        }
        catch (Exception ex)
        {
            Mensaje = $"Error: {ex.Message}";

            await RefrescarHistorialSeguroAsync();
        }
        finally
        {
            _cancelacion?.Dispose();
            _cancelacion = null;

            EstaOcupado = false;
        }
    }

    // ! RÚBRICA 9: Cancelación solicitada desde MAUI
    private void Cancelar()
    {
        if (_cancelacion is null)
            return;

        _cancelacion.Cancel();

        Mensaje = "Solicitando cancelación...";
    }

    // ! RÚBRICA 12: Mostrar el resultado de la segunda consulta JOIN
    private async Task RefrescarHistorialAsync()
    {
        var lotes = await _lotes.ObtenerHistorialAsync();

        Historial.Clear();

        foreach (var lote in lotes)
            Historial.Add(lote);
    }

    private async Task RefrescarHistorialSeguroAsync()
    {
        try
        {
            await RefrescarHistorialAsync();
        }
        catch
        {
            // Conservamos el mensaje principal de la operación.
        }
    }

    private void Notificar(string propiedad)
    {
        PropertyChanged?.Invoke(
            this, new PropertyChangedEventArgs(propiedad));
    }

    // ! RÚBRICA 6: INotifyPropertyChanged para Data Binding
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
