using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Services;

public class ProveedorService
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;

    public ProveedorService(
        IDbContextFactory<DataBridgeContext> factory)
    {
        _factory = factory;
    }

    // ! RÚBRICA 12: READ
    public async Task<List<Proveedores>> ObtenerTodosAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();

        return await db.Set<Proveedores>()
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .ToListAsync();
    }

    // ! RÚBRICA 12: CREATE y UPDATE si hay identificador
    public async Task GuardarAsync(int? id, string? nombre, bool activo)
    {
        string nombreLimpio = (nombre ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(nombreLimpio))
            throw new ArgumentException(
                "El nombre del proveedor es obligatorio.");

        if (nombreLimpio.Length > 100)
            throw new ArgumentException(
                "El nombre no puede superar 100 caracteres.");

        await using var db = await _factory.CreateDbContextAsync();

        int idActual = id ?? 0;

        bool duplicado = await db.Set<Proveedores>()
            .AnyAsync(p =>
                p.Nombre == nombreLimpio &&
                p.Id != idActual);

        if (duplicado)
            throw new InvalidOperationException(
                "Ya existe un proveedor con ese nombre.");

        Proveedores proveedor;

        if (id.HasValue)
        {
            // ! RÚBRICA 12: UPDATE
            proveedor = await db.Set<Proveedores>()
                            .FindAsync(id.Value)
                        ?? throw new InvalidOperationException(
                            "El proveedor ya no existe.");
        }
        else
        {
            // ! RÚBRICA 12: CREATE
            proveedor = new Proveedores();

            db.Set<Proveedores>().Add(proveedor);
        }

        proveedor.Nombre = nombreLimpio;
        proveedor.Activo = activo;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.GetBaseException() is SqlException
                  {
                      Number: 2601 or 2627
                  })
        {
            throw new InvalidOperationException(
                "Ya existe un proveedor con ese nombre.", ex);
        }
    }

    // ! RÚBRICA 12: DELETE
    public async Task EliminarAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var proveedor = await db.Set<Proveedores>()
            .FindAsync(id);

        if (proveedor is null)
            throw new InvalidOperationException(
                "El proveedor ya no existe.");

        db.Set<Proveedores>().Remove(proveedor);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.GetBaseException() is SqlException
                  {
                      Number: 547
                  })
        {
            throw new InvalidOperationException(
                "No es posible eliminar este proveedor porque " +
                "está relacionado con otros registros, como " +
                "productos o lotes de importación.", ex);
        }
    }
}