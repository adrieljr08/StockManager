using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockManager.Web.Data;
using StockManager.Web.Models;
using StockManager.Web.Models;
using StockManager.Web.ViewModels;

namespace StockManager.Web.Controllers;

public class ProductosController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? busqueda, int? categoriaId, bool soloStockBajo)
    {
        busqueda = busqueda?.Trim();
        var consulta = db.Productos.AsNoTracking();

        if (!string.IsNullOrEmpty(busqueda))
        {
            consulta = consulta.Where(p =>
                EF.Functions.Collate(p.Nombre, "Modern_Spanish_CI_AS").Contains(busqueda) ||
                p.Codigo.Contains(busqueda));
        }

        if (categoriaId.HasValue)
            consulta = consulta.Where(p => p.CategoriaId == categoriaId.Value);

        var filas = consulta.Select(p => new ProductoFila
        {
            Id = p.Id,
            Codigo = p.Codigo,
            Nombre = p.Nombre,
            Categoria = p.Categoria.Nombre,
            Precio = p.Precio,
            Cantidad = p.Cantidad,
            StockMinimo = p.StockMinimo,
            StockBajo = p.Cantidad <= p.StockMinimo
        });

        if (soloStockBajo)
            filas = filas.Where(p => p.StockBajo);

        return View(new ProductoListado
        {
            Busqueda = busqueda,
            CategoriaId = categoriaId,
            SoloStockBajo = soloStockBajo,
            Categorias = await ObtenerCategoriasAsync(),
            Productos = await filas.OrderBy(p => p.Nombre).ThenBy(p => p.Codigo).ToListAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Crear() => await MostrarFormularioAsync(new ProductoFormulario());

    [HttpPost]
    public async Task<IActionResult> Crear(ProductoFormulario formulario)
    {
        var producto = new Producto();
        db.Productos.Add(producto);
        if (!await GuardarAsync(producto, formulario))
            return await MostrarFormularioAsync(formulario);

        TempData["Exito"] = "Producto registrado correctamente.";
        return RedirectToAction(nameof(Crear));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto is null)
            return NotFound();

        ViewData["ProductoId"] = id;
        return await MostrarFormularioAsync(new ProductoFormulario
        {
            Codigo = producto.Codigo,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            CategoriaId = producto.CategoriaId,
            Precio = producto.Precio.ToString("0.00", CultureInfo.CurrentCulture),
            Cantidad = producto.Cantidad,
            StockMinimo = producto.StockMinimo
        });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, ProductoFormulario formulario)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto is null)
            return NotFound();

        ViewData["ProductoId"] = id;
        if (!await GuardarAsync(producto, formulario))
            return await MostrarFormularioAsync(formulario);

        TempData["Exito"] = "Producto actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var producto = await db.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);
        return producto is null ? NotFound() : View(producto);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto is null)
        {
            TempData["Error"] = "El producto ya no está disponible.";
            return RedirectToAction(nameof(Index));
        }

        db.Productos.Remove(producto);
        try
        {
            await db.SaveChangesAsync();
            TempData["Exito"] = "Producto eliminado correctamente.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "El producto ya no está disponible.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> GuardarAsync(Producto producto, ProductoFormulario formulario)
    {
        if (!ModelState.IsValid)
            return false;

        var categoriaId = formulario.CategoriaId!.Value;
        if (!await db.Categorias.AnyAsync(c => c.Id == categoriaId))
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Selecciona una categoría existente.");
            return false;
        }

        producto.Codigo = formulario.Codigo.Trim();
        producto.Nombre = formulario.Nombre.Trim();
        producto.Descripcion = formulario.Descripcion?.Trim();
        producto.CategoriaId = categoriaId;
        producto.Precio = decimal.Parse(formulario.Precio.Replace(',', '.'), CultureInfo.InvariantCulture);
        producto.Cantidad = formulario.Cantidad!.Value;
        producto.StockMinimo = formulario.StockMinimo!.Value;

        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "El producto ya no está disponible.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(formulario.Codigo), "Ya existe un producto con ese código.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Selecciona una categoría existente.");
        }

        return false;
    }

    private async Task<IActionResult> MostrarFormularioAsync(ProductoFormulario formulario)
    {
        formulario.Categorias = await ObtenerCategoriasAsync();
        return View(formulario);
    }

    private Task<List<SelectListItem>> ObtenerCategoriasAsync() =>
        db.Categorias.AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()))
            .ToListAsync();
}
