using System.Text;
using DataBridge_TP.Importacion.contrato;
using Microsoft.VisualBasic.FileIO;

namespace DataBridge_TP.Importacion.Importadores;

/// <summary>
/// RÚBRICA 2: Primera clase derivada de ImportadorArchivoBase.
/// RÚBRICA 4: Polimorfismo mediante override.
/// </summary>
public sealed class ImportadorCsv : ImportadorArchivoBase
{
    public ImportadorCsv() : base(".csv")
    {
    }

    public override Task<IReadOnlyList<RegistroImportacion>> LeerAsync(Stream origen, CancellationToken cancelacion)
    {
        using var lector = new TextFieldParser(origen, Encoding.UTF8, true)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true
        };

        lector.SetDelimiters(",");

        string[] encabezados = lector.ReadFields() ?? throw new FormatException("El archivo CSV no contiene encabezados.");

        var columnas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < encabezados.Length; i++)
        {
            string nombre = encabezados[i].Trim();

            if (!columnas.TryAdd(nombre, i)) throw new FormatException($"Encabezado duplicado: {nombre}");
        }

        foreach (string requerido in new[] { "Nombre", "Sku", "Precio", "Stock", "Categoria" })
        {
            if (!columnas.ContainsKey(requerido)) throw new FormatException($"Falta la columna obligatoria: {requerido}");
        }

        var registros = new List<RegistroImportacion>();

        while (!lector.EndOfData)
        {
            cancelacion.ThrowIfCancellationRequested();

            string[] valores = lector.ReadFields() ?? Array.Empty<string>();

            int numeroFila = registros.Count + 1;

            if (valores.Length != encabezados.Length)
                throw new FormatException($"El registro {numeroFila} tiene " + "un número incorrecto de columnas.");

            string Campo(string nombre) => valores[columnas[nombre]];

            registros.Add(new RegistroImportacion
            {
                NumeroFila = numeroFila,
                Nombre = Campo("Nombre"),
                Sku = Campo("Sku"),
                Precio = Campo("Precio"),
                Stock = Campo("Stock"),
                Categoria = Campo("Categoria")
            });
        }

        return Task.FromResult<IReadOnlyList<RegistroImportacion>>(registros);
    }
}