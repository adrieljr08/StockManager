# StockManager · Sistema de Gestión de Inventario

Proyecto académico de Programación III del Instituto Tecnológico de las Américas (ITLA). El objetivo es administrar las categorías y los productos de un inventario, facilitar su búsqueda e identificar las existencias bajas. La versión v1.0 reúne diez historias implementadas en dos sprints.

El sistema utiliza C#, .NET 8, ASP.NET Core MVC, Razor, HTML, CSS y Bootstrap 5. Los datos se almacenan en SQL Server mediante Entity Framework Core 8 con Code First. Las pruebas de navegador usan Selenium WebDriver, C# y NUnit. La planificación usa Jira, el control de versiones usa Git con GitHub como remoto previsto y las evidencias se preparan para OneDrive institucional.

## Requisitos

- Windows con Visual Studio 2022 17.8 o posterior, la carga de trabajo **Desarrollo de ASP.NET y web** y el SDK de .NET 8 instalado. Se recomienda tener Visual Studio actualizado.
- SQL Server Express LocalDB. En Visual Studio Installer se puede agregar el componente **SQL Server Express LocalDB**. Para otro sistema operativo, usa una instancia accesible de SQL Server.
- Git y acceso a NuGet para restaurar las herramientas y los paquetes.
- Google Chrome para ejecutar Selenium. Selenium Manager gestiona ChromeDriver cuando tiene acceso a la red y puede escribir en su caché.

## Configurar SQL Server

La conexión inicial está en `StockManager.Web/appsettings.json`. Usa la instancia `(localdb)\MSSQLLocalDB`, la base de datos `StockManagerDB` y la autenticación integrada de Windows.

Si LocalDB presenta algún problema, comprueba la instancia desde PowerShell.

```powershell
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

Si la instancia todavía no existe, créala con `sqllocaldb create MSSQLLocalDB` y luego iníciala.

Para usar otra instancia con autenticación integrada, reemplaza la conexión mediante secretos de usuario desde la raíz de la solución. Ajusta el servidor y la configuración de confianza del certificado a tu entorno.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=StockManagerDB;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True" --project StockManager.Web
```

Para autenticación SQL, asigna al secreto o a la variable de entorno `ConnectionStrings__DefaultConnection` una cadena con `Server=SERVIDOR,1433;Database=StockManagerDB;User ID=USUARIO;Password=CONTRASEÑA;Encrypt=True`. Usa un certificado confiable o `TrustServerCertificate=True` en una instancia local de desarrollo. Mantén las credenciales fuera del repositorio. La cuenta que ejecuta las migraciones debe poder modificar el esquema y crear la base si aún no existe.

## Migrar y ejecutar

Ejecuta los comandos desde la carpeta que contiene `StockManager.sln`.

```powershell
dotnet restore StockManager.sln
dotnet tool restore
dotnet ef database update --project StockManager.Web -- --environment Development
dotnet build StockManager.sln
dotnet run --project StockManager.Web
```

Abre `http://localhost:5108`. Desde Visual Studio, abre `StockManager.sln`, selecciona `StockManager.Web` como proyecto de inicio y pulsa **F5** después de aplicar la migración. Empieza por registrar una categoría y después elige **Productos → Registrar producto**. En el listado puedes editar o eliminar, buscar por nombre o código y combinar los filtros de categoría y stock bajo. Usa **Limpiar** para volver al listado completo.

La migración `Inicial` ya está incluida. Para una modificación futura del modelo, usa `dotnet ef migrations add NombreDelCambio --project StockManager.Web`, revisa los archivos generados y aplica `database update`. Para comprobar si el modelo coincide con la última migración, ejecuta `dotnet ef migrations has-pending-model-changes --project StockManager.Web`. La aplicación usa la base persistente de SQL Server y las migraciones se aplican por separado.

## Ejecutar las pruebas

Usa una base aislada llamada `StockManagerDB_Pruebas`. La suite registra categorías y productos de prueba con identificadores únicos. Los datos quedan en esa base para facilitar la revisión.

1. Abre una primera ventana de PowerShell en la raíz. Configura la conexión de prueba, aplica la migración y mantén la aplicación en ejecución en el puerto 5110.

   ```powershell
   $env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=StockManagerDB_Pruebas;Trusted_Connection=True;TrustServerCertificate=True'
   dotnet ef database update --project StockManager.Web -- --environment Development
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   dotnet run --project StockManager.Web --no-launch-profile -- --urls http://localhost:5110
   ```

2. En una segunda ventana, activa expresamente la suite y apunta al puerto de la aplicación de pruebas.

   ```powershell
   $env:STOCKMANAGER_SELENIUM = '1'
   $env:STOCKMANAGER_BASE_URL = 'http://localhost:5110'
   dotnet test StockManager.Tests --logger "trx;LogFileName=StockManager-v1.0.trx"
   ```

   Para ejecutar solo la regresión del Sprint 1, agrega `--filter "TestCategory!=Sprint2"`. Para ejecutar solo el Sprint 2, agrega `--filter "TestCategory=Sprint2"`.

   La suite usa un navegador sin ventana y esperas explícitas. La URL predeterminada es `http://localhost:5108` cuando no se define `STOCKMANAGER_BASE_URL`. Si Selenium Manager no puede resolver ChromeDriver, define `STOCKMANAGER_CHROME` con la ruta al ejecutable de Chrome y `STOCKMANAGER_CHROMEDRIVER` con la carpeta que contiene una versión compatible de ChromeDriver. Las pruebas se omiten si no se activa `STOCKMANAGER_SELENIUM`.

## Estructura

| Ruta | Contenido |
| --- | --- |
| `StockManager.sln` | Solución para Visual Studio 2022 |
| `StockManager.Web/Controllers` | Operaciones y consultas de categorías y productos |
| `StockManager.Web/Models` | Entidades del inventario y modelo de la vista de error |
| `StockManager.Web/Data` | `ApplicationDbContext`, restricciones y relación uno a muchos |
| `StockManager.Web/ViewModels` | Campos y validaciones de formularios y datos del listado |
| `StockManager.Web/Views` | Páginas Razor en español |
| `StockManager.Web/wwwroot` | Bootstrap, scripts de validación y hoja de estilos |
| `StockManager.Web/Migrations` | Migración inicial y snapshot de EF Core |
| `StockManager.Tests` | Casos de navegador de los dos sprints |

## Backlog de Jira

| Épica | Sprint | Historia | Puntos | Prioridad | Rama |
| --- | ---: | --- | ---: | --- | --- |
| Gestión de categorías | 1 | HU-01 · SM-4 · Registrar categorías | 3 | Alta | `feature/SM-4-registrar-categorias` |
| Gestión de categorías | 1 | HU-02 · SM-5 · Consultar categorías | 2 | Alta | `feature/SM-5-consultar-categorias` |
| Gestión de categorías | 1 | HU-03 · SM-6 · Editar categorías | 3 | Media | `feature/SM-6-editar-categorias` |
| Gestión de categorías | 1 | HU-04 · SM-7 · Eliminar categorías | 3 | Media | `feature/SM-7-eliminar-categorias` |
| Gestión de productos | 1 | HU-05 · SM-8 · Registrar productos | 5 | Alta | `feature/SM-8-registrar-productos` |
| Gestión de productos | 2 | HU-06 · SM-9 · Consultar productos | 2 | Alta | `feature/SM-9-consultar-productos` |
| Gestión de productos | 2 | HU-07 · SM-11 · Editar productos | 3 | Alta | `feature/SM-11-editar-productos` |
| Gestión de productos | 2 | HU-08 · SM-12 · Eliminar productos | 3 | Media | `feature/SM-12-eliminar-productos` |
| Consulta y control de inventario | 2 | HU-09 · SM-13 · Buscar y filtrar productos | 3 | Media | `feature/SM-13-buscar-productos` |
| Consulta y control de inventario | 2 | HU-10 · SM-14 · Consultar productos con stock bajo | 3 | Media | `feature/SM-14-stock-bajo` |

**Sprint 1 · 16 puntos implementados.** Incluye registro, consulta, edición y eliminación de categorías, además del registro de productos. La pantalla de eliminación muestra una confirmación para categorías libres y bloquea aquellas que tienen productos. Los índices únicos comparan nombres de categoría y códigos de producto sin distinguir mayúsculas. El precio admite coma o punto decimal y hasta dos decimales.

**Sprint 2 · 14 puntos implementados.** Incluye listado, edición, eliminación confirmada, búsqueda por nombre o código, filtros combinables e indicador de stock bajo. El sistema aplica la regla `Cantidad <= StockMinimo` al consultar los productos, por lo que el estado refleja los cambios guardados en la cantidad o en el mínimo.

## Release v1.0

La versión usa la migración `Inicial` de ambos sprints. Una base del Sprint 1 conserva sus datos al arrancar con v1.0. En una base nueva, aplica la migración mediante los pasos de instalación.

La etiqueta local `v1.0` identifica la versión en Git. Para generar una carpeta ejecutable en un equipo con el runtime de ASP.NET Core 8, usa `dotnet publish StockManager.Web -c Release -o ./artifacts/v1.0`. Configura allí la conexión del entorno y arranca con `dotnet StockManager.Web.dll`.

La verificación de v1.0 se realizó con .NET 8, SQL Server 2022 y Selenium en Cloud. Pasaron los 20 casos de regresión del Sprint 1 y los 10 casos del Sprint 2. También se comprobó el listado vacío, la lectura de datos del Sprint 1 desde la versión empaquetada y el rechazo de solicitudes de edición y eliminación sin token antifalsificación.

### Git Flow y evidencias

Usa `main` para versiones estables, `develop` para integrar y las ramas `feature/*` de la tabla para las historias. Abre una rama de historia desde `develop` e incluye la clave de Jira al inicio del mensaje de commit, por ejemplo `SM-4 Registrar categorías`. Integra las historias en `develop` y promueve a `main` cuando se apruebe una versión estable. GitHub queda preparado como destino cuando se autorice la publicación.

Para la entrega académica en OneDrive institucional, reúne el archivo TRX de la ejecución, las capturas de las páginas que demuestren los criterios y un resumen del sprint con las claves de Jira. Registra allí las evidencias que realmente se generen y comparte el enlace institucional según las indicaciones de la asignatura.

## Limitaciones conocidas

- LocalDB requiere Windows. En Linux o macOS se debe configurar un servidor SQL Server accesible.
- La suite necesita una aplicación iniciada con una base de pruebas y un ChromeDriver compatible.
