using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Validaciones;

public sealed class ReglaCamposObligatorios : ReglaValidacionBase
{
    public ReglaCamposObligatorios()
        : base("Campos obligatorios") { }

    public override string? Evaluar(RegistroImportacion registro)
    {
        if (string.IsNullOrWhiteSpace(registro.Nombre))
            return "El nombre es obligatorio";

        if (string.IsNullOrWhiteSpace(registro.Sku))
            return "El SKU es obligatorio";

        if (string.IsNullOrWhiteSpace(registro.Precio))
            return "El precio es obligatorio";

        if (string.IsNullOrWhiteSpace(registro.Stock))
            return "El stock es obligatorio";

        if (string.IsNullOrWhiteSpace(registro.Categoria))
            return "La categoría es obligatoria";

        return null;
    }
}