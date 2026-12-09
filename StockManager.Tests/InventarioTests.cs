using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace StockManager.Tests;

[TestFixture]
public partial class InventarioTests
{
    private IWebDriver driver = null!;
    private WebDriverWait wait = null!;
    private Uri urlBase = null!;

    [OneTimeSetUp]
    public void Configurar()
    {
        if (Environment.GetEnvironmentVariable("STOCKMANAGER_SELENIUM") != "1")
            Assert.Ignore("Activa STOCKMANAGER_SELENIUM=1 cuando la aplicación use la base de pruebas aislada.");

        var url = Environment.GetEnvironmentVariable("STOCKMANAGER_BASE_URL") ?? "http://localhost:5108";
        urlBase = new Uri(url.TrimEnd('/') + "/");
        Assert.That(urlBase.IsLoopback, Is.True, "Ejecuta las pruebas contra una aplicación local.");
    }

    [SetUp]
    public void AbrirNavegador()
    {
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1280,900");

        // Permite utilizar una pareja de Chrome y ChromeDriver instalada manualmente.
        if (Environment.GetEnvironmentVariable("STOCKMANAGER_CHROME") is { Length: > 0 } chrome)
            options.BinaryLocation = chrome;

        var rutaDriver = Environment.GetEnvironmentVariable("STOCKMANAGER_CHROMEDRIVER");
        driver = string.IsNullOrWhiteSpace(rutaDriver)
            ? new ChromeDriver(options)
            : new ChromeDriver(ChromeDriverService.CreateDefaultService(rutaDriver), options);

        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        driver.Navigate().GoToUrl(urlBase);
        Visible(By.Id("nav-categorias"));
    }

    [TearDown]
    public void CerrarNavegador() => driver?.Dispose();

    [Test]
    public void RegistrarCategoriaValida()
    {
        var nombre = Dato("Categoria");
        CrearCategoria(nombre);
        Assert.That(Visible(FilaCategoria(nombre)).Text, Does.Contain(nombre));
    }

    [Test]
    public void RechazarCategoriaDuplicada()
    {
        var nombre = Dato("Duplicada");
        CrearCategoria(nombre);
        AbrirRegistroCategoria();
        Escribir("Nombre", nombre.ToUpperInvariant());
        Pulsar(By.Id("guardar-categoria"));
        Assert.That(ErrorCampo("Nombre"), Does.Contain("Ya existe una categoría"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ValidarNombreDeCategoriaObligatorio(bool omitirValidacionCliente)
    {
        AbrirRegistroCategoria();
        EnviarFormulario("form-categoria", "guardar-categoria", omitirValidacionCliente);
        Assert.That(ErrorCampo("Nombre"), Is.EqualTo("El nombre es obligatorio."));
    }

    [Test]
    public void ConsultarCategorias()
    {
        var nombre = Dato("Consulta");
        var descripcion = Dato("Descripcion");
        CrearCategoria(nombre, descripcion);
        Pulsar(By.Id("nav-inicio"));
        Pulsar(By.Id("nav-categorias"));
        Assert.That(Visible(FilaCategoria(nombre)).Text, Does.Contain(descripcion));
    }

    [Test]
    public void EditarCategoria()
    {
        var original = Dato("Original");
        var actualizado = Dato("Actualizada");
        CrearCategoria(original, "Descripción inicial");
        Pulsar(AccionCategoria(original, "editar"));
        Assert.That(Visible(By.Id("Nombre")).GetDomProperty("value"), Is.EqualTo(original));
        Assert.That(Visible(By.Id("Descripcion")).GetDomProperty("value"), Is.EqualTo("Descripción inicial"));

        Escribir("Nombre", actualizado);
        Escribir("Descripcion", "Descripción nueva");
        Pulsar(By.Id("guardar-categoria"));
        EsperarExito("Categoría actualizada correctamente.");

        Assert.That(Visible(FilaCategoria(actualizado)).Text, Does.Contain("Descripción nueva"));
        Assert.That(driver.FindElements(FilaCategoria(original)), Is.Empty);
    }

    [Test]
    public void RechazarNombreDuplicadoAlEditarCategoria()
    {
        var original = Dato("Original");
        var duplicado = Dato("Ocupada");
        CrearCategoria(original);
        CrearCategoria(duplicado);

        Pulsar(AccionCategoria(original, "editar"));
        Escribir("Nombre", duplicado);
        Pulsar(By.Id("guardar-categoria"));
        Assert.That(ErrorCampo("Nombre"), Does.Contain("Ya existe una categoría"));
    }

    [Test]
    public void EliminarCategoriaSinProductos()
    {
        var nombre = Dato("Eliminar");
        CrearCategoria(nombre);
        Pulsar(AccionCategoria(nombre, "eliminar"));
        Assert.That(Visible(By.Id("form-eliminar-categoria")).Displayed, Is.True);

        Pulsar(By.Id("cancelar-eliminacion"));
        Assert.That(Visible(FilaCategoria(nombre)).Displayed, Is.True);

        Pulsar(AccionCategoria(nombre, "eliminar"));
        Pulsar(By.Id("confirmar-eliminacion"));
        EsperarExito("Categoría eliminada correctamente.");
        Assert.That(driver.FindElements(FilaCategoria(nombre)), Is.Empty);
    }

    [Test]
    public void ImpedirEliminarCategoriaConProductos()
    {
        var categoria = Dato("ConProductos");
        CrearCategoria(categoria);
        CompletarProducto(categoria, Dato("SKU"));
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto registrado correctamente.");

        Pulsar(By.Id("nav-categorias"));
        Pulsar(AccionCategoria(categoria, "eliminar"));
        Assert.That(Visible(By.Id("mensaje-bloqueo")).Text, Does.Contain("productos asociados"));
        Assert.That(driver.FindElements(By.Id("confirmar-eliminacion")), Is.Empty);

        Pulsar(By.Id("cancelar-eliminacion"));
        Assert.That(Visible(FilaCategoria(categoria)).Displayed, Is.True);
    }

    [TestCase("23,50")]
    [TestCase("23.50")]
    public void RegistrarProducto(string precio)
    {
        var categoria = Dato("Productos");
        CrearCategoria(categoria);
        CompletarProducto(categoria, Dato("SKU"), precio, cantidad: "0", stock: "0");
        Escribir("Descripcion", "Producto de prueba");
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto registrado correctamente.");
    }

    [Test]
    public void RechazarCodigoDuplicado()
    {
        var categoria = Dato("Codigos");
        var codigo = Dato("SKU");
        CrearCategoria(categoria);
        CompletarProducto(categoria, codigo);
        Pulsar(By.Id("guardar-producto"));
        EsperarExito("Producto registrado correctamente.");

        CompletarProducto(categoria, codigo.ToLowerInvariant());
        Pulsar(By.Id("guardar-producto"));
        Assert.That(ErrorCampo("Codigo"), Does.Contain("Ya existe un producto"));
    }

    [TestCase("0", false)]
    [TestCase("-1", false)]
    [TestCase("0,001", true)]
    [TestCase("10000000000000000", true)]
    public void RechazarPrecioInvalido(string precio, bool omitirValidacionCliente)
    {
        var categoria = Dato("Precios");
        CrearCategoria(categoria);
        CompletarProducto(categoria, Dato("SKU"), precio);
        EnviarFormulario("form-producto", "guardar-producto", omitirValidacionCliente);
        Assert.That(ErrorCampo("Precio"), Does.Contain("mayor que cero"));
    }

    [TestCase("Cantidad", false)]
    [TestCase("StockMinimo", true)]
    public void RechazarExistenciasNegativas(string campo, bool omitirValidacionCliente)
    {
        var categoria = Dato("Existencias");
        CrearCategoria(categoria);
        CompletarProducto(categoria, Dato("SKU"));
        Escribir(campo, "-1");
        EnviarFormulario("form-producto", "guardar-producto", omitirValidacionCliente);
        Assert.That(ErrorCampo(campo), Does.Contain("entero no negativo"));
    }

    [Test]
    public void RechazarCantidadFraccionaria()
    {
        var categoria = Dato("Cantidad");
        CrearCategoria(categoria);
        CompletarProducto(categoria, Dato("SKU"), cantidad: "1.5");
        Pulsar(By.Id("guardar-producto"));
        Assert.That(ErrorCampo("Cantidad"), Does.Contain("entero no negativo"));
    }

    [Test]
    public void ValidarCamposObligatoriosDeProducto()
    {
        CrearCategoria(Dato("Obligatorios"));
        AbrirRegistroProducto();
        EnviarFormulario("form-producto", "guardar-producto", omitirValidacionCliente: true);

        foreach (var campo in new[] { "Codigo", "Nombre", "Precio", "Cantidad", "StockMinimo" })
            Assert.That(ErrorCampo(campo), Does.Match("obligatori[oa]"));

        Assert.That(ErrorCampo("CategoriaId"), Is.EqualTo("Selecciona una categoría."));
    }

    private static string Dato(string prefijo) => $"{prefijo}-{Guid.NewGuid():N}";

    private IWebElement Visible(By selector) => wait.Until(navegador =>
        navegador.FindElements(selector).FirstOrDefault(elemento => elemento.Displayed))!;

    private static By FilaCategoria(string nombre) =>
        By.XPath($"//table[@id='tabla-categorias']//tr[th[normalize-space(.)='{nombre}']]");

    private static By AccionCategoria(string nombre, string accion) =>
        By.XPath($"//tr[th[normalize-space(.)='{nombre}']]//a[@data-accion='{accion}']");

    private void Pulsar(By selector)
    {
        wait.Until(navegador =>
        {
            var elemento = navegador.FindElements(selector).FirstOrDefault(e => e.Displayed && e.Enabled);
            if (elemento is null)
                return false;

            try
            {
                ((IJavaScriptExecutor)navegador).ExecuteScript(
                    "arguments[0].scrollIntoView({block: 'center', inline: 'nearest', behavior: 'instant'});", elemento);
                elemento.Click();
                return true;
            }
            catch (ElementClickInterceptedException)
            {
                // El mensaje de validación puede mover el botón al perder el foco.
                return false;
            }
        });
    }

    private void Escribir(string id, string valor)
    {
        var campo = Visible(By.Id(id));
        campo.Clear();
        campo.SendKeys(valor);
    }

    private string ErrorCampo(string campo) =>
        Visible(By.CssSelector($"[data-valmsg-for='{campo}'].field-validation-error")).Text;

    private void EsperarExito(string mensaje) =>
        Assert.That(Visible(By.Id("mensaje-exito")).Text, Is.EqualTo(mensaje));

    private void AbrirRegistroCategoria()
    {
        Pulsar(By.Id("nav-categorias"));
        Pulsar(By.Id("registrar-categoria"));
    }

    private void CrearCategoria(string nombre, string? descripcion = null)
    {
        AbrirRegistroCategoria();
        Escribir("Nombre", nombre);
        if (descripcion is not null)
            Escribir("Descripcion", descripcion);

        Pulsar(By.Id("guardar-categoria"));
        EsperarExito("Categoría registrada correctamente.");
    }

    private void AbrirRegistroProducto()
    {
        Pulsar(By.Id("nav-productos"));
        Pulsar(By.Id("registrar-producto"));
    }

    private void CompletarProducto(string categoria, string codigo, string precio = "25,50",
        string cantidad = "3", string stock = "1", string nombre = "Producto de prueba")
    {
        AbrirRegistroProducto();
        Escribir("Codigo", codigo);
        Escribir("Nombre", nombre);
        new SelectElement(Visible(By.Id("CategoriaId"))).SelectByText(categoria);
        Escribir("Precio", precio);
        Escribir("Cantidad", cantidad);
        Escribir("StockMinimo", stock);
    }

    private void EnviarFormulario(string formulario, string boton, bool omitirValidacionCliente)
    {
        if (omitirValidacionCliente)
        {
            var elemento = Visible(By.Id(formulario));
            ((IJavaScriptExecutor)driver).ExecuteScript(
                "HTMLFormElement.prototype.submit.call(arguments[0]);", elemento);
        }
        else
        {
            Pulsar(By.Id(boton));
        }
    }
}
