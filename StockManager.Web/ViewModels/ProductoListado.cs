using Microsoft.AspNetCore.Mvc.Rendering;

namespace StockManager.Web.ViewModels;

public class ProductoListado
{
    public string? Busqueda { get; init; }
    public int? CategoriaId { get; init; }
    public IReadOnlyList<SelectListItem> Categorias { get; init; } = [];
    public bool SoloStockBajo { get; init; }
    public bool TieneFiltros => SoloStockBajo || !string.IsNullOrEmpty(Busqueda) || CategoriaId.HasValue;
    public IReadOnlyList<ProductoFila> Productos { get; init; } = [];
}

public class ProductoFila
{
    public int Id { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public decimal Precio { get; init; }
    public int Cantidad { get; init; }
    public int StockMinimo { get; init; }
    public bool StockBajo { get; init; }
}
