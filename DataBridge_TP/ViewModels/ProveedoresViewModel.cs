using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DataBridge.Data.Entities;
using DataBridge_TP.Services;

namespace DataBridge_TP.ViewModels;

// ! RÚBRICA 6: Implementación de MVVM con INotifyPropertyChanged
public class ProveedoresViewModel : INotifyPropertyChanged
{
    private readonly ProveedorService _service;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ! RÚBRICA 6: Colección observable para Data Binding
    public ObservableCollection<Proveedores> ListaProveedores { get; } = new();

    private string _nombre = string.Empty;

    public string Nombre
    {
        get => _nombre;
        set => SetProperty(ref _nombre, value);
    }

    private bool _activo;

    public bool Activo
    {
        get => _activo;
        set => SetProperty(ref _activo, value);
    }

    private Proveedores? _proveedorSeleccionado;

    // ! RÚBRICA 6: Binding bidireccional con CollectionView
    // ! RÚBRICA 12: Selección de una categoría para UPDATE
    public Proveedores? ProveedorSeleccionado
    {
        get => _proveedorSeleccionado;
        set
        {
            if (!SetProperty(ref _proveedorSeleccionado, value))
                return;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(PuedeEliminar)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(TextoGuardar)));

            if (value is null)
                return;

            Nombre = value.Nombre;
            Activo = value.Activo;
        }
    }

    public bool PuedeEliminar => ProveedorSeleccionado is not null;

    // ! RÚBRICA 6: Propiedades calculadas para Data Binding
    public string TextoGuardar =>
        ProveedorSeleccionado is null
            ? "Registrar proveedor"
            : "Guardar cambios";

    private string _mensaje = "Listo para consultar proveedores.";

    public string Mensaje
    {
        get => _mensaje;
        set => SetProperty(ref _mensaje, value);
    }

    private bool _estaOcupado;

    public bool EstaOcupado
    {
        get => _estaOcupado;
        set => SetProperty(ref _estaOcupado, value);
    }

    // ! RÚBRICA 6: Comandos enlazados desde XAML
    public ICommand CargarCommand { get; }
    public ICommand GuardarCommand { get; }
    public ICommand NuevoCommand { get; }
    public ICommand EliminarCommand { get; }

    public ProveedoresViewModel(ProveedorService service)
    {
        _service = service;

        CargarCommand = new Command(async () => await CargarAsync());

        GuardarCommand = new Command(async () => await GuardarAsync());

        NuevoCommand = new Command(LimpiarFormulario);

        EliminarCommand = new Command(async () => await EliminarAsync());
    }

    // ! RÚBRICA 12: READ
    public async Task CargarAsync()
    {
        if (EstaOcupado) return;

        EstaOcupado = true;

        try
        {
            await RefrescarListadoAsync();

            Mensaje =
                $"Proveedores registrados: {ListaProveedores.Count}";
        }
        catch (Exception ex)
        {
            Mensaje = $"Error: {ex.GetBaseException().Message}";
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    // ! RÚBRICA 12: CREATE o UPDATE mediante un solo comando
    private async Task GuardarAsync()
    {
        if (EstaOcupado) return;

        EstaOcupado = true;

        try
        {
            int? id = ProveedorSeleccionado?.Id;

            await _service.GuardarAsync(
                id,
                Nombre,
                Activo);

            await RefrescarListadoAsync();

            LimpiarFormulario();

            Mensaje = id.HasValue
                ? "Proveedor actualizado correctamente."
                : "Proveedor registrado correctamente.";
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

    // ! RÚBRICA 12: DELETE
    private async Task EliminarAsync()
    {
        if (EstaOcupado || ProveedorSeleccionado is null)
            return;

        EstaOcupado = true;

        try
        {
            int id = ProveedorSeleccionado.Id;

            await _service.EliminarAsync(id);

            await RefrescarListadoAsync();

            LimpiarFormulario();

            Mensaje = "Proveedor eliminado correctamente.";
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

    // ! RÚBRICA 6: Sincronización del listado con ObservableCollection
    private async Task RefrescarListadoAsync()
    {
        var proveedores = await _service.ObtenerTodosAsync();

        ListaProveedores.Clear();

        foreach (var proveedor in proveedores)
            ListaProveedores.Add(proveedor);
    }

    // ! RÚBRICA 12: Preparar formulario para CREATE
    public void LimpiarFormulario()
    {
        ProveedorSeleccionado = null;
        Nombre = string.Empty;
        Activo = false;
    }

    // ! RÚBRICA 6: Notificar cambios mediante INotifyPropertyChanged
    private bool SetProperty<T>(
        ref T campo,
        T valor,
        [CallerMemberName] string? propiedad = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor))
            return false;

        campo = valor;

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propiedad));

        return true;
    }
}