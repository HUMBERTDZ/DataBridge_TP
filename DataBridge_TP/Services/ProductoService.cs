using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using DataBridge_TP.Models;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Services;

public class ProductoService
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;

    public ProductoService(
        IDbContextFactory<DataBridgeContext> factory)
    {
        _factory = factory;
    }

    // ! RÚBRICA 12: READ y primera consulta con JOIN
    public async Task<List<ProductoListado>> ObtenerTodosAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();

        var consulta =
            from producto in db.Set<Productos>().AsNoTracking()
            join proveedor in db.Set<Proveedores>().AsNoTracking()
                on producto.ProveedorId equals proveedor.Id
            join categoria in db.Set<Categorias>().AsNoTracking()
                on producto.CategoriaId equals categoria.Id
            orderby producto.Nombre
            select new ProductoListado
            {
                Id = producto.Id,
                Nombre = producto.Nombre,
                Sku = producto.Sku,
                Precio = producto.Precio,
                Stock = producto.Stock,
                ProveedorId = producto.ProveedorId,
                CategoriaId = producto.CategoriaId,
                ProveedorNombre = proveedor.Nombre,
                CategoriaNombre = categoria.Nombre
            };

        return await consulta.ToListAsync();
    }

    // ! RÚBRICA 12: CREATE y UPDATE si hay identificador
    public async Task GuardarAsync(int? id, string? nombre, string? sku, decimal precio, int stock, int proveedorId,
        int categoriaId)
    {
        string nombreLimpio = (nombre ?? "").Trim();
        string skuLimpio = (sku ?? "").Trim();

        if (nombreLimpio.Length is < 1 or > 150)
            throw new ArgumentException(
                "El nombre debe tener entre 1 y 150 caracteres.");

        if (skuLimpio.Length is < 1 or > 40)
            throw new ArgumentException(
                "El SKU debe tener entre 1 y 40 caracteres.");

        if (precio < 0 || precio > 9999999999.99m)
            throw new ArgumentException("El precio está fuera de rango.");

        if (decimal.Round(precio, 2) != precio)
            throw new ArgumentException(
                "El precio admite máximo dos decimales.");

        if (stock < 0)
            throw new ArgumentException("El stock no puede ser negativo.");

        await using var db = await _factory.CreateDbContextAsync();

        bool proveedorExiste = await db.Set<Proveedores>()
            .AnyAsync(p => p.Id == proveedorId);

        bool categoriaExiste = await db.Set<Categorias>()
            .AnyAsync(c => c.Id == categoriaId);

        if (!proveedorExiste || !categoriaExiste)
            throw new ArgumentException(
                "Selecciona un proveedor y una categoría válidos.");

        int idActual = id ?? 0;

        bool duplicado = await db.Set<Productos>()
            .AnyAsync(p =>
                p.ProveedorId == proveedorId &&
                p.Sku == skuLimpio &&
                p.Id != idActual);

        if (duplicado)
            throw new InvalidOperationException(
                "Ya existe ese SKU para el proveedor seleccionado.");

        Productos producto;

        if (id.HasValue)
        {
            // ! RÚBRICA 12: UPDATE
            producto = await db.Set<Productos>()
                           .FindAsync(id.Value)
                       ?? throw new InvalidOperationException(
                           "El producto ya no existe.");
        }
        else
        {
            // ! RÚBRICA 12: CREATE
            producto = new Productos();
            db.Set<Productos>().Add(producto);
        }

        producto.Nombre = nombreLimpio;
        producto.Sku = skuLimpio;
        producto.Precio = precio;
        producto.Stock = stock;
        producto.ProveedorId = proveedorId;
        producto.CategoriaId = categoriaId;

        await db.SaveChangesAsync();
    }

    // ! RÚBRICA 12: DELETE
    public async Task EliminarAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var producto = await db.Set<Productos>().FindAsync(id);

        if (producto is null)
            throw new InvalidOperationException(
                "El producto ya no existe.");

        db.Set<Productos>().Remove(producto);

        await db.SaveChangesAsync();
    }
}