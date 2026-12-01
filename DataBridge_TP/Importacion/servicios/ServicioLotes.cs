using System.Text.Json;
using DataBridge_TP.Importacion.contrato;
using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Importacion.Servicios;

/// <summary>
/// Coordina el procesamiento de una importación: crea el lote, comprueba categorías y SKU, valida filas en paralelo, reporta progreso y guarda resultados en SQL Server.
/// También consulta el historial y el detalle de los lotes.
/// </summary>
public sealed class ServicioLotes
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;
    private readonly ServicioPrevisualizacion _previsualizacion;

    public ServicioLotes(IDbContextFactory<DataBridgeContext> factory, ServicioPrevisualizacion previsualizacion)
    {
        _factory = factory;
        _previsualizacion = previsualizacion;
    }

    // ! RÚBRICA 11: Persistencia directa de lotes en SQL Server
    // ! RÚBRICA 8: Procesamiento asíncrono
    // ! RÚBRICA 9: Progreso y cancelación
    public async Task<ResultadoLote> ProcesarYGuardarAsync(Stream origen, string nombreArchivo, int proveedorId,
        IProgress<AvanceLote>? progreso, CancellationToken cancelacion)
    {
        string formato = Path.GetExtension(nombreArchivo)
            .TrimStart('.').ToUpperInvariant();

        if (formato is not ("CSV" or "JSON" or "XML"))
            throw new NotSupportedException("Solo se admiten archivos CSV, JSON y XML.");

        string archivo = Path.GetFileName(nombreArchivo);

        if (archivo.Length > 260)
            throw new ArgumentException("El nombre del archivo supera 260 caracteres.");

        cancelacion.ThrowIfCancellationRequested();

        int loteId;

        // ! RÚBRICA 11: Crear el lote antes del procesamiento
        await using (var db = await _factory.CreateDbContextAsync())
        {
            bool proveedorValido = await db.Set<Proveedores>()
                .AnyAsync(
                    p => p.Id == proveedorId && p.Activo,
                    cancelacion);

            if (!proveedorValido)
                throw new InvalidOperationException("Selecciona un proveedor activo.");

            var lote = new LoteImportacion
            {
                Archivo = archivo,
                Formato = formato,
                Estado = "PROCESANDO",
                ProveedorId = proveedorId,
                FechaInicio = DateTime.Now
            };

            db.Set<LoteImportacion>().Add(lote);

            await db.SaveChangesAsync();

            loteId = lote.Id;
        }

        try
        {
            cancelacion.ThrowIfCancellationRequested();

            progreso?.Report(new AvanceLote(0.05, "Leyendo y validando archivo..."));

            // ! RÚBRICA 8: Lectura y validación inicial. fuera del hilo de la interfaz
            var filas = await Task.Run(
                () => _previsualizacion.ProcesarAsync(
                    origen, archivo, cancelacion),
                cancelacion);

            if (filas.Count == 0)
                throw new InvalidOperationException(
                    "El archivo no contiene productos.");

            // Consultas SQL antes del procesamiento paralelo. noo se  comparte el DbContext entre trabajadores
            List<string> nombresCategorias;
            Dictionary<string, int> productosExistentes;

            await using (var db = await _factory.CreateDbContextAsync())
            {
                nombresCategorias = await db.Set<Categorias>()
                    .AsNoTracking()
                    .Select(c => c.Nombre)
                    .ToListAsync(cancelacion);

                var productos = await db.Set<Productos>()
                    .AsNoTracking()
                    .Where(p => p.ProveedorId == proveedorId)
                    .Select(p => new { p.Id, p.Sku })
                    .ToListAsync(cancelacion);

                productosExistentes = productos.ToDictionary(
                    p => p.Sku.Trim(),
                    p => p.Id,
                    StringComparer.OrdinalIgnoreCase);
            }

            var categorias = new HashSet<string>(
                nombresCategorias.Select(n => n.Trim()),
                StringComparer.OrdinalIgnoreCase);

            // Identificar repeticiones dentro del archivo. se conserva la primera aparición de cada SKU
            var filasDuplicadas = filas
                .Where(f => !string.IsNullOrWhiteSpace(f.Sku))
                .GroupBy(
                    f => f.Sku.Trim(),
                    StringComparer.OrdinalIgnoreCase)
                .SelectMany(g => g.Skip(1)
                    .Select(f => f.NumeroFila))
                .ToHashSet();

            var resultados = new ResultadoFilaRevision[filas.Count];

            // ! RÚBRICA 10: Contador compartido entre
            // ! trabajadores que validan filas en paralelo
            int procesadas = 0;

            var opciones = new ParallelOptions
            {
                CancellationToken = cancelacion,
                MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 2, 4)
            };

            // ! RÚBRICA 8: Procesamiento concurrente de filas
            await Parallel.ForEachAsync(Enumerable.Range(0, filas.Count), opciones, (indice, token) =>
            {
                token.ThrowIfCancellationRequested();

                var fila = filas[indice];

                var errores = new List<string>();

                if (!fila.EsValido)
                    errores.Add(fila.Detalle);

                if (!string.IsNullOrWhiteSpace(fila.Categoria) &&
                    !categorias.Contains(fila.Categoria.Trim()))
                {
                    errores.Add("La categoría no existe en SQL Server");
                }

                if (filasDuplicadas.Contains(fila.NumeroFila))
                {
                    errores.Add("SKU repetido dentro del archivo");
                }

                resultados[indice] = new ResultadoFilaRevision
                {
                    Registro = fila.Registro,
                    Detalle = errores.Count == 0
                        ? "Sin errores"
                        : string.Join("; ", errores)
                };

                // ! RÚBRICA 10: Incremento atómico.
                int totalProcesadas = Interlocked.Increment(ref procesadas);

                // ! RÚBRICA 9: Progreso real según las
                // ! filas que terminan su validación
                progreso?.Report(new AvanceLote(
                    0.15 + 0.70 *
                    totalProcesadas / filas.Count,
                    $"Validando: {totalProcesadas}/{filas.Count}"));

                return ValueTask.CompletedTask;
            });

            cancelacion.ThrowIfCancellationRequested();

            progreso?.Report(new AvanceLote(
                0.90, "Guardando detalles en SQL Server..."));

            // ! RÚBRICA 11: Guardado de resultados en DETALLE_IMPORTACION
            // ! No se ejecutan escrituras concurrentes
            // ! sobre el mismo DbContext
            await using (var db = await _factory.CreateDbContextAsync())
            {
                var lote = await db.Set<LoteImportacion>()
                    .SingleAsync(l => l.Id == loteId, cancelacion);

                foreach (var fila in resultados)
                {
                    cancelacion.ThrowIfCancellationRequested();

                    int? productoId = null;

                    if (fila.EsValido &&
                        productosExistentes.TryGetValue(
                            fila.Sku.Trim(), out int existente))
                    {
                        productoId = existente;
                    }

                    string? mensaje = fila.EsValido
                        ? null
                        : fila.Detalle;

                    if (mensaje?.Length > 1000)
                        mensaje = mensaje[..1000];

                    db.Set<DetalleImportacion>().Add(
                        new DetalleImportacion
                        {
                            LoteId = loteId,
                            NumeroFila = fila.NumeroFila,
                            DatosOriginales = JsonSerializer.Serialize(
                                fila.Registro),
                            Resultado = fila.EsValido
                                ? "VALIDO"
                                : "RECHAZADO",
                            MensajeError = mensaje,
                            ProductoId = productoId
                        });
                }

                lote.Estado = "VALIDADO";
                lote.FechaFin = DateTime.Now;

                cancelacion.ThrowIfCancellationRequested();

                // EF Core guarda los cambios de esta llamada
                // en una transacción, si el proveedor lo admite
                await db.SaveChangesAsync(cancelacion);
            }

            progreso?.Report(new AvanceLote(
                1.0, "Validación guardada correctamente."));

            return new ResultadoLote(loteId, resultados);
        }
        catch (OperationCanceledException)
            when (cancelacion.IsCancellationRequested)
        {
            // ! RÚBRICA 9: Registrar la cancelación.
            await ActualizarEstadoAsync(loteId, "CANCELADO");
            throw;
        }
        catch
        {
            await ActualizarEstadoAsync(loteId, "FALLIDO");
            throw;
        }
    }

    private async Task ActualizarEstadoAsync(
        int loteId, string estado)
    {
        // Se utiliza otro contexto y no se pasa el token
        // cancelado: necesitamos registrar el estado final
        await using var db = await _factory.CreateDbContextAsync();

        var lote = await db.Set<LoteImportacion>()
            .SingleAsync(l => l.Id == loteId);

        lote.Estado = estado;
        lote.FechaFin = DateTime.Now;

        await db.SaveChangesAsync();
    }

    // ! RÚBRICA 12: Segunda consulta JOIN
    // ! Relaciona LOTE_IMPORTACION y PROVEEDORES
    public async Task<List<LoteResumen>> ObtenerHistorialAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();

        return await (
                from lote in db.Set<LoteImportacion>().AsNoTracking()
                join proveedor in db.Set<Proveedores>().AsNoTracking()
                    on lote.ProveedorId equals proveedor.Id
                orderby lote.Id descending
                select new LoteResumen
                {
                    Id = lote.Id,
                    Archivo = lote.Archivo,
                    Formato = lote.Formato,
                    Estado = lote.Estado,
                    FechaInicio = lote.FechaInicio,
                    Proveedor = proveedor.Nombre
                })
            .Take(50)
            .ToListAsync();
    }


    // ! RÚBRICA 11: Consulta
    // ! RÚBRICA 12: JOIN entre lotes y proveedores
    // ! RÚBRICA 7: Obtener el detalle del lote recibido mediante un parámetro de navegación.
    public async Task<DetalleLoteDatos?> ObtenerDetalleAsync(int loteId)
    {
        if (loteId <= 0)
            throw new ArgumentException("El ID del lote no es válido.");

        await using var db = await _factory.CreateDbContextAsync();

        // Primera consulta: información del lote y su proveedor
        var lote = await (
                from l in db.Set<LoteImportacion>().AsNoTracking()
                join p in db.Set<Proveedores>().AsNoTracking()
                    on l.ProveedorId equals p.Id
                where l.Id == loteId
                select new DetalleLoteDatos
                {
                    Id = l.Id,
                    Archivo = l.Archivo,
                    Formato = l.Formato,
                    Estado = l.Estado,
                    Proveedor = p.Nombre,
                    FechaInicio = l.FechaInicio,
                    FechaFin = l.FechaFin
                })
            .SingleOrDefaultAsync();

        if (lote is null)
            return null;

        // Segunda consulta: registros del lote seleccionado
        var detalles = await db.Set<DetalleImportacion>()
            .AsNoTracking()
            .Where(d => d.LoteId == loteId)
            .OrderBy(d => d.NumeroFila)
            .Select(d => new
            {
                d.NumeroFila,
                d.DatosOriginales,
                d.Resultado,
                d.MensajeError,
                d.ProductoId
            })
            .ToListAsync();

        foreach (var detalle in detalles)
        {
            RegistroImportacion? registro = null;

            try
            {
                // Recuperar los datos originales almacenados en JSON
                registro = JsonSerializer.Deserialize<RegistroImportacion>(
                    detalle.DatosOriginales);
            }
            catch (JsonException)
            {
                // Un JSON histórico inválido no debe impedir consultar los demás detalles del lote
            }

            lote.Filas.Add(new FilaDetalleLote
            {
                NumeroFila = detalle.NumeroFila,
                Nombre = registro?.Nombre ?? "Dato no disponible",
                Sku = registro?.Sku ?? string.Empty,
                Categoria = registro?.Categoria ?? string.Empty,
                Precio = registro?.Precio ?? string.Empty,
                Stock = registro?.Stock ?? string.Empty,
                Resultado = detalle.Resultado,
                Mensaje = detalle.MensajeError ?? "Sin errores",
                ProductoId = detalle.ProductoId
            });
        }

        return lote;
    }
}