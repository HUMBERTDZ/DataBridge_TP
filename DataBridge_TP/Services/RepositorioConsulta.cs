using System.Linq.Expressions;
using DataBridge.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Services;

// ! RÚBRICA 5: Clase genérica con restricción where T : class
// Permite consultar distintas entidades del DbContext
public class RepositorioConsulta<T> where T : class
{
    private readonly DataBridgeContext _context;

    public RepositorioConsulta(DataBridgeContext context)
    {
        _context = context;
    }

    // ! RÚBRICA 5: Método genérico con TResult.
    // Permite proyectar una entidad a diferentes tipos.
    public async Task<List<TResult>> ConsultarAsync<TResult>(
        Expression<Func<T, bool>> filtro,
        Expression<Func<T, TResult>> proyeccion,
        bool seguimiento = false,
        CancellationToken cancelacion = default)
    {
        IQueryable<T> consulta = _context.Set<T>()
            .Where(filtro);

        if (!seguimiento)
            consulta = consulta.AsNoTracking();

        return await consulta
            .Select(proyeccion)
            .ToListAsync(cancelacion);
    }
}