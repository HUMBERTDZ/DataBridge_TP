namespace DataBridge_TP.Models;

// ! RÚBRICA 12 (PARCIAL): Modelo de resultado de una consulta JOIN.
public class ProductoListado
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public int ProveedorId { get; set; }
    public int CategoriaId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public string CategoriaNombre { get; set; } = string.Empty;
}