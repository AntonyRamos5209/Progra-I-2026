# Centro de Gestión Digital – ASP.NET Core Razor Pages

Proyecto en C# para Visual Studio y .NET 10. El Centro de Gestión Digital incluye un dashboard, cinco formularios para gestionar registros con búsqueda interactiva, calculadora, conversor, quiz e historial conectado a SQL Server.

## Requisitos

- Visual Studio 2026 con la carga de trabajo **ASP.NET y desarrollo web**.
- SDK de .NET 10.
- SQL Server LocalDB (se instala normalmente con Visual Studio) o una instancia de SQL Server.
- Conexión a Internet la primera vez para restaurar el paquete NuGet `Microsoft.EntityFrameworkCore.SqlServer` (10.0.15). El proveedor SQL Server resuelve sus dependencias transitivas automáticamente.

## Base de datos

El proyecto utiliza la base de datos `PaginaWebOficial` y estas tablas:

| Tabla | Información |
|---|---|
| `Clientes` | Nombre, correo y teléfono |
| `Productos` | Nombre, descripción, precio y existencias |
| `Proveedores` | Empresa, contacto, correo y teléfono |
| `Categorias` | Nombre y descripción |
| `Empleados` | Nombre, cargo, correo y teléfono |
| `Actividades` | Fecha, usuario, rol, módulo, acción y detalle del historial |

**Creación automática:** al iniciar, `Program.cs` ejecuta `EnsureCreatedAsync()`. Si la base de datos no existe, EF Core la crea junto con las seis tablas.

**Creación manual:** también puedes abrir `BaseDatos/CrearBaseDatos.sql` en SQL Server Management Studio y ejecutar el script completo. El servidor LocalDB predeterminado es `(localdb)\MSSQLLocalDB`.

## Abrir y ejecutar en Visual Studio 2026

Este proyecto usa **.NET 10** y **Entity Framework Core SQL Server 10.0.15**. El archivo `NuGet.Config` habilita la restauración automática y configura `nuget.org` como origen. El archivo `.csproj` también intenta ejecutar `dotnet restore` antes de que MSBuild necesite leer los recursos NuGet, siempre que el archivo de activos todavía no exista.

1. Descomprime todo el ZIP en una carpeta local (por ejemplo, `C:\Proyectos\PortalGestion`). No ejecutes el proyecto directamente dentro del ZIP.
2. Comprueba que Visual Studio 2026 tenga instalada la carga de trabajo **ASP.NET y desarrollo web** y que esté instalado el **SDK de .NET 10**.
3. Abre `web final.sln`.
4. Ejecuta `RESTAURAR_Y_COMPILAR.bat` desde la carpeta del proyecto. Este script limpia los temporales del proyecto, restaura NuGet y compila. También puedes ejecutar `ABRIR_EN_VISUAL_STUDIO.bat` para restaurar, compilar y abrir la solución.
5. Confirma que SQL Server LocalDB esté instalado. Si prefieres crear la base manualmente, ejecuta `BaseDatos/CrearBaseDatos.sql`.
6. Presiona **F5** o **Ctrl + F5**.

**Importante sobre `obj\project.assets.json`:** este archivo no se incluye dentro del ZIP porque NuGet lo genera en cada computadora al restaurar los paquetes. No lo crees manualmente. Si Visual Studio indica que falta, cierra Visual Studio y ejecuta `RESTAURAR_Y_COMPILAR.bat` desde la carpeta `web final`. El proceso ejecuta `dotnet restore` usando el `NuGet.Config` local y comprueba que el archivo exista antes de compilar. Además, el proyecto contiene un destino MSBuild que intenta restaurar automáticamente los paquetes si el archivo falta al compilar desde Visual Studio.

La cadena de conexión está en `appsettings.json`:

```json
"DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=PaginaWebOficial;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

Para usar otra instancia de SQL Server, cambia `Server=(localdb)\\MSSQLLocalDB` por el nombre de tu servidor, por ejemplo `Server=.\\SQLEXPRESS`.

## Cómo probar los criterios

1. **Dashboard:** la pantalla de inicio contiene accesos a los cinco formularios y a las herramientas.
2. **Cinco formularios CRUD:** Clientes, Productos, Proveedores, Categorías y Empleados. En cada uno puedes crear, editar y eliminar registros.
3. **Búsqueda interactiva:** cada formulario tiene su propio campo Buscar; filtra por los datos principales del módulo.
4. **Historial:** un filtro global de Razor Pages registra en `Actividades` las aperturas de cada sección y cada envío de formulario. Quedan anotados el Dashboard, las cinco áreas CRUD (apertura, búsqueda, edición, guardado y eliminación), las operaciones de calculadora, las conversiones, la calificación y reinicio del quiz, los filtros y la limpieza del historial, además del botón para cerrar la pestaña. También se registra el control "Ir al principio".

## Nota sobre el historial por usuario

El historial se guarda en SQL Server y cada actividad nueva almacena el identificador, nombre y rol de la cuenta que realizó la acción. En la tabla del historial, la columna del rol se muestra exclusivamente al dueño; los clientes y empleados no ven esa categoría.

- **Cliente:** solo consulta sus propias actividades y sus propias compras.
- **Empleado:** consulta sus propias actividades y el detalle de las compras de todos los clientes.
- **Dueño:** consulta la actividad de todas las cuentas y todas las compras. Solo el dueño ve la columna del rol en la tabla del historial.

Las compras aparecen en una tabla separada con fecha, nombre del cliente, productos, cantidades, subtotales y total. Limpiar el historial de actividades no elimina ventas ni detalles de compra. La auditoría de páginas se realiza centralmente desde `Filters/AuditoriaRazorPageFilter.cs`; las compras también guardan su usuario en el momento de confirmar la transacción.

**Actualización de una base existente:** en el primer inicio, `Program.cs` agrega a `Actividades` las columnas `UsuarioId`, `UsuarioNombre` y `UsuarioRol`, y a `Ventas` la columna `UsuarioId`, además de sus índices. Las actividades antiguas que no tenían propietario se identifican como `Historial anterior` y no se muestran a clientes ni empleados, para evitar atribuirlas a una persona incorrecta. Las compras anteriores pueden asociarse por el nombre del cliente cuando no tengan identificador.

El Quiz ofrece dos modalidades: sin límite de tiempo y contra reloj de un minuto. Las preguntas se adaptan al rol: cliente, empleado o dueño, y solo incluyen funciones a las que esa cuenta tiene acceso. En el modo contra reloj se envían automáticamente las respuestas seleccionadas al agotarse el tiempo y se califica lo contestado hasta ese momento.

Las tasas de moneda del conversor son valores aproximados fijos, como en el código inicial. Puedes cambiarlas en `Pages/Conversor.cshtml.cs`.


## Restauración de paquetes y archivo `project.assets.json`

`obj\project.assets.json` es un archivo generado por NuGet que el SDK de .NET necesita para compilar proyectos ASP.NET Core de estilo SDK. No es un archivo fuente y no debe copiarse desde otra computadora. Mantener Razor Pages en .NET 10 significa que este archivo seguirá generándose en cada equipo.

Para reducir el error `NETSDK1004`, esta versión incluye tres medidas:

1. `NuGet.Config` habilita la restauración automática y define nuget.org como origen.
2. `PaginaWebOficial.csproj` ejecuta `dotnet restore` antes de resolver los paquetes cuando detecta que falta `project.assets.json`.
3. `RESTAURAR_Y_COMPILAR.bat` realiza una restauración limpia y verifica que el archivo se haya creado antes de compilar.

**Primera ejecución recomendada:** cierra Visual Studio, entra en la carpeta `web final` y ejecuta `RESTAURAR_Y_COMPILAR.bat`. Cuando termine correctamente, abre `web final.sln`. También puedes usar `ABRIR_EN_VISUAL_STUDIO.bat`.

Comandos equivalentes desde una terminal abierta en la carpeta del proyecto:

```powershell
dotnet restore .\PaginaWebOficial.csproj --configfile .\NuGet.Config
dotnet build .\PaginaWebOficial.csproj --no-restore
```

Si `dotnet restore` falla, el mensaje anterior a `NETSDK1004` es la causa real; suele indicar falta del SDK, error de conexión, proxy o bloqueo de `https://api.nuget.org/v3/index.json`. En Visual Studio revisa también **Herramientas > Opciones > Administrador de paquetes NuGet > General** y activa **Permitir que NuGet descargue los paquetes que faltan** y **Comprobar automáticamente los paquetes que faltan durante la compilación**.

## Solución para `System.IO.FileLoadException`

Si aparece de nuevo una excepción de carga de ensamblados después de restaurar y compilar, comparte el texto completo que incluya `Could not load file or assembly`, la versión, el HRESULT y `InnerException`. El nombre genérico de la excepción no identifica por sí solo la DLL defectuosa.


## Paquete compacto

Esta distribución conserva todos los archivos necesarios para ejecutar la aplicación y elimina copias duplicadas de la solución y del script SQL, así como notas auxiliares redundantes. Para abrir el proyecto utiliza `ABRIR_EN_VISUAL_STUDIO.bat` o `web final.sln`.


## Acceso por roles y módulos añadidos

- Acceso inicial con selección de Dueño, Empleado, Cliente o Nuevo usuario.
- Contraseñas almacenadas mediante PBKDF2 con salt; no se guardan en texto plano.
- Cuenta inicial de dueño: `isaias` / `isa1212`. Esta cuenta tiene permisos completos y es la única que puede crear otras cuentas de dueño.
- Empleados iniciales: `steven` / `ste3434` y `antony` / `ant6767`.
- Clientes iniciales: `maria` / `mar1234`, `carlos` / `car1234`, `ana` / `ana1234`, `jose` / `jos1234`.
- El dueño dispone del módulo **Control de jornadas y pagos**. La jornada se inicia al entrar como empleado y se cierra al cerrar sesión; el dueño asigna el pago por hora y ve el acumulado de cada jornada.
- La tienda de compra y el carrito solo aparecen para clientes. Dueño y empleados administran el catálogo desde “Administrar productos”; los empleados no pueden abrir ni modificar el módulo de empleados. Los clientes solo pueden usar Tienda, Calculadora, Conversor, Quiz e Historial, además de cerrar sesión.
- Las compras se registran en SQL Server con identificador y nombre del cliente, productos, cantidades, precio y total; las existencias se descuentan al confirmar.
- El historial separa la actividad por cuenta: cliente solo ve lo propio; empleado ve su propia actividad y todas las compras; dueño ve toda la actividad y todas las compras. Cada fila muestra el nombre del usuario; la columna del rol solo aparece para el dueño. La búsqueda del historial está disponible para todos y respeta primero los permisos de cada rol. El acceso/inicio de sesión no genera entradas en el historial.

En el primer inicio se crean las tablas nuevas si la base existente ya había sido creada por una versión anterior. Haz una copia de seguridad de la base de datos antes de ejecutar la actualización en una instalación con datos reales.


### Pantalla inicial y sesión
Al abrir `/Acceso` se muestra una pantalla de carga animada antes de la selección de tipo de usuario. Las páginas Razor consultan la sesión mediante `ViewContext.HttpContext.Session` y `_ViewImports.cshtml` incluye el espacio de nombres de sesión.


## Cuentas adicionales y datos de demostración

Al iniciar la aplicación se cargan automáticamente, si todavía no existen, tres proveedores, tres categorías, diez productos y datos de contacto de los clientes y empleados. Los correos y teléfonos son ficticios de demostración.

| Rol | Usuario | Contraseña |
|---|---|---|
| Empleado | daniel | dan2026 |
| Empleado | lucia | luc2026 |

También se conservan las cuentas iniciales indicadas en este proyecto. Las contraseñas se guardan como hash.


## Bloqueo de DLL en Windows

Si Windows muestra el error 0x800711C7 indicando que una directiva de Control de aplicaciones bloqueó `PaginaWebOficial.dll`, consulta `SOLUCION_BLOQUEO_WINDOWS.txt`. Este bloqueo proviene de Windows Application Control/AppLocker y no se puede anular desde el código de la aplicación.


## Si Windows bloquea PaginaWebOficial.dll (0x800711C7)

Este mensaje significa que una politica de Control de aplicaciones de Windows bloqueo el ensamblado. Ejecuta `RESTAURAR_Y_COMPILAR.bat` para una compilacion limpia. Si persiste, ejecuta `DIAGNOSTICAR_BLOQUEO_WINDOWS.bat` y revisa `SOLUCION_BLOQUEO_WINDOWS.txt`; la autorizacion final debe realizarla el administrador de la politica.

## Preparar Visual Studio y GitHub Copilot

Ejecuta `PREPARAR_Y_COMPILAR.bat` para quitar marcas de descarga, limpiar temporales, restaurar NuGet y compilar. Se incluye `.github/copilot-instructions.md` con reglas para que GitHub Copilot respete .NET 10, EF Core y los permisos por rol.

GitHub Copilot no es el responsable del error `0x800711C7`. Ese HRESULT indica que una politica de Windows impidio cargar la DLL. Si persiste tras compilar, ejecuta `DIAGNOSTICAR_BLOQUEO_WINDOWS.bat` y comparte el evento 3077 de Code Integrity o 8004 de AppLocker con el administrador. No se desactivan las politicas de seguridad desde el proyecto.


## Cuenta y billetera de demostración

Los clientes tienen la página **Mi cuenta**, donde pueden consultar el saldo de la billetera interna, vincular o desvincular una tarjeta ficticia y agregar saldo con el PIN de demostración. Las compras descuentan el saldo; si no alcanza, la operación se rechaza con el aviso de saldo insuficiente.

El programa de recompensas acredita $8 por cada bloque acumulado de $400 en compras (2%). Las recompensas se muestran separadas del dinero ingresado por el cliente. Las tarjetas `DEMO-*` son identificadores ficticios: no son tarjetas bancarias y no se conectan con redes de pago. Los PIN se guardan como hash y del número ficticio solo se conservan los últimos cuatro dígitos. Los clientes creados después de la instalación empiezan sin tarjeta vinculada.

Las cuentas de cliente de ejemplo reciben tarjetas ficticias al iniciar por primera vez:

| Usuario | Tarjeta demo | PIN demo | Vencimiento |
|---|---|---|---|
| maria | DEMO-••••-••••-2001 | 4821 | 12/2028 |
| carlos | DEMO-••••-••••-2002 | 5932 | 10/2029 |
| ana | DEMO-••••-••••-2003 | 6143 | 08/2028 |
| jose | DEMO-••••-••••-2004 | 7254 | 06/2029 |

No se deben introducir datos de tarjetas bancarias reales en esta aplicación académica.
