using System;
using System.Collections.Generic;

namespace DataBridge.Data.Entities;

public partial class Productos
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string Sku { get; set; } = null!;

    public decimal Precio { get; set; }

    public int Stock { get; set; }

    public DateTime FechaRegistro { get; set; }

    public int ProveedorId { get; set; }

    public int CategoriaId { get; set; }

    public virtual Categorias Categoria { get; set; } = null!;

    public virtual ICollection<DetalleImportacion> DetalleImportacion { get; set; } = new List<DetalleImportacion>();

    public virtual Proveedores Proveedor { get; set; } = null!;
}
