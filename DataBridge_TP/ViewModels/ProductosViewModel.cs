using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DataBridge.Data.Entities;
using DataBridge_TP.Models;
using DataBridge_TP.Services;
using Microsoft.Maui.Controls;

namespace DataBridge_TP.ViewModels;

// ! RÚBRICA 6: Implementación de MVVM con INotifyPropertyChanged
public class ProductosViewModel : INotifyPropertyChanged
{
    private readonly ProductoService _productos;
    private readonly ProveedorService _proveedores;
    private readonly CategoriaService _categorias;

    public event PropertyChangedEventHandler? PropertyChanged;

    // ! RÚBRICA 6: Colección observable para Data Binding
    public ObservableCollection<ProductoListado> ListaProductos { get; } = new();
    public ObservableCollection<Proveedores> ListaProveedores { get; } = new();
    public ObservableCollection<Categorias> ListaCategorias { get; } = new();

    private string _nombre = string.Empty;

    public string Nombre
    {
        get => _nombre;
        set => SetProperty(ref _nombre, value);
    }

    private string _sku = string.Empty;

    public string Sku
    {
        get => _sku;
        set => SetProperty(ref _sku, value);
    }

    private string _precioTexto = string.Empty;

    public string PrecioTexto
    {
        get => _precioTexto;
        set => SetProperty(ref _precioTexto, value);
    }

    private string _stockTexto = string.Empty;

    public string StockTexto
    {
        get => _stockTexto;
        set => SetProperty(ref _stockTexto, value);
    }

    private Proveedores? _proveedorSeleccionado;

    public Proveedores? ProveedorSeleccionado
    {
        get => _proveedorSeleccionado;
        set => SetProperty(ref _proveedorSeleccionado, value);
    }

    private Categorias? _categoriaSeleccionada;

    public Categorias? CategoriaSeleccionada
    {
        get => _categoriaSeleccionada;
        set => SetProperty(ref _categoriaSeleccionada, value);
    }

    private ProductoListado? _productoSeleccionado;

    // ! RÚBRICA 6: Binding bidireccional con CollectionView
    // ! RÚBRICA 12: Selección de una categoría para UPDATE
    public ProductoListado? ProductoSeleccionado
    {
        get => _productoSeleccionado;
        set
        {
            if (!SetProperty(ref _productoSeleccionado, value))
                return;

            PropertyChanged?.Invoke(
                this, new PropertyChangedEventArgs(nameof(PuedeEliminar)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(TextoGuardar)));

            if (value is null)
                return;


            // ! RÚBRICA 12: Recuperar datos para UPDATE
            Nombre = value.Nombre;
            Sku = value.Sku;
            PrecioTexto = value.Precio.ToString(
                "0.00", CultureInfo.CurrentCulture);
            StockTexto = value.Stock.ToString();

            ProveedorSeleccionado = ListaProveedores
                .FirstOrDefault(p => p.Id == value.ProveedorId);

            CategoriaSeleccionada = ListaCategorias
                .FirstOrDefault(c => c.Id == value.CategoriaId);
        }
    }

    public bool PuedeEliminar => ProductoSeleccionado is not null;

    // ! RÚBRICA 6: Propiedad calculada para Data Binding
    public string TextoGuardar =>
        ProductoSeleccionado is null
            ? "Registrar producto"
            : "Guardar cambios";


    private string _mensaje = "Listo para consultar productos.";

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

    public ProductosViewModel(
        ProductoService productos,
        ProveedorService proveedores,
        CategoriaService categorias)
    {
        _productos = productos;
        _proveedores = proveedores;
        _categorias = categorias;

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
            var proveedores = await _proveedores.ObtenerTodosAsync();
            var categorias = await _categorias.ObtenerTodasAsync();

            ListaProveedores.Clear();
            foreach (var p in proveedores)
                ListaProveedores.Add(p);

            ListaCategorias.Clear();
            foreach (var c in categorias)
                ListaCategorias.Add(c);

            await RefrescarProductosAsync();

            Mensaje = $"Productos registrados: {ListaProductos.Count}";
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

        if (ProveedorSeleccionado is null || CategoriaSeleccionada is null)
        {
            Mensaje = "Selecciona proveedor y categoría.";
            return;
        }

        if (!decimal.TryParse(
                PrecioTexto,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out decimal precio))
        {
            Mensaje = "Introduce un precio válido.";
            return;
        }

        if (!int.TryParse(StockTexto, out int stock))
        {
            Mensaje = "Introduce un stock válido.";
            return;
        }

        EstaOcupado = true;

        try
        {
            int? id = ProductoSeleccionado?.Id;

            await _productos.GuardarAsync(
                id,
                Nombre,
                Sku,
                precio,
                stock,
                ProveedorSeleccionado.Id,
                CategoriaSeleccionada.Id);

            await RefrescarProductosAsync();

            LimpiarFormulario();

            Mensaje = id.HasValue
                ? "Producto actualizado correctamente."
                : "Producto registrado correctamente.";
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

    // ! RÚBRICA 12: DELETE
    private async Task EliminarAsync()
    {
        if (EstaOcupado || ProductoSeleccionado is null)
            return;

        EstaOcupado = true;

        try
        {
            await _productos.EliminarAsync(ProductoSeleccionado.Id);

            await RefrescarProductosAsync();

            LimpiarFormulario();

            Mensaje = "Producto eliminado correctamente.";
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

    // ! RÚBRICA 6: Sincronización del listado con ObservableCollection
    private async Task RefrescarProductosAsync()
    {
        var productos = await _productos.ObtenerTodosAsync();

        ListaProductos.Clear();

        foreach (var producto in productos)
            ListaProductos.Add(producto);
    }

    // ! RÚBRICA 12: Preparar formulario para CREATE
    public void LimpiarFormulario()
    {
        ProductoSeleccionado = null;
        Nombre = string.Empty;
        Sku = string.Empty;
        PrecioTexto = string.Empty;
        StockTexto = string.Empty;
        ProveedorSeleccionado = null;
        CategoriaSeleccionada = null;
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

        PropertyChanged?.Invoke(
            this, new PropertyChangedEventArgs(propiedad));

        return true;
    }
}