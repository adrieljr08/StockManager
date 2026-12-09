using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StockManager.Web.Data;
using StockManager.Web.Models;
using StockManager.Web.ViewModels;

namespace StockManager.Web.Controllers;

public class CategoriasController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync());

    [HttpGet]
    public IActionResult Crear() => View(new CategoriaFormulario());

    [HttpPost]
    public async Task<IActionResult> Crear(CategoriaFormulario formulario)
    {
        if (!ModelState.IsValid)
            return View(formulario);

        var categoria = new Categoria();
        db.Categorias.Add(categoria);
        if (!await GuardarAsync(categoria, formulario))
            return View(formulario);

        TempData["Exito"] = "Categoría registrada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var categoria = await db.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound();

        ViewData["CategoriaId"] = id;
        return View(new CategoriaFormulario { Nombre = categoria.Nombre, Descripcion = categoria.Descripcion });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, CategoriaFormulario formulario)
    {
        var categoria = await db.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound();

        ViewData["CategoriaId"] = id;
        if (!ModelState.IsValid || !await GuardarAsync(categoria, formulario))
            return View(formulario);

        TempData["Exito"] = "Categoría actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var categoria = await db.Categorias.FindAsync(id);
        if (categoria is null)
            return NotFound();

        ViewData["TieneProductos"] = await TieneProductosAsync(id);
        return View(categoria);
    }

    [HttpPost, ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminacion(int id)
    {
        var categoria = await db.Categorias.FindAsync(id);
        if (categoria is null)
        {
            TempData["Error"] = "La categoría ya no está disponible.";
            return RedirectToAction(nameof(Index));
        }

        if (await TieneProductosAsync(id))
        {
            TempData["Error"] = "No se puede eliminar una categoría con productos asociados.";
            return RedirectToAction(nameof(Index));
        }

        db.Categorias.Remove(categoria);
        try
        {
            await db.SaveChangesAsync();
            TempData["Exito"] = "Categoría eliminada correctamente.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "La categoría ya no está disponible.";
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            TempData["Error"] = "No se puede eliminar una categoría con productos asociados.";
        }

        return RedirectToAction(nameof(Index));
    }

    private Task<bool> TieneProductosAsync(int id) => db.Productos.AnyAsync(p => p.CategoriaId == id);

    private async Task<bool> GuardarAsync(Categoria categoria, CategoriaFormulario formulario)
    {
        categoria.Nombre = formulario.Nombre.Trim();
        categoria.Descripcion = formulario.Descripcion?.Trim();
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "La categoría ya no está disponible.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(formulario.Nombre), "Ya existe una categoría con ese nombre.");
        }

        return false;
    }
}
