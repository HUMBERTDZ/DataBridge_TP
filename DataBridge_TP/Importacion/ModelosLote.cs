using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion;

// ! RÚBRICA 9: Información reportada mediante IProgress<T>
public sealed record AvanceLote(double Proporcion, string Etapa);

// Resultado de procesar y guardar un lote
public sealed record ResultadoLote(int Id, IReadOnlyList<ResultadoFilaRevision> Filas);

// ! RÚBRICA 12: Modelo para presentar resultados de un JOIN
public sealed class LoteResumen
{
    public int Id { get; set; }
    public string Archivo { get; set; } = string.Empty;
    public string Formato { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string Proveedor { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
}


// ! RÚBRICA 11: Modelo de lectura de un lote SQL Server
// ! RÚBRICA 12: Información obtenida mediante JOIN
public sealed class DetalleLoteDatos
{
    public int Id { get; init; }
    public string Archivo { get; init; } = string.Empty;
    public string Formato { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public string Proveedor { get; init; } = string.Empty;
    public DateTime FechaInicio { get; init; }
    public DateTime? FechaFin { get; init; }
    public List<FilaDetalleLote> Filas { get; init; } = new();
}

// Modelo de presentación de cada registro del lote
public sealed class FilaDetalleLote
{
    public int NumeroFila { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public string Precio { get; init; } = string.Empty;
    public string Stock { get; init; } = string.Empty;
    public string Resultado { get; init; } = string.Empty;
    public string Mensaje { get; init; } = string.Empty;
    public int? ProductoId { get; init; }
}
