using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace StockManager.Tests;

public partial class InventarioTests
{
    [Test, Category("Sprint2")]
    public void ConsultarProductos()
    {
        var categoria = Dato("Consulta");
        var codigo = Dato("SKU");
        var nombre = Dato("Producto");
        CrearCategoria(categoria);
        CrearProducto(categoria, codigo, nombre);

        Pulsar(By.Id("nav-inicio"));
        Pulsar(By.Id("nav-productos"));

        Assert.That(DatosProducto(codigo), Is.EqualTo(new[]
        {
            codigo, nombre, categoria, PrecioMostrado(25.50m), "3", "1"
        }));
        Assert.That(Visible(AccionProducto(codigo, "editar")).Displayed, Is.True);
        Assert.That(Visible(AccionProducto(codigo, "eliminar")).Displayed, Is.True);
    }

    [Test, Category("Sprint2")]
    public void EditarProducto()
    {
        var categoriaOriginal = Dato("Original");
        var categoriaNueva = Dato("Actualizada");
        var codigoOriginal = Dato("SKU");
        var codigoNuevo = Dato("NUEVO");
        var nombreOriginal = Dato("Producto");
        var nombreNuevo = Dato("Actualizado");
        CrearCategoria(categoriaOriginal);
        CrearCategoria(categoriaNueva);
        CrearProducto(categoriaOriginal, codigoOriginal, nombreOriginal, "Descripción inicial");

        Pulsar(By.Id("nav-productos"));
        Pulsar(AccionProducto(codigoOriginal, "editar"));
        Assert.Multiple(() =>
        {
            Assert.That(Valor("Codigo"), Is.EqualTo(codigoOriginal));
            Assert.That(Valor("Nombre"), Is.EqualTo(nombreOriginal));
            Assert.That(Valor("Descripcion"), Is.EqualTo("Descripción inicial"));
            Assert.That(CategoriaSeleccionada(), Is.EqualTo(categoriaOriginal));
            Assert.That(Valor("Precio"), Is.EqualTo(PrecioMostrado(25.50m)));
            Assert.That(Valor("Cantidad"), Is.EqualTo("3"));
            Assert.That(Valor("StockMinimo"), Is.EqualTo("1"));
        });

        Escribir("Codigo", codigoNuevo);
        Escribir("Nombre", nombreNuevo);
        Escribir("Descripcion", "Descripción actualizada");
        new SelectElement(Visible(By.Id("CategoriaId"))).SelectByText(categoriaNueva);
        Escribir("Precio", "51,75");
        Escribir("Cantidad", "12");
        Escribir("StockMinimo", "4");
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto actualizado correctamente.");

        Assert.That(driver.FindElements(FilaProducto(codigoOriginal)), Is.Empty);
        Assert.That(DatosProducto(codigoNuevo), Is.EqualTo(new[]
        {
            codigoNuevo, nombreNuevo, categoriaNueva, PrecioMostrado(51.75m), "12", "4"
        }));
        Pulsar(AccionProducto(codigoNuevo, "editar"));
        Assert.That(Valor("Descripcion"), Is.EqualTo("Descripción actualizada"));
    }

    [Test, Category("Sprint2")]
    public void ValidarProductoAlEditar()
    {
        var categoria = Dato("Validacion");
        var codigo = Dato("SKU");
        var codigoOcupado = Dato("SKU");
        var nombre = Dato("Producto");
        CrearCategoria(categoria);
        CrearProducto(categoria, codigo, nombre);
        CrearProducto(categoria, codigoOcupado, Dato("Ocupado"));
        Pulsar(By.Id("nav-productos"));
        Pulsar(AccionProducto(codigo, "editar"));

        Escribir("Precio", "0");
        EnviarFormulario("form-producto", "guardar-producto", omitirValidacionCliente: true);
        Assert.That(ErrorCampo("Precio"), Does.Contain("mayor que cero"));

        Escribir("Precio", "25,50");
        Escribir("Codigo", codigoOcupado.ToUpperInvariant());
        Pulsar(By.Id("guardar-producto"));
        Assert.That(ErrorCampo("Codigo"), Does.Contain("Ya existe un producto"));

        Pulsar(By.Id("cancelar-producto"));
        Assert.That(DatosProducto(codigo), Is.EqualTo(new[]
        {
            codigo, nombre, categoria, PrecioMostrado(25.50m), "3", "1"
        }));
    }

    [Test, Category("Sprint2")]
    public void EliminarProductoTrasConfirmar()
    {
        var categoria = Dato("Eliminar");
        var codigo = Dato("SKU");
        CrearCategoria(categoria);
        CrearProducto(categoria, codigo, Dato("Producto"));
        Pulsar(By.Id("nav-productos"));
        Pulsar(AccionProducto(codigo, "eliminar"));
        Assert.That(Visible(By.Id("form-eliminar-producto")).Displayed, Is.True);

        Pulsar(By.Id("cancelar-eliminacion-producto"));
        Assert.That(Visible(FilaProducto(codigo)).Displayed, Is.True);

        Pulsar(AccionProducto(codigo, "eliminar"));
        Pulsar(By.Id("confirmar-eliminacion-producto"));
        EsperarExito("Producto eliminado correctamente.");
        driver.Navigate().Refresh();
        Visible(By.Id("filtros-productos"));
        Assert.That(driver.FindElements(FilaProducto(codigo)), Is.Empty);
    }

    [TestCase("nombre"), TestCase("codigo"), Category("Sprint2")]
    public void BuscarProductos(string campo)
    {
        var categoria = Dato("Busqueda");
        var codigo = Dato("SKU");
        var nombre = Dato("Articulo");
        var otroCodigo = Dato("SKU");
        CrearCategoria(categoria);
        CrearProducto(categoria, codigo, nombre);
        CrearProducto(categoria, otroCodigo, Dato("Otro"));

        Pulsar(By.Id("nav-productos"));
        var termino = campo == "nombre" ? nombre[..^8] : codigo[..^8];
        Escribir("Busqueda", termino.ToUpperInvariant());
        CambiarFiltros("aplicar-filtros");

        Assert.That(Visible(FilaProducto(codigo)).Displayed, Is.True);
        Assert.That(driver.FindElements(FilaProducto(otroCodigo)), Is.Empty);
    }

    [Test, Category("Sprint2")]
    public void FiltrarPorCategoriaYLimpiar()
    {
        var primera = Dato("Primera");
        var segunda = Dato("Segunda");
        var codigo = Dato("SKU");
        var otroCodigo = Dato("SKU");
        var nombreComun = Dato("Articulo");
        CrearCategoria(primera);
        CrearCategoria(segunda);
        CrearProducto(primera, codigo, nombreComun);
        CrearProducto(segunda, otroCodigo, nombreComun);

        Pulsar(By.Id("nav-productos"));
        Escribir("Busqueda", nombreComun);
        new SelectElement(Visible(By.Id("CategoriaId"))).SelectByText(primera);
        CambiarFiltros("aplicar-filtros");
        Assert.Multiple(() =>
        {
            Assert.That(CategoriaSeleccionada(), Is.EqualTo(primera));
            Assert.That(Visible(FilaProducto(codigo)).Displayed, Is.True);
            Assert.That(driver.FindElements(FilaProducto(otroCodigo)), Is.Empty);
        });

        CambiarFiltros("limpiar-filtros");
        Assert.Multiple(() =>
        {
            Assert.That(Valor("Busqueda"), Is.Empty);
            Assert.That(Valor("CategoriaId"), Is.Empty);
            Assert.That(Visible(FilaProducto(codigo)).Displayed, Is.True);
            Assert.That(Visible(FilaProducto(otroCodigo)).Displayed, Is.True);
        });
    }

    [Test, Category("Sprint2")]
    public void MostrarBusquedaSinCoincidencias()
    {
        Pulsar(By.Id("nav-productos"));
        Escribir("Busqueda", Dato("SinCoincidencias"));
        CambiarFiltros("aplicar-filtros");

        Assert.That(Visible(By.Id("productos-sin-coincidencias")).Text,
            Is.EqualTo("No se encontraron productos con los filtros seleccionados."));
    }

    [Test, Category("Sprint2")]
    public void IdentificarYFiltrarStockBajo()
    {
        var categoria = Dato("Existencias");
        var inferior = Dato("SKU");
        var igual = Dato("SKU");
        var superior = Dato("SKU");
        CrearCategoria(categoria);
        CrearProducto(categoria, inferior, Dato("Inferior"), cantidad: "0", stock: "1");
        CrearProducto(categoria, igual, Dato("Igual"), cantidad: "1", stock: "1");
        CrearProducto(categoria, superior, Dato("Superior"), cantidad: "2", stock: "1");
        Pulsar(By.Id("nav-productos"));

        Assert.Multiple(() =>
        {
            Assert.That(IndicadoresStockBajo(inferior).Single().Text, Is.EqualTo("Stock bajo"));
            Assert.That(IndicadoresStockBajo(igual).Single().Text, Is.EqualTo("Stock bajo"));
            Assert.That(IndicadoresStockBajo(superior), Is.Empty);
        });

        new SelectElement(Visible(By.Id("CategoriaId"))).SelectByText(categoria);
        Pulsar(By.Id("SoloStockBajo"));
        CambiarFiltros("aplicar-filtros");
        Assert.Multiple(() =>
        {
            Assert.That(Visible(By.Id("SoloStockBajo")).Selected, Is.True);
            Assert.That(driver.FindElements(By.CssSelector("#tabla-productos tbody tr")), Has.Count.EqualTo(2));
            Assert.That(Visible(FilaProducto(inferior)).Displayed, Is.True);
            Assert.That(Visible(FilaProducto(igual)).Displayed, Is.True);
            Assert.That(driver.FindElements(FilaProducto(superior)), Is.Empty);
        });

        CambiarFiltros("limpiar-filtros");
        Assert.That(Visible(By.Id("SoloStockBajo")).Selected, Is.False);
        Assert.That(Visible(FilaProducto(superior)).Displayed, Is.True);
    }

    [Test, Category("Sprint2")]
    public void ActualizarAlertaTrasEditarCantidad()
    {
        var categoria = Dato("Alerta");
        var codigo = Dato("SKU");
        CrearCategoria(categoria);
        CrearProducto(categoria, codigo, Dato("Producto"), cantidad: "2", stock: "1");
        Pulsar(By.Id("nav-productos"));
        Assert.That(IndicadoresStockBajo(codigo), Is.Empty);

        Pulsar(AccionProducto(codigo, "editar"));
        Escribir("Cantidad", "1");
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto actualizado correctamente.");
        Assert.That(IndicadoresStockBajo(codigo).Single().Text, Is.EqualTo("Stock bajo"));

        Pulsar(AccionProducto(codigo, "editar"));
        Escribir("Cantidad", "2");
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto actualizado correctamente.");
        Assert.That(IndicadoresStockBajo(codigo), Is.Empty);
    }

    private void CrearProducto(string categoria, string codigo, string nombre, string? descripcion = null,
        string cantidad = "3", string stock = "1")
    {
        CompletarProducto(categoria, codigo, cantidad: cantidad, stock: stock, nombre: nombre);
        if (descripcion is not null)
            Escribir("Descripcion", descripcion);

        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto registrado correctamente.");
    }

    private void CambiarFiltros(string boton)
    {
        var urlAnterior = driver.Url;
        Pulsar(By.Id(boton));
        wait.Until(navegador => navegador.Url != urlAnterior &&
            Equals(((IJavaScriptExecutor)navegador).ExecuteScript("return document.readyState;"), "complete"));
    }

    private string Valor(string id) => Visible(By.Id(id)).GetDomProperty("value")!;

    private string CategoriaSeleccionada() =>
        new SelectElement(Visible(By.Id("CategoriaId"))).SelectedOption.Text;

    private static string PrecioMostrado(decimal precio) =>
        precio.ToString("N2", CultureInfo.GetCultureInfo("es-DO"));

    private static string XPathFilaProducto(string codigo) =>
        $"//table[@id='tabla-productos']//tr[th[normalize-space(.)='{codigo}']]";

    private static By FilaProducto(string codigo) => By.XPath(XPathFilaProducto(codigo));

    private static By AccionProducto(string codigo, string accion) =>
        By.XPath($"{XPathFilaProducto(codigo)}//a[@data-accion='{accion}']");

    private IReadOnlyList<IWebElement> IndicadoresStockBajo(string codigo) =>
        Visible(FilaProducto(codigo)).FindElements(By.CssSelector("[data-stock-bajo]"));

    private string[] DatosProducto(string codigo) =>
        Visible(FilaProducto(codigo)).FindElements(By.XPath("./th | ./td")).Take(6).Select(celda => celda.Text).ToArray();
}
