using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StockManager.Web.ViewModels;

public class ProductoFormulario
{
    [Display(Name = "Código")]
    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(40, ErrorMessage = "El código admite hasta 40 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre admite hasta 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Display(Name = "Descripción")]
    [StringLength(500, ErrorMessage = "La descripción admite hasta 500 caracteres.")]
    public string? Descripcion { get; set; }

    [Display(Name = "Categoría")]
    [Required(ErrorMessage = "Selecciona una categoría.")]
    public int? CategoriaId { get; set; }

    // El formulario acepta coma o punto decimal y evita el redondeo al guardar.
    [Required(ErrorMessage = "El precio es obligatorio.")]
    [RegularExpression(@"(?=[0-9.,]*[1-9])[0-9]{1,16}(?:[.,][0-9]{1,2})?",
        ErrorMessage = "Introduce un precio mayor que cero con hasta dos decimales.")]
    public string Precio { get; set; } = string.Empty;

    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(0, int.MaxValue, ErrorMessage = "La cantidad debe ser un entero no negativo.")]
    [RegularExpression(@"[0-9]+", ErrorMessage = "La cantidad debe ser un entero no negativo.")]
    public int? Cantidad { get; set; }

    [Display(Name = "Stock mínimo")]
    [Required(ErrorMessage = "El stock mínimo es obligatorio.")]
    [Range(0, int.MaxValue, ErrorMessage = "El stock mínimo debe ser un entero no negativo.")]
    [RegularExpression(@"[0-9]+", ErrorMessage = "El stock mínimo debe ser un entero no negativo.")]
    public int? StockMinimo { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> Categorias { get; set; } = [];
}
