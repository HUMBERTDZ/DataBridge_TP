namespace DataBridge_TP.Importacion.contrato;

/// <summary>
/// Resultado de revisar un registro importado.
/// </summary>
public sealed class ResultadoFilaRevision
{
    public required RegistroImportacion Registro { get; init; }
    public required string Detalle { get; init; }
    public bool EsValido => Detalle == "Sin errores";
    public string Estado => EsValido ? "VÁLIDO" : "RECHAZADO";

    public int NumeroFila => Registro.NumeroFila;
    public string Nombre => Registro.Nombre;
    public string Sku => Registro.Sku;
    public string Precio => Registro.Precio;
    public string Stock => Registro.Stock;
    public string Categoria => Registro.Categoria;
}