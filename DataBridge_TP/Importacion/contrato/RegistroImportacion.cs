namespace DataBridge_TP.Importacion.contrato;

/// <summary>
/// Representa los valores extraídos de un archivo externo (se tienen como texto para poder detectar datos incorrectos).
/// </summary>
public sealed class RegistroImportacion
{
    public int NumeroFila { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public string Precio { get; init; } = string.Empty;
    public string Stock { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
}