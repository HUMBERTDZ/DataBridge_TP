using System;
using System.Collections.Generic;

namespace DataBridge.Data.Entities;

public partial class DetalleImportacion
{
    public int Id { get; set; }

    public int NumeroFila { get; set; }

    public string DatosOriginales { get; set; } = null!;

    public string Resultado { get; set; } = null!;

    public string? MensajeError { get; set; }

    public int? ProductoId { get; set; }

    public int LoteId { get; set; }

    public virtual LoteImportacion Lote { get; set; } = null!;

    public virtual Productos? Producto { get; set; }
}
