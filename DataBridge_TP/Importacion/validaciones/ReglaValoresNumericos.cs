using System.Globalization;
using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Validaciones;

public sealed class ReglaValoresNumericos : ReglaValidacionBase
{
    public ReglaValoresNumericos()
        : base("Valores numéricos") { }

    public override string? Evaluar(RegistroImportacion registro)
    {
        const NumberStyles estiloPrecio =
            NumberStyles.AllowLeadingSign |
            NumberStyles.AllowDecimalPoint;

        bool precioValido = decimal.TryParse(
            registro.Precio.Trim(),
            estiloPrecio,
            CultureInfo.InvariantCulture,
            out decimal precio);

        if (!precioValido)
            return "El precio no es un número decimal válido";

        if (precio < 0 || precio > 9999999999.99m)
            return "El precio está fuera del rango permitido";

        if (decimal.Round(precio, 2) != precio)
            return "El precio admite máximo dos decimales";

        bool stockValido = int.TryParse(
            registro.Stock.Trim(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out int stock);

        if (!stockValido)
            return "El stock debe ser un número entero";

        if (stock < 0)
            return "El stock no puede ser negativo";

        return null;
    }
}