using System;
using System.Collections.Generic;

namespace DataBridge.Data.Entities;

public partial class Categorias
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<Productos> Productos { get; set; } = new List<Productos>();
}
