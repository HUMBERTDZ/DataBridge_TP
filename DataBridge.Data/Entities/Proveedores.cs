using System;
using System.Collections.Generic;

namespace DataBridge.Data.Entities;

public partial class Proveedores
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public bool Activo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<LoteImportacion> LoteImportacion { get; set; } = new List<LoteImportacion>();

    public virtual ICollection<Productos> Productos { get; set; } = new List<Productos>();
}
