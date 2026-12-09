using System.ComponentModel.DataAnnotations;

namespace PaginaWebOficial.Models;

public class Cliente
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [StringLength(160), EmailAddress] public string Correo { get; set; } = "";
    [StringLength(30)] public string Telefono { get; set; } = "";
}

public class Producto
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [StringLength(500)] public string? Descripcion { get; set; }
    [Range(typeof(decimal), "0", "999999999")] public decimal Precio { get; set; }
    [Range(0, int.MaxValue)] public int Stock { get; set; }
}

public class Proveedor
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Empresa { get; set; } = "";
    [StringLength(120)] public string Contacto { get; set; } = "";
    [StringLength(160), EmailAddress] public string Correo { get; set; } = "";
    [StringLength(30)] public string Telefono { get; set; } = "";
}

public class Categoria
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [StringLength(500)] public string? Descripcion { get; set; }
}

public class Empleado
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [Required, StringLength(100)] public string Cargo { get; set; } = "";
    [StringLength(160), EmailAddress] public string Correo { get; set; } = "";
    [StringLength(30)] public string Telefono { get; set; } = "";
}

public class Actividad
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    [Required, StringLength(60)] public string Categoria { get; set; } = "";
    [Required, StringLength(80)] public string Accion { get; set; } = "";
    [Required] public string Detalle { get; set; } = "";
    public int? UsuarioId { get; set; }
    [Required, StringLength(60)] public string UsuarioNombre { get; set; } = "Historial anterior";
    [Required, StringLength(20)] public string UsuarioRol { get; set; } = "Sistema";
}


public class UsuarioSistema
{
    public int Id { get; set; }
    [Required, StringLength(60)] public string NombreUsuario { get; set; } = "";
    [Required, StringLength(20)] public string Rol { get; set; } = "";
    [Required] public string HashContrasena { get; set; } = "";
    public bool Activo { get; set; } = true;
    public decimal PagoPorHora { get; set; } = 0;
    // Billetera de demostración: no representa una cuenta bancaria real.
    public decimal SaldoCuenta { get; set; } = 0;
    public decimal SaldoRecompensas { get; set; } = 0;
    public decimal GastoAcumuladoRecompensas { get; set; } = 0;
    public bool TarjetaVinculada { get; set; } = false;
    public bool TarjetaDemoInicialProcesada { get; set; } = false;
    public string? TarjetaDemo { get; set; }
    public string? PinTarjetaHash { get; set; }
    public int? TarjetaVencimientoMes { get; set; }
    public int? TarjetaVencimientoAnio { get; set; }
    public DateTime Creado { get; set; } = DateTime.Now;
}

public class JornadaEmpleado
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    [Required] public string NombreEmpleado { get; set; } = "";
    public DateTime Inicio { get; set; }
    public DateTime? Fin { get; set; }
    public decimal PagoPorHora { get; set; }
}

public class Venta
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    [Required] public string NombreCliente { get; set; } = "";
    [Required] public string AtendidoPor { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public decimal Total { get; set; }
    public List<DetalleVenta> Detalles { get; set; } = new();
}

public class DetalleVenta
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int ProductoId { get; set; }
    [Required] public string ProductoNombre { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
