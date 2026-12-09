using System.Globalization;
using System.IO;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Filters;
using PaginaWebOficial.Services;

var builder = WebApplication.CreateBuilder(args);

// Filtro global: registra todas las navegaciones y envíos de formularios Razor Pages.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => { options.Cookie.HttpOnly = true; options.Cookie.IsEssential = true; options.IdleTimeout = TimeSpan.FromHours(12); });
builder.Services.AddRazorPages(options =>
{
    options.Conventions.ConfigureFilter(new AuditoriaRazorPageFilter());
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<RegistroHistorial>();

var app = builder.Build();

// Se fija la cultura para que los números decimales usen punto (3.5).
var cultura = new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures("en-US")
    .AddSupportedUICultures("es-SV", "en-US");
cultura.RequestCultureProviders.Clear();
app.UseRequestLocalization(cultura);

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
    bool publico = path.StartsWith("/acceso") || path.StartsWith("/usuarios/nuevo") || path.StartsWith("/error");
    string rol = context.Session.GetString("Rol") ?? "";

    // Comprueba la cuenta en la base de datos en cada petición protegida.
    // Así se revocan también las sesiones antiguas del dueño que fue reemplazado.
    if (!string.IsNullOrEmpty(rol))
    {
        int? usuarioId = context.Session.GetInt32("UsuarioId");
        bool sesionValida = false;
        if (usuarioId.HasValue)
        {
            var contextoDb = context.RequestServices.GetRequiredService<AppDbContext>();
            sesionValida = await contextoDb.UsuariosSistema.AsNoTracking()
                .AnyAsync(x => x.Id == usuarioId.Value && x.Rol == rol && x.Activo);
        }

        if (!sesionValida)
        {
            context.Session.Clear();
            rol = "";
        }
    }

    if (!publico && string.IsNullOrEmpty(rol)) { context.Response.Redirect("/Acceso"); return; }
    if (rol == "Cliente" && !(path == "/" || path.StartsWith("/index") || path.StartsWith("/calculadora") || path.StartsWith("/conversor") || path.StartsWith("/quiz") || path.StartsWith("/historial") || path.StartsWith("/salir") || path.StartsWith("/tienda") || path.StartsWith("/cuenta"))) { context.Response.Redirect("/Index"); return; }
    // La tienda de compra y el carrito son exclusivos para clientes.
    if (rol != "Cliente" && path.StartsWith("/tienda")) { context.Response.Redirect("/Index"); return; }
    // Los empleados pueden administrar los demás registros, pero no el personal.
    if (rol == "Empleado" && path.StartsWith("/registros/empleados")) { context.Response.StatusCode = 403; await context.Response.WriteAsync("Solo el dueño puede administrar los datos de empleados."); return; }
    if (rol != "Dueño" && (path.StartsWith("/nomina") || (path.StartsWith("/usuarios") && !string.IsNullOrEmpty(rol)))) { context.Response.StatusCode = 403; await context.Response.WriteAsync("Acceso denegado."); return; }
    await next();
});
app.MapRazorPages();

// Crea la base y sus tablas la primera vez que se ejecuta el proyecto.
// Si una DLL no puede cargarse, se muestra el nombre del archivo en la salida
// de Visual Studio para identificar con precisión el ensamblado que falla.
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync(@"IF OBJECT_ID('dbo.UsuariosSistema','U') IS NULL CREATE TABLE dbo.UsuariosSistema (Id int IDENTITY PRIMARY KEY, NombreUsuario nvarchar(60) NOT NULL UNIQUE, Rol nvarchar(20) NOT NULL, HashContrasena nvarchar(max) NOT NULL, Activo bit NOT NULL DEFAULT 1, Creado datetime2 NOT NULL DEFAULT GETDATE());
IF COL_LENGTH('dbo.UsuariosSistema','PagoPorHora') IS NULL ALTER TABLE dbo.UsuariosSistema ADD PagoPorHora decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_PagoPorHora DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','SaldoCuenta') IS NULL ALTER TABLE dbo.UsuariosSistema ADD SaldoCuenta decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_SaldoCuenta DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','SaldoRecompensas') IS NULL ALTER TABLE dbo.UsuariosSistema ADD SaldoRecompensas decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_SaldoRecompensas DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','GastoAcumuladoRecompensas') IS NULL ALTER TABLE dbo.UsuariosSistema ADD GastoAcumuladoRecompensas decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_GastoRecompensas DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVinculada') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVinculada bit NOT NULL CONSTRAINT DF_UsuariosSistema_TarjetaVinculada DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaDemo') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaDemo nvarchar(30) NULL;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaDemoInicialProcesada') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaDemoInicialProcesada bit NOT NULL CONSTRAINT DF_UsuariosSistema_TarjetaDemoInicialProcesada DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','PinTarjetaHash') IS NULL ALTER TABLE dbo.UsuariosSistema ADD PinTarjetaHash nvarchar(max) NULL;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVencimientoMes') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVencimientoMes int NULL;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVencimientoAnio') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVencimientoAnio int NULL;
IF OBJECT_ID('dbo.JornadasEmpleados','U') IS NULL CREATE TABLE dbo.JornadasEmpleados (Id int IDENTITY PRIMARY KEY, UsuarioId int NOT NULL, NombreEmpleado nvarchar(60) NOT NULL, Inicio datetime2 NOT NULL, Fin datetime2 NULL, PagoPorHora decimal(18,2) NOT NULL DEFAULT 0);
IF OBJECT_ID('dbo.Ventas','U') IS NULL CREATE TABLE dbo.Ventas (Id int IDENTITY PRIMARY KEY, NombreCliente nvarchar(120) NOT NULL, AtendidoPor nvarchar(60) NOT NULL, Fecha datetime2 NOT NULL DEFAULT GETDATE(), Total decimal(18,2) NOT NULL);
IF OBJECT_ID('dbo.DetallesVenta','U') IS NULL CREATE TABLE dbo.DetallesVenta (Id int IDENTITY PRIMARY KEY, VentaId int NOT NULL, ProductoId int NOT NULL, ProductoNombre nvarchar(120) NOT NULL, Cantidad int NOT NULL, PrecioUnitario decimal(18,2) NOT NULL, Subtotal decimal(18,2) NOT NULL, CONSTRAINT FK_DetallesVenta_Ventas FOREIGN KEY(VentaId) REFERENCES dbo.Ventas(Id));
IF COL_LENGTH('dbo.Actividades','UsuarioId') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioId int NULL;
IF COL_LENGTH('dbo.Actividades','UsuarioNombre') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioNombre nvarchar(60) NOT NULL CONSTRAINT DF_Actividades_UsuarioNombre DEFAULT N'Historial anterior' WITH VALUES;
IF COL_LENGTH('dbo.Actividades','UsuarioRol') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioRol nvarchar(20) NOT NULL CONSTRAINT DF_Actividades_UsuarioRol DEFAULT N'Sistema' WITH VALUES;
IF COL_LENGTH('dbo.Ventas','UsuarioId') IS NULL ALTER TABLE dbo.Ventas ADD UsuarioId int NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividades_UsuarioId_Fecha' AND object_id = OBJECT_ID(N'dbo.Actividades')) CREATE INDEX IX_Actividades_UsuarioId_Fecha ON dbo.Actividades(UsuarioId,Fecha DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ventas_UsuarioId' AND object_id = OBJECT_ID(N'dbo.Ventas')) CREATE INDEX IX_Ventas_UsuarioId ON dbo.Ventas(UsuarioId);");
    var usuarios = db.UsuariosSistema;
    // Cuentas iniciales. Las contraseñas se almacenan únicamente como hashes.
    if (!await usuarios.AnyAsync(x => x.Rol == "Dueño" && x.Activo)) usuarios.Add(new PaginaWebOficial.Models.UsuarioSistema { NombreUsuario="isaias", Rol="Dueño", HashContrasena=Seguridad.Hash("isa1212") });

    var empleadosIniciales = new[]
    {
        new { Usuario = "steven", Clave = "ste3434", Nombre = "Steven Martínez", Correo = "steven.martinez@example.com", Telefono = "7000-0101" },
        new { Usuario = "antony", Clave = "ant6767", Nombre = "Antony Flores", Correo = "antony.flores@example.com", Telefono = "7000-0102" },
        new { Usuario = "daniel", Clave = "dan2026", Nombre = "Daniel Romero", Correo = "daniel.romero@example.com", Telefono = "7000-0103" },
        new { Usuario = "lucia", Clave = "luc2026", Nombre = "Lucía Méndez", Correo = "lucia.mendez@example.com", Telefono = "7000-0104" }
    };
    foreach (var empleadoInicial in empleadosIniciales)
    {
        if (!await usuarios.AnyAsync(x => x.NombreUsuario == empleadoInicial.Usuario))
            usuarios.Add(new PaginaWebOficial.Models.UsuarioSistema { NombreUsuario = empleadoInicial.Usuario, Rol = "Empleado", HashContrasena = Seguridad.Hash(empleadoInicial.Clave) });

        var ficha = await db.Empleados.FirstOrDefaultAsync(x => x.Nombre == empleadoInicial.Usuario || x.Nombre == empleadoInicial.Nombre);
        if (ficha == null)
            db.Empleados.Add(new PaginaWebOficial.Models.Empleado { Nombre = empleadoInicial.Nombre, Cargo = "Empleado", Correo = empleadoInicial.Correo, Telefono = empleadoInicial.Telefono });
        else
        {
            if (string.IsNullOrWhiteSpace(ficha.Correo)) ficha.Correo = empleadoInicial.Correo;
            if (string.IsNullOrWhiteSpace(ficha.Telefono)) ficha.Telefono = empleadoInicial.Telefono;
            if (ficha.Nombre == empleadoInicial.Usuario) ficha.Nombre = empleadoInicial.Nombre;
        }
    }

    var clientesIniciales = new[]
    {
        new { Usuario = "maria", Clave = "mar1234", Correo = "maria.garcia@example.com", Telefono = "7000-0201" },
        new { Usuario = "carlos", Clave = "car1234", Correo = "carlos.perez@example.com", Telefono = "7000-0202" },
        new { Usuario = "ana", Clave = "ana1234", Correo = "ana.lopez@example.com", Telefono = "7000-0203" },
        new { Usuario = "jose", Clave = "jos1234", Correo = "jose.ramirez@example.com", Telefono = "7000-0204" }
    };
    foreach (var clienteInicial in clientesIniciales)
    {
        if (!await usuarios.AnyAsync(x => x.NombreUsuario == clienteInicial.Usuario))
            usuarios.Add(new PaginaWebOficial.Models.UsuarioSistema { NombreUsuario = clienteInicial.Usuario, Rol = "Cliente", HashContrasena = Seguridad.Hash(clienteInicial.Clave) });

        var ficha = await db.Clientes.FirstOrDefaultAsync(x => x.Nombre == clienteInicial.Usuario);
        if (ficha == null)
            db.Clientes.Add(new PaginaWebOficial.Models.Cliente { Nombre = clienteInicial.Usuario, Correo = clienteInicial.Correo, Telefono = clienteInicial.Telefono });
        else
        {
            if (string.IsNullOrWhiteSpace(ficha.Correo)) ficha.Correo = clienteInicial.Correo;
            if (string.IsNullOrWhiteSpace(ficha.Telefono)) ficha.Telefono = clienteInicial.Telefono;
        }
    }

    await db.SaveChangesAsync(); // Persiste primero las cuentas nuevas para poder asignarles tarjetas demo.

    // Tarjetas y PIN ficticios para las cuentas de cliente de demostración.
    // No son tarjetas bancarias reales y no se conectan con ninguna entidad financiera.
    var tarjetasDemo = new[]
    {
        new { Usuario = "maria", Codigo = "DEMO-••••-••••-2001", Pin = "4821", Mes = 12, Anio = 2028 },
        new { Usuario = "carlos", Codigo = "DEMO-••••-••••-2002", Pin = "5932", Mes = 10, Anio = 2029 },
        new { Usuario = "ana", Codigo = "DEMO-••••-••••-2003", Pin = "6143", Mes = 8, Anio = 2028 },
        new { Usuario = "jose", Codigo = "DEMO-••••-••••-2004", Pin = "7254", Mes = 6, Anio = 2029 }
    };
    foreach (var tarjeta in tarjetasDemo)
    {
        var cuenta = await db.UsuariosSistema.FirstOrDefaultAsync(x => x.NombreUsuario == tarjeta.Usuario && x.Rol == "Cliente");
        if (cuenta != null && !cuenta.TarjetaDemoInicialProcesada)
        {
            cuenta.TarjetaDemoInicialProcesada = true;
            cuenta.TarjetaVinculada = true;
            cuenta.TarjetaDemo = tarjeta.Codigo;
            cuenta.PinTarjetaHash = Seguridad.Hash(tarjeta.Pin);
            cuenta.TarjetaVencimientoMes = tarjeta.Mes;
            cuenta.TarjetaVencimientoAnio = tarjeta.Anio;
        }
    }

    // Proveedores de ejemplo para probar el módulo de gestión.
    var proveedoresIniciales = new[]
    {
        new { Empresa = "Distribuidora Central", Contacto = "Laura Méndez", Correo = "laura.mendez@example.com", Telefono = "7000-0301" },
        new { Empresa = "Suministros El Faro", Contacto = "Carlos Pineda", Correo = "carlos.pineda@example.com", Telefono = "7000-0302" },
        new { Empresa = "Comercial La Unión", Contacto = "Ana Castillo", Correo = "ana.castillo@example.com", Telefono = "7000-0303" }
    };
    foreach (var proveedor in proveedoresIniciales)
        if (!await db.Proveedores.AnyAsync(x => x.Empresa == proveedor.Empresa))
            db.Proveedores.Add(new PaginaWebOficial.Models.Proveedor { Empresa = proveedor.Empresa, Contacto = proveedor.Contacto, Correo = proveedor.Correo, Telefono = proveedor.Telefono });

    var categoriasIniciales = new[]
    {
        new { Nombre = "Papelería", Descripcion = "Artículos de escritura, papel y organización." },
        new { Nombre = "Tecnología", Descripcion = "Accesorios y dispositivos electrónicos." },
        new { Nombre = "Oficina", Descripcion = "Insumos y accesorios para el espacio de trabajo." }
    };
    foreach (var categoria in categoriasIniciales)
        if (!await db.Categorias.AnyAsync(x => x.Nombre == categoria.Nombre))
            db.Categorias.Add(new PaginaWebOficial.Models.Categoria { Nombre = categoria.Nombre, Descripcion = categoria.Descripcion });

    var productosIniciales = new[]
    {
        new { Nombre = "Cuaderno profesional", Descripcion = "Papelería - Cuaderno de 100 hojas", Precio = 2.75m, Stock = 40 },
        new { Nombre = "Bolígrafo azul", Descripcion = "Papelería - Bolígrafo de tinta azul", Precio = 0.45m, Stock = 120 },
        new { Nombre = "Resaltador amarillo", Descripcion = "Papelería - Marcador resaltador", Precio = 0.85m, Stock = 60 },
        new { Nombre = "Resma de papel", Descripcion = "Papelería - Papel tamaño carta, 500 hojas", Precio = 5.50m, Stock = 25 },
        new { Nombre = "Memoria USB 32 GB", Descripcion = "Tecnología - Almacenamiento portátil", Precio = 7.99m, Stock = 18 },
        new { Nombre = "Mouse óptico", Descripcion = "Tecnología - Mouse USB", Precio = 6.50m, Stock = 22 },
        new { Nombre = "Teclado USB", Descripcion = "Tecnología - Teclado compacto", Precio = 12.90m, Stock = 15 },
        new { Nombre = "Audífonos con cable", Descripcion = "Tecnología - Audífonos con micrófono", Precio = 8.25m, Stock = 20 },
        new { Nombre = "Organizador de escritorio", Descripcion = "Oficina - Organizador multiuso", Precio = 4.75m, Stock = 30 },
        new { Nombre = "Grapadora mediana", Descripcion = "Oficina - Grapadora metálica", Precio = 3.80m, Stock = 24 }
    };
    foreach (var producto in productosIniciales)
        if (!await db.Productos.AnyAsync(x => x.Nombre == producto.Nombre))
            db.Productos.Add(new PaginaWebOficial.Models.Producto { Nombre = producto.Nombre, Descripcion = producto.Descripcion, Precio = producto.Precio, Stock = producto.Stock });

    await db.SaveChangesAsync();
}
catch (FileLoadException ex)
{
    app.Logger.LogCritical(
        ex,
        "No se pudo cargar el ensamblado {AssemblyFile}. HRESULT: {HResultCode}. Detalle: {Message}",
        ex.FileName ?? "No identificado",
        $"0x{ex.HResult:X8}",
        ex.Message);

    // No se oculta el error: se conserva la excepción original y su stack trace.
    throw;
}

app.Run();
