namespace DataBridge_TP.Importacion.contrato;

/// <summary>
/// ! RÚBRICA 3: Segunda interfaz: define el contrato de las reglas de validación.
/// </summary>
public interface IReglaValidacion
{
    string Nombre { get; }

    // Devuelve null si la regla se cumple.
    string? Evaluar(RegistroImportacion registro);
}