/*
  Base de datos: PaginaWebOficial
  Motor: SQL Server / SQL Server LocalDB
  Ejecutar este archivo completo desde SQL Server Management Studio.
*/

IF DB_ID(N'PaginaWebOficial') IS NULL
BEGIN
    CREATE DATABASE PaginaWebOficial;
END;
GO

USE PaginaWebOficial;
GO

IF OBJECT_ID(N'dbo.Clientes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clientes
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Correo NVARCHAR(160) NOT NULL CONSTRAINT DF_Clientes_Correo DEFAULT N'',
        Telefono NVARCHAR(30) NOT NULL CONSTRAINT DF_Clientes_Telefono DEFAULT N''
    );
END;
GO

IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Productos
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Productos PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Descripcion NVARCHAR(500) NULL,
        Precio DECIMAL(18,2) NOT NULL CONSTRAINT DF_Productos_Precio DEFAULT 0,
        Stock INT NOT NULL CONSTRAINT DF_Productos_Stock DEFAULT 0,
        CONSTRAINT CK_Productos_Precio CHECK (Precio >= 0),
        CONSTRAINT CK_Productos_Stock CHECK (Stock >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.Proveedores', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Proveedores
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Proveedores PRIMARY KEY,
        Empresa NVARCHAR(150) NOT NULL,
        Contacto NVARCHAR(120) NOT NULL CONSTRAINT DF_Proveedores_Contacto DEFAULT N'',
        Correo NVARCHAR(160) NOT NULL CONSTRAINT DF_Proveedores_Correo DEFAULT N'',
        Telefono NVARCHAR(30) NOT NULL CONSTRAINT DF_Proveedores_Telefono DEFAULT N''
    );
END;
GO

IF OBJECT_ID(N'dbo.Categorias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categorias
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categorias PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        Descripcion NVARCHAR(500) NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.Empleados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Empleados
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Empleados PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Cargo NVARCHAR(100) NOT NULL,
        Correo NVARCHAR(160) NOT NULL CONSTRAINT DF_Empleados_Correo DEFAULT N'',
        Telefono NVARCHAR(30) NOT NULL CONSTRAINT DF_Empleados_Telefono DEFAULT N''
    );
END;
GO

IF OBJECT_ID(N'dbo.Actividades', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Actividades
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Actividades PRIMARY KEY,
        Fecha DATETIME2 NOT NULL CONSTRAINT DF_Actividades_Fecha DEFAULT GETDATE(),
        Categoria NVARCHAR(60) NOT NULL,
        Accion NVARCHAR(80) NOT NULL,
        Detalle NVARCHAR(MAX) NOT NULL,
        UsuarioId INT NULL,
        UsuarioNombre NVARCHAR(60) NOT NULL CONSTRAINT DF_Actividades_UsuarioNombre DEFAULT N'Historial anterior',
        UsuarioRol NVARCHAR(20) NOT NULL CONSTRAINT DF_Actividades_UsuarioRol DEFAULT N'Sistema'
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividades_Fecha' AND object_id = OBJECT_ID(N'dbo.Actividades'))
    CREATE INDEX IX_Actividades_Fecha ON dbo.Actividades(Fecha DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividades_Categoria' AND object_id = OBJECT_ID(N'dbo.Actividades'))
    CREATE INDEX IX_Actividades_Categoria ON dbo.Actividades(Categoria);
GO

PRINT N'La base de datos PaginaWebOficial y sus tablas están listas.';
GO


/* Tablas de acceso por roles, jornadas laborales y ventas */
IF OBJECT_ID('dbo.UsuariosSistema','U') IS NULL
CREATE TABLE dbo.UsuariosSistema (
 Id int IDENTITY(1,1) PRIMARY KEY,
 NombreUsuario nvarchar(60) NOT NULL UNIQUE,
 Rol nvarchar(20) NOT NULL,
 HashContrasena nvarchar(max) NOT NULL,
 Activo bit NOT NULL CONSTRAINT DF_UsuariosSistema_Activo DEFAULT 1,
 Creado datetime2 NOT NULL CONSTRAINT DF_UsuariosSistema_Creado DEFAULT GETDATE(),
 PagoPorHora decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_PagoPorHora DEFAULT 0
);
IF COL_LENGTH('dbo.UsuariosSistema','PagoPorHora') IS NULL
 ALTER TABLE dbo.UsuariosSistema ADD PagoPorHora decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_PagoPorHora_2 DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','SaldoCuenta') IS NULL ALTER TABLE dbo.UsuariosSistema ADD SaldoCuenta decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_SaldoCuenta DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','SaldoRecompensas') IS NULL ALTER TABLE dbo.UsuariosSistema ADD SaldoRecompensas decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_SaldoRecompensas DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','GastoAcumuladoRecompensas') IS NULL ALTER TABLE dbo.UsuariosSistema ADD GastoAcumuladoRecompensas decimal(18,2) NOT NULL CONSTRAINT DF_UsuariosSistema_GastoRecompensas DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVinculada') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVinculada bit NOT NULL CONSTRAINT DF_UsuariosSistema_TarjetaVinculada DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaDemoInicialProcesada') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaDemoInicialProcesada bit NOT NULL CONSTRAINT DF_UsuariosSistema_TarjetaDemoInicialProcesada DEFAULT 0;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaDemo') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaDemo nvarchar(30) NULL;
IF COL_LENGTH('dbo.UsuariosSistema','PinTarjetaHash') IS NULL ALTER TABLE dbo.UsuariosSistema ADD PinTarjetaHash nvarchar(max) NULL;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVencimientoMes') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVencimientoMes int NULL;
IF COL_LENGTH('dbo.UsuariosSistema','TarjetaVencimientoAnio') IS NULL ALTER TABLE dbo.UsuariosSistema ADD TarjetaVencimientoAnio int NULL;
IF OBJECT_ID('dbo.JornadasEmpleados','U') IS NULL
CREATE TABLE dbo.JornadasEmpleados (
 Id int IDENTITY(1,1) PRIMARY KEY, UsuarioId int NOT NULL,
 NombreEmpleado nvarchar(60) NOT NULL, Inicio datetime2 NOT NULL,
 Fin datetime2 NULL, PagoPorHora decimal(18,2) NOT NULL DEFAULT 0
);
IF OBJECT_ID('dbo.Ventas','U') IS NULL
CREATE TABLE dbo.Ventas (
 Id int IDENTITY(1,1) PRIMARY KEY, UsuarioId int NULL, NombreCliente nvarchar(120) NOT NULL,
 AtendidoPor nvarchar(60) NOT NULL, Fecha datetime2 NOT NULL DEFAULT GETDATE(),
 Total decimal(18,2) NOT NULL
);
IF OBJECT_ID('dbo.DetallesVenta','U') IS NULL
CREATE TABLE dbo.DetallesVenta (
 Id int IDENTITY(1,1) PRIMARY KEY, VentaId int NOT NULL,
 ProductoId int NOT NULL, ProductoNombre nvarchar(120) NOT NULL,
 Cantidad int NOT NULL, PrecioUnitario decimal(18,2) NOT NULL,
 Subtotal decimal(18,2) NOT NULL,
 CONSTRAINT FK_DetallesVenta_Ventas FOREIGN KEY(VentaId) REFERENCES dbo.Ventas(Id)
);

-- Compatibilidad con bases de datos creadas por versiones anteriores.
IF COL_LENGTH('dbo.Actividades','UsuarioId') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioId int NULL;
IF COL_LENGTH('dbo.Actividades','UsuarioNombre') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioNombre nvarchar(60) NOT NULL CONSTRAINT DF_Actividades_UsuarioNombre_2 DEFAULT N'Historial anterior' WITH VALUES;
IF COL_LENGTH('dbo.Actividades','UsuarioRol') IS NULL ALTER TABLE dbo.Actividades ADD UsuarioRol nvarchar(20) NOT NULL CONSTRAINT DF_Actividades_UsuarioRol_2 DEFAULT N'Sistema' WITH VALUES;
IF COL_LENGTH('dbo.Ventas','UsuarioId') IS NULL ALTER TABLE dbo.Ventas ADD UsuarioId int NULL;

-- Índices para consultar el historial separado por usuario y las compras de cada cliente.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividades_UsuarioId_Fecha' AND object_id = OBJECT_ID(N'dbo.Actividades'))
    CREATE INDEX IX_Actividades_UsuarioId_Fecha ON dbo.Actividades(UsuarioId, Fecha DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ventas_UsuarioId' AND object_id = OBJECT_ID(N'dbo.Ventas'))
    CREATE INDEX IX_Ventas_UsuarioId ON dbo.Ventas(UsuarioId);
GO


/* Datos iniciales de ejemplo. Se insertan solo cuando no existen. */
IF NOT EXISTS (SELECT 1 FROM dbo.Proveedores WHERE Empresa = N'Distribuidora Central')
    INSERT dbo.Proveedores(Empresa, Contacto, Correo, Telefono) VALUES (N'Distribuidora Central', N'Laura Méndez', N'laura.mendez@example.com', N'7000-0301');
IF NOT EXISTS (SELECT 1 FROM dbo.Proveedores WHERE Empresa = N'Suministros El Faro')
    INSERT dbo.Proveedores(Empresa, Contacto, Correo, Telefono) VALUES (N'Suministros El Faro', N'Carlos Pineda', N'carlos.pineda@example.com', N'7000-0302');
IF NOT EXISTS (SELECT 1 FROM dbo.Proveedores WHERE Empresa = N'Comercial La Unión')
    INSERT dbo.Proveedores(Empresa, Contacto, Correo, Telefono) VALUES (N'Comercial La Unión', N'Ana Castillo', N'ana.castillo@example.com', N'7000-0303');

IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Papelería') INSERT dbo.Categorias(Nombre, Descripcion) VALUES (N'Papelería', N'Artículos de escritura, papel y organización.');
IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Tecnología') INSERT dbo.Categorias(Nombre, Descripcion) VALUES (N'Tecnología', N'Accesorios y dispositivos electrónicos.');
IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Oficina') INSERT dbo.Categorias(Nombre, Descripcion) VALUES (N'Oficina', N'Insumos y accesorios para el espacio de trabajo.');

IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Cuaderno profesional') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Cuaderno profesional', N'Papelería - Cuaderno de 100 hojas', 2.75, 40);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Bolígrafo azul') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Bolígrafo azul', N'Papelería - Bolígrafo de tinta azul', 0.45, 120);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Resaltador amarillo') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Resaltador amarillo', N'Papelería - Marcador resaltador', 0.85, 60);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Resma de papel') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Resma de papel', N'Papelería - Papel tamaño carta, 500 hojas', 5.50, 25);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Memoria USB 32 GB') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Memoria USB 32 GB', N'Tecnología - Almacenamiento portátil', 7.99, 18);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Mouse óptico') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Mouse óptico', N'Tecnología - Mouse USB', 6.50, 22);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Teclado USB') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Teclado USB', N'Tecnología - Teclado compacto', 12.90, 15);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Audífonos con cable') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Audífonos con cable', N'Tecnología - Audífonos con micrófono', 8.25, 20);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Organizador de escritorio') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Organizador de escritorio', N'Oficina - Organizador multiuso', 4.75, 30);
IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = N'Grapadora mediana') INSERT dbo.Productos(Nombre, Descripcion, Precio, Stock) VALUES (N'Grapadora mediana', N'Oficina - Grapadora metálica', 3.80, 24);
GO
