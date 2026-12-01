using System.Xml;
using System.Xml.Linq;
using DataBridge_TP.Importacion.contrato;

namespace DataBridge_TP.Importacion.Importadores;

// ! RÚBRICA 2: Tercera clase derivada.
// ! RÚBRICA 4: Sobrescritura para procesar documentos XML.
public sealed class ImportadorXml : ImportadorArchivoBase
{
    public ImportadorXml() : base(".xml")
    {
    }

    public override async Task<IReadOnlyList<RegistroImportacion>> LeerAsync(Stream origen,
        CancellationToken cancelacion)
    {
        var configuracion = new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var lector = XmlReader.Create(origen, configuracion);

        var documento = await XDocument.LoadAsync(lector, LoadOptions.None, cancelacion);

        var raiz = documento.Root;

        if (raiz is null || !string.Equals(raiz.Name.LocalName, "Productos", StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException("El XML debe tener una raíz <Productos>.");
        }

        var registros = new List<RegistroImportacion>();

        foreach (var elemento in raiz.Elements())
        {
            cancelacion.ThrowIfCancellationRequested();

            if (!string.Equals(elemento.Name.LocalName, "Producto", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Solo se admiten elementos <Producto>.");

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

    private static string Campo(XElement elemento, string nombre)
    {
        return elemento.Elements()
            .FirstOrDefault(e => string.Equals(
                e.Name.LocalName,
                nombre,
                StringComparison.OrdinalIgnoreCase))
            ?.Value ?? string.Empty;
    }
}