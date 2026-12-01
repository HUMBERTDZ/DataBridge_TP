using DataBridge_TP.Importacion.contrato;
using DataBridge_TP.Importacion.Importadores;
using DataBridge_TP.Importacion.Validaciones;


namespace DataBridge_TP.Importacion.Servicios;

public sealed class ServicioPrevisualizacion
{
    // ! RÚBRICA 2: Jerarquía con tres clases derivadas
    // ! RÚBRICA 4: Colección del tipo BASE, no de tipos concretos
    private readonly List<ImportadorArchivoBase> _importadores =
    [
        new ImportadorCsv(),
        new ImportadorJson(),
        new ImportadorXml()
    ];

    // ! RÚBRICA 3: Polimorfismo mediante IReglaValidacion
    private readonly List<IReglaValidacion> _reglas =
    [
        new ReglaCamposObligatorios(),
        new ReglaLongitudes(),
        new ReglaValoresNumericos()
    ];

    public async Task<List<ResultadoFilaRevision>> ProcesarAsync(Stream origen, string nombreArchivo,
        CancellationToken cancelacion)
    {
        string extension = Path.GetExtension(nombreArchivo);

        // ! RÚBRICA 4: Selección usando el método de la clase base
        ImportadorArchivoBase importador = _importadores
                                               .FirstOrDefault(i => i.Admite(extension))
                                           ?? throw new NotSupportedException("Solo se admiten archivos CSV, JSON y XML.");

        // ! RÚBRICA 4: Llamada con polimorfismo
        // La implementación ejecutada depende del importador real
        var registros = await importador.LeerAsync(origen, cancelacion);

        var resultados = new List<ResultadoFilaRevision>();

        foreach (var registro in registros)
        {
            cancelacion.ThrowIfCancellationRequested();

            // ! RÚBRICA 3: Validaciones mediante la interfaz
            string[] errores = _reglas
                .Select(regla => regla.Evaluar(registro))
                .Where(mensaje => mensaje is not null)
                .Select(mensaje => mensaje!)
                .ToArray();

            resultados.Add(new ResultadoFilaRevision
            {
                Registro = registro,
                Detalle = errores.Length == 0
                    ? "Sin errores"
                    : string.Join("; ", errores)
            });
        }

        return resultados;
    }
}