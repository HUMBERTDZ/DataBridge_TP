using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DataBridge.Data.Entities;
using DataBridge_TP.Services;
using Microsoft.Maui.Controls;

namespace DataBridge_TP.ViewModels;

// ! RÚBRICA 6: Implementación de MVVM con INotifyPropertyChanged
public class CategoriasViewModel : INotifyPropertyChanged
{
    private readonly CategoriaService _service;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ! RÚBRICA 6: Colección observable para Data Binding
    public ObservableCollection<Categorias> ListaCategorias { get; } = new();

    private string _nombre = string.Empty;

    public string Nombre
    {
        get => _nombre;
        set => SetProperty(ref _nombre, value);
    }

    private Categorias? _categoriaSeleccionada;

    // ! RÚBRICA 6: Binding bidireccional con CollectionView
    // ! RÚBRICA 12: Selección de una categoría para UPDATE
    public Categorias? CategoriaSeleccionada
    {
        get => _categoriaSeleccionada;
        set
        {
            if (!SetProperty(ref _categoriaSeleccionada, value))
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
        }
    }

    public bool PuedeEliminar => CategoriaSeleccionada is not null;

    // ! RÚBRICA 6: Propiedades calculadas para Data Binding
    public string TextoGuardar =>
        CategoriaSeleccionada is null
            ? "Registrar categoría"
            : "Guardar cambios";

    private string _mensaje = "Listo para consultar categorías.";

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

    // ! RÚBRICA 6: Comandos MVVM vinculados desde XAML
    public ICommand CargarCommand { get; }
    public ICommand GuardarCommand { get; }
    public ICommand NuevoCommand { get; }
    public ICommand EliminarCommand { get; }

    public CategoriasViewModel(CategoriaService service)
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
                $"Categorías registradas: {ListaCategorias.Count}";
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

    // ! RÚBRICA 12: CREATE o UPDATE mediante un solo comando
    private async Task GuardarAsync()
    {
        if (EstaOcupado) return;

        EstaOcupado = true;

        try
        {
            int? id = CategoriaSeleccionada?.Id;

            await _service.GuardarAsync(id, Nombre);

            await RefrescarListadoAsync();

            LimpiarFormulario();

            Mensaje = id.HasValue
                ? "Categoría actualizada correctamente."
                : "Categoría registrada correctamente.";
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
        if (EstaOcupado || CategoriaSeleccionada is null)
            return;

        EstaOcupado = true;

        try
        {
            int id = CategoriaSeleccionada.Id;

            await _service.EliminarAsync(id);

            await RefrescarListadoAsync();

            LimpiarFormulario();

            Mensaje = "Categoría eliminada correctamente.";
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
        var categorias = await _service.ObtenerTodasAsync();

        ListaCategorias.Clear();

        foreach (var categoria in categorias)
            ListaCategorias.Add(categoria);
    }

    // ! RÚBRICA 12: Preparar formulario para CREATE
    public void LimpiarFormulario()
    {
        CategoriaSeleccionada = null;
        Nombre = string.Empty;
    }

    // ! RÚBRICA 6: Notificación de cambios mediante Data Binding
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