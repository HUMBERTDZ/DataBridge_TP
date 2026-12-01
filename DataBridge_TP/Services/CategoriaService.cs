using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Services;

public class CategoriaService
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;

    public CategoriaService(IDbContextFactory<DataBridgeContext> factory)
    {
        _factory = factory;
    }

    // ! RÚBRICA 12: READ
    public async Task<List<Categorias>> ObtenerTodasAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();

        return await db.Set<Categorias>()
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .ToListAsync();
    }

    // ! RÚBRICA 12: CREATE y UPDATE si hay identificador
    public async Task GuardarAsync(int? id, string? nombre)
    {
        string nombreLimpio = (nombre ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(nombreLimpio))
            throw new ArgumentException(
                "El nombre de la categoría es obligatorio.");

        if (nombreLimpio.Length > 80)
            throw new ArgumentException(
                "El nombre no puede superar 80 caracteres.");

        await using var db = await _factory.CreateDbContextAsync();

        int idActual = id ?? 0;

        bool duplicado = await db.Set<Categorias>()
            .AnyAsync(c =>
                c.Nombre == nombreLimpio &&
                c.Id != idActual);

        if (duplicado)
            throw new InvalidOperationException(
                "Ya existe una categoría con ese nombre.");

        Categorias categoria;

        if (id.HasValue)
        {
            // ! RÚBRICA 12: UPDATE
            categoria = await db.Set<Categorias>()
                            .FindAsync(id.Value)
                        ?? throw new InvalidOperationException(
                            "La categoría ya no existe.");
        }
        else
        {
            // ! RÚBRICA 12: CREATE
            categoria = new Categorias();

            db.Set<Categorias>().Add(categoria);
        }

        categoria.Nombre = nombreLimpio;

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
                "Ya existe una categoría con ese nombre.", ex);
        }
    }

    // ! RÚBRICA 12: DELETE
    public async Task EliminarAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();

        var categoria = await db.Set<Categorias>()
            .FindAsync(id);

        if (categoria is null)
            throw new InvalidOperationException(
                "La categoría ya no existe.");

        db.Set<Categorias>().Remove(categoria);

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
                "No es posible eliminar esta categoría porque " +
                "está relacionada con uno o más productos. " +
                "Debes modificar esas relaciones antes de eliminarla.",
                ex);
        }
    }
}