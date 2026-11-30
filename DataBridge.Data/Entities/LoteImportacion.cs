using System;
using System.Collections.Generic;

namespace DataBridge.Data.Entities;

public partial class LoteImportacion
{
    public int Id { get; set; }

    public string Archivo { get; set; } = null!;

    public string Formato { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public DateTime FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    public int ProveedorId { get; set; }

    public virtual ICollection<DetalleImportacion> DetalleImportacion { get; set; } = new List<DetalleImportacion>();

    public virtual Proveedores Proveedor { get; set; } = null!;
}
