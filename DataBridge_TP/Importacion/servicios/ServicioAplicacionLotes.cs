using System.Data;
using System.Globalization;
using System.Text.Json;
using DataBridge.Data.Entities;
using DataBridge.Data.Persistence;
using DataBridge_TP.Importacion.contrato;
using DataBridge_TP.Services;
using Microsoft.EntityFrameworkCore;

namespace DataBridge_TP.Importacion.Servicios;

// Resultado que se mostrará después de aplicar un lote
public sealed record ResultadoAplicacionLote(
    int LoteId,
    int Insertados,
    int Actualizados);

/// <summary>
/// Incorpora los registros válidos al catálogo. Inserta productos nuevos, actualiza los existentes, relaciona cada detalle con su producto y cambia el lote a APLICADO mediante una transacción.
/// </summary>
public sealed class ServicioAplicacionLotes
{
    private readonly IDbContextFactory<DataBridgeContext> _factory;

    public ServicioAplicacionLotes(
        IDbContextFactory<DataBridgeContext> factory)
    {
        _factory = factory;
    }

    // Modelo auxiliar para consultar categorías
    private sealed class CategoriaClave
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    // Información validada que se utilizará en el catálogo
    private sealed record FilaPreparada(
        DetalleImportacion Detalle,
        string Nombre,
        string Sku,
        decimal Precio,
        int Stock,
        int CategoriaId);

    // ! RÚBRICA 11: Transacción SQL Server con EF Core
    // ! RÚBRICA 12: INSERT y UPDATE de productos
    public async Task<ResultadoAplicacionLote> AplicarAsync(int loteId, CancellationToken cancelacion = default)
    {
        if (loteId <= 0)
            throw new ArgumentException(
                "El identificador del lote no es válido.");

        await using var db = await _factory.CreateDbContextAsync();

        // ! RÚBRICA 11: Transacción que protege toda la operación
        // Serializable evita que los datos consultados cambien de manera incompatible durante la transacción
        await using var transaccion =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancelacion);

        // ! RÚBRICA 11: Consultar el estado actual dentro de la transacción, no confiar solo en la interfaz
        var lote = await db.Set<LoteImportacion>()
            .SingleOrDefaultAsync(l => l.Id == loteId, cancelacion);

        if (lote is null)
            throw new InvalidOperationException(
                "El lote solicitado no existe.");

        if (lote.Estado == "APLICADO")
            throw new InvalidOperationException(
                "Este lote ya fue aplicado al catálogo.");

        if (lote.Estado != "VALIDADO")
            throw new InvalidOperationException(
                "Solo se pueden aplicar lotes con estado VALIDADO.");

        // Obtener todos los detalles para identificar los registros válidos del lote
        var detalles = await db.Set<DetalleImportacion>()
            .Where(d => d.LoteId == loteId)
            .OrderBy(d => d.NumeroFila)
            .ToListAsync(cancelacion);

        var validos = detalles
            .Where(d => d.Resultado == "VALIDO")
            .ToList();

        if (validos.Count == 0)
            throw new InvalidOperationException(
                "El lote no contiene registros válidos para aplicar.");

        // ! RÚBRICA 5: Primer uso de la clase y método genéricos
        // T = Categorias, TResult = CategoriaClave.
        var categorias =
            await new RepositorioConsulta<Categorias>(db)
                .ConsultarAsync<CategoriaClave>(
                    c => true,
                    c => new CategoriaClave
                    {
                        Id = c.Id,
                        Nombre = c.Nombre
                    },
                    seguimiento: false,
                    cancelacion: cancelacion);

        var categoriasPorNombre =
            new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var categoria in categorias)
        {
            if (!categoriasPorNombre.TryAdd(
                    categoria.Nombre.Trim(), categoria.Id))
            {
                throw new InvalidOperationException(
                    "Existen categorías con nombres ambiguos " +
                    "al comparar sin distinguir mayúsculas.");
            }
        }

        // ! RÚBRICA 5: Segundo uso de la clase y método genéricos
        // T = Productos, TResult = Productos.
        // Activamos seguimiento porque vamos a modificar entidades.
        var productos =
            await new RepositorioConsulta<Productos>(db)
                .ConsultarAsync<Productos>(
                    p => p.ProveedorId == lote.ProveedorId,
                    p => p,
                    seguimiento: true,
                    cancelacion: cancelacion);

        var productosPorSku =
            new Dictionary<string, Productos>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var producto in productos)
        {
            if (!productosPorSku.TryAdd(
                    producto.Sku.Trim(), producto))
            {
                throw new InvalidOperationException(
                    "Existen SKU ambiguos para este proveedor.");
            }
        }

        // Preparar y comprobar todas las filas antes de
        // comenzar a insertar o actualizar productos.
        var filasPreparadas = new List<FilaPreparada>();
        var skuDelLote = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var detalle in validos)
        {
            cancelacion.ThrowIfCancellationRequested();

            RegistroImportacion registro;

            try
            {
                registro = JsonSerializer.Deserialize<RegistroImportacion>(
                               detalle.DatosOriginales)
                           ?? throw new JsonException("Registro nulo.");
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    $"La fila {detalle.NumeroFila} contiene " +
                    "datos originales inválidos.", ex);
            }

            string nombre = registro.Nombre.Trim();
            string sku = registro.Sku.Trim();
            string categoriaNombre = registro.Categoria.Trim();

            if (nombre.Length is < 1 or > 150 ||
                sku.Length is < 1 or > 40)
            {
                throw new InvalidOperationException(
                    $"La fila {detalle.NumeroFila} tiene " +
                    "nombre o SKU inválido.");
            }

            if (!categoriasPorNombre.TryGetValue(
                    categoriaNombre, out int categoriaId))
            {
                throw new InvalidOperationException(
                    $"La categoría '{categoriaNombre}' de la " +
                    $"fila {detalle.NumeroFila} no existe.");
            }

            if (!skuDelLote.Add(sku))
            {
                throw new InvalidOperationException(
                    $"El SKU '{sku}' aparece más de una vez " +
                    "entre los registros válidos del lote.");
            }

            const NumberStyles estiloPrecio =
                NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint;

            bool precioCorrecto = decimal.TryParse(
                registro.Precio.Trim(),
                estiloPrecio,
                CultureInfo.InvariantCulture,
                out decimal precio);

            if (!precioCorrecto ||
                precio < 0 ||
                precio > 9999999999.99m ||
                decimal.Round(precio, 2) != precio)
            {
                throw new InvalidOperationException(
                    $"Precio inválido en la fila {detalle.NumeroFila}.");
            }

            bool stockCorrecto = int.TryParse(
                registro.Stock.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int stock);

            if (!stockCorrecto || stock < 0)
            {
                throw new InvalidOperationException(
                    $"Stock inválido en la fila {detalle.NumeroFila}.");
            }

            filasPreparadas.Add(new FilaPreparada(
                detalle,
                nombre,
                sku,
                precio,
                stock,
                categoriaId));
        }

        int insertados = 0;
        int actualizados = 0;

        // Relacionaremos cada detalle con su producto.
        var relaciones = new List<(DetalleImportacion Detalle,
            Productos Producto)>();

        foreach (var fila in filasPreparadas)
        {
            cancelacion.ThrowIfCancellationRequested();

            if (productosPorSku.TryGetValue(
                    fila.Sku, out var productoExistente))
            {
                // ! RÚBRICA 12: UPDATE de un producto existente.
                productoExistente.Nombre = fila.Nombre;
                productoExistente.Precio = fila.Precio;
                productoExistente.Stock = fila.Stock;
                productoExistente.CategoriaId = fila.CategoriaId;

                relaciones.Add((fila.Detalle, productoExistente));

                actualizados++;
            }
            else
            {
                // ! RÚBRICA 12: INSERT de un producto nuevo.
                var nuevoProducto = new Productos
                {
                    Nombre = fila.Nombre,
                    Sku = fila.Sku,
                    Precio = fila.Precio,
                    Stock = fila.Stock,
                    ProveedorId = lote.ProveedorId,
                    CategoriaId = fila.CategoriaId
                };

                db.Set<Productos>().Add(nuevoProducto);

                productosPorSku.Add(fila.Sku, nuevoProducto);

                relaciones.Add((fila.Detalle, nuevoProducto));

                insertados++;
            }
        }

        // Primer SaveChanges:
        // Guardar los productos para obtener los ID generados.
        // Los cambios todavía NO se confirman definitivamente.
        await db.SaveChangesAsync(cancelacion);

        // ! RÚBRICA 11: Mantener las relaciones entre
        // DETALLE_IMPORTACION y PRODUCTOS.
        foreach (var relacion in relaciones)
        {
            relacion.Detalle.ProductoId = relacion.Producto.Id;
        }

        // ! RÚBRICA 11: Estado final del lote.
        lote.Estado = "APLICADO";

        // No modificamos FechaFin: ya representa el momento
        // en que terminó la validación del archivo.

        await db.SaveChangesAsync(cancelacion);

        // ! RÚBRICA 11: Confirmación atómica de la operación.
        await transaccion.CommitAsync(cancelacion);

        return new ResultadoAplicacionLote(
            loteId, insertados, actualizados);
    }
}