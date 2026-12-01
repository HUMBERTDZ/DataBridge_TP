using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Importadores;

/// <summary>
/// ! RÚBRICA 1: Primera clase abstracta
/// ! RÚBRICA 3: Interfaz implementada - Implementación del contrato IImportadorArchivo
/// </summary>
public abstract class ImportadorArchivoBase : IImportadorArchivo
{
    // ! con campo privado
    private string _extension = string.Empty;

    // ! y propiedad con validación en el setter
    public string Extension
    {
        get => _extension;
        protected set
        {
            if (string.IsNullOrWhiteSpace(value) || !value.StartsWith('.'))
            {
                throw new ArgumentException("La extensión debe comenzar con un punto.");
            }

            _extension = value.ToLowerInvariant();
        }
    }

    protected ImportadorArchivoBase(string extension)
    {
        Extension = extension;
    }

    // ! RÚBRICA 4: Método virtual heredable
    public virtual bool Admite(string extension)
    {
        return string.Equals(Extension, extension, StringComparison.OrdinalIgnoreCase);
    }

    // ! RÚBRICA 4: Método abstracto que cada formato implementará con su propio comportamiento
    public abstract Task<IReadOnlyList<RegistroImportacion>> LeerAsync(Stream origen, CancellationToken cancelacion);
}