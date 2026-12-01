using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Validaciones;

public sealed class ReglaLongitudes : ReglaValidacionBase
{
    public ReglaLongitudes()
        : base("Longitudes permitidas")
    {
    }

    public override string? Evaluar(RegistroImportacion registro)
    {
        if (registro.Nombre.Trim().Length > 150)
            return "El nombre supera 150 caracteres";

        if (registro.Sku.Trim().Length > 40)
            return "El SKU supera 40 caracteres";

        if (registro.Categoria.Trim().Length > 80)
            return "La categoría supera 80 caracteres";

        return null;
    }
}