using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Models;

namespace PaginaWebOficial.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Actividad> Actividades => Set<Actividad>();
    public DbSet<UsuarioSistema> UsuariosSistema => Set<UsuarioSistema>();
    public DbSet<JornadaEmpleado> JornadasEmpleados => Set<JornadaEmpleado>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Correo).HasMaxLength(160).IsRequired();
            e.Property(x => x.Telefono).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Producto>(e =>
        {
            e.ToTable("Productos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Descripcion).HasMaxLength(500);
            e.Property(x => x.Precio).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Proveedor>(e =>
        {
            e.ToTable("Proveedores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Empresa).HasMaxLength(150).IsRequired();
            e.Property(x => x.Contacto).HasMaxLength(120).IsRequired();
            e.Property(x => x.Correo).HasMaxLength(160).IsRequired();
            e.Property(x => x.Telefono).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Categoria>(e =>
        {
            e.ToTable("Categorias");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            e.Property(x => x.Descripcion).HasMaxLength(500);
        });

        modelBuilder.Entity<Empleado>(e =>
        {
            e.ToTable("Empleados");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Cargo).HasMaxLength(100).IsRequired();
            e.Property(x => x.Correo).HasMaxLength(160).IsRequired();
            e.Property(x => x.Telefono).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<UsuarioSistema>(e => { e.ToTable("UsuariosSistema"); e.HasKey(x => x.Id); e.HasIndex(x => x.NombreUsuario).IsUnique(); e.Property(x => x.NombreUsuario).HasMaxLength(60).IsRequired(); e.Property(x => x.Rol).HasMaxLength(20).IsRequired(); e.Property(x => x.HashContrasena).IsRequired(); e.Property(x => x.PagoPorHora).HasPrecision(18,2);
            e.Property(x => x.SaldoCuenta).HasPrecision(18,2);
            e.Property(x => x.SaldoRecompensas).HasPrecision(18,2);
            e.Property(x => x.GastoAcumuladoRecompensas).HasPrecision(18,2);
            e.Property(x => x.TarjetaDemo).HasMaxLength(30);
            e.Property(x => x.TarjetaDemoInicialProcesada).HasDefaultValue(false);
            e.Property(x => x.PinTarjetaHash);
        });
        modelBuilder.Entity<JornadaEmpleado>(e => { e.ToTable("JornadasEmpleados"); e.HasKey(x => x.Id); e.Property(x => x.PagoPorHora).HasPrecision(18,2); });
        modelBuilder.Entity<Venta>(e => { e.ToTable("Ventas"); e.HasKey(x => x.Id); e.Property(x => x.Total).HasPrecision(18,2); e.HasIndex(x => x.UsuarioId); e.HasMany(x => x.Detalles).WithOne().HasForeignKey(x => x.VentaId); });
        modelBuilder.Entity<DetalleVenta>(e => { e.ToTable("DetallesVenta"); e.HasKey(x => x.Id); e.Property(x => x.PrecioUnitario).HasPrecision(18,2); e.Property(x => x.Subtotal).HasPrecision(18,2); });
        modelBuilder.Entity<Actividad>(e =>
        {
            e.ToTable("Actividades");
            e.HasKey(x => x.Id);
            e.Property(x => x.Categoria).HasMaxLength(60).IsRequired();
            e.Property(x => x.Accion).HasMaxLength(80).IsRequired();
            e.Property(x => x.Detalle).IsRequired();
            e.Property(x => x.UsuarioNombre).HasMaxLength(60).IsRequired();
            e.Property(x => x.UsuarioRol).HasMaxLength(20).IsRequired();
            e.Property(x => x.Fecha).HasDefaultValueSql("GETDATE()");
            e.HasIndex(x => x.Fecha);
            e.HasIndex(x => x.Categoria);
            e.HasIndex(x => new { x.UsuarioId, x.Fecha });
        });
    }
}
