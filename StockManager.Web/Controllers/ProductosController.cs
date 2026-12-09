using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockManager.Web.Data;
using StockManager.Web.Models;
using StockManager.Web.ViewModels;

namespace StockManager.Web.Controllers;

public class ProductosController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(new ProductoListado
    {
        Productos = await db.Productos.AsNoTracking()
            .OrderBy(p => p.Nombre).ThenBy(p => p.Codigo)
            .Select(p => new ProductoFila
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Categoria = p.Categoria.Nombre,
                Precio = p.Precio,
                Cantidad = p.Cantidad,
                StockMinimo = p.StockMinimo
            })
            .ToListAsync()
    });

    [HttpGet]
    public async Task<IActionResult> Crear() => await MostrarFormularioAsync(new ProductoFormulario());

    [HttpPost]
    public async Task<IActionResult> Crear(ProductoFormulario formulario)
    {
        if (!ModelState.IsValid)
            return await MostrarFormularioAsync(formulario);

        var categoriaId = formulario.CategoriaId!.Value;
        if (!await db.Categorias.AnyAsync(c => c.Id == categoriaId))
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Selecciona una categoría existente.");
            return await MostrarFormularioAsync(formulario);
        }

        var producto = new Producto
        {
            Codigo = formulario.Codigo.Trim(),
            Nombre = formulario.Nombre.Trim(),
            Descripcion = formulario.Descripcion?.Trim(),
            CategoriaId = categoriaId,
            Precio = decimal.Parse(formulario.Precio.Replace(',', '.'), CultureInfo.InvariantCulture),
            Cantidad = formulario.Cantidad!.Value,
            StockMinimo = formulario.StockMinimo!.Value
        };

        db.Productos.Add(producto);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(formulario.Codigo), "Ya existe un producto con ese código.");
            return await MostrarFormularioAsync(formulario);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Selecciona una categoría existente.");
            return await MostrarFormularioAsync(formulario);
        }

        TempData["Exito"] = "Producto registrado correctamente.";
        return RedirectToAction(nameof(Crear));
    }

    private async Task<IActionResult> MostrarFormularioAsync(ProductoFormulario formulario)
    {
        formulario.Categorias = await db.Categorias.AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()))
            .ToListAsync();
        return View(nameof(Crear), formulario);
    }
}
