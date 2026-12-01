namespace DataBridge_TP.Importacion.contrato;

/// <summary>
/// RÚBRICA 3: Primera interfaz: define el contrato que deben cumplir todos los importadores
/// </summary>
public interface IImportadorArchivo
{
    string Extension { get; }

    Task<IReadOnlyList<RegistroImportacion>> LeerAsync(Stream origen, CancellationToken cancelacion);
}