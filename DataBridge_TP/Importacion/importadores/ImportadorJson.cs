using System.Text.Json;
using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Importadores;

// ! RÚBRICA 2: Segunda clase derivada.
// ! RÚBRICA 4: Sobrescritura para procesar estructuras JSON.
public sealed class ImportadorJson : ImportadorArchivoBase
{
    public ImportadorJson() : base(".json")
    {
    }

    public override async Task<IReadOnlyList<RegistroImportacion>> LeerAsync(Stream origen,
        CancellationToken cancelacion)
    {
        using var documento = await JsonDocument.ParseAsync(origen, cancellationToken: cancelacion);

        if (documento.RootElement.ValueKind != JsonValueKind.Array)
            throw new FormatException("El JSON debe contener un arreglo de productos.");

        var registros = new List<RegistroImportacion>();

        foreach (var elemento in documento.RootElement.EnumerateArray())
        {
            cancelacion.ThrowIfCancellationRequested();

            if (elemento.ValueKind != JsonValueKind.Object)
                throw new FormatException("Cada elemento del JSON debe ser un objeto.");

            registros.Add(new RegistroImportacion
            {
                NumeroFila = registros.Count + 1,
                Nombre = Campo(elemento, "Nombre"),
                Sku = Campo(elemento, "Sku"),
                Precio = Campo(elemento, "Precio"),
                Stock = Campo(elemento, "Stock"),
                Categoria = Campo(elemento, "Categoria")
            });
        }

        return registros;
    }

    private static string Campo(JsonElement elemento, string nombre)
    {
        foreach (var propiedad in elemento.EnumerateObject())
        {
            if (!string.Equals(propiedad.Name, nombre, StringComparison.OrdinalIgnoreCase))
                continue;

            return propiedad.Value.ValueKind switch
            {
                JsonValueKind.String => propiedad.Value.GetString() ?? string.Empty, JsonValueKind.Null => string.Empty,
                _ => propiedad.Value.GetRawText()
            };
        }

        return string.Empty;
    }
}