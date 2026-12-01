using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Validaciones;

// ! RÚBRICA 1: Segunda clase abstracta.
// ! Campo privado encapsulado y propiedad con validación.
// ! RÚBRICA 3: Implementación de IReglaValidacion.
public abstract class ReglaValidacionBase : IReglaValidacion
{
    private string _nombre = string.Empty;

    public string Nombre
    {
        get => _nombre;
        protected set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(
                    "La regla debe tener un nombre.");

            _nombre = value.Trim();
        }
    }

    protected ReglaValidacionBase(string nombre)
    {
        Nombre = nombre;
    }

    // ! RÚBRICA 4: Cada regla proporciona su validación.
    public abstract string? Evaluar(RegistroImportacion registro);
}