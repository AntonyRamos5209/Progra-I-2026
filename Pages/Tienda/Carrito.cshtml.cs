using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;

namespace PaginaWebOficial.Pages.Tienda;

public class CarritoModel : PageModel
{
    private readonly AppDbContext db;
    public CarritoModel(AppDbContext context) => db = context;

    public List<(Producto Producto, int Cantidad)> Items { get; set; } = new();
    public decimal Total => Items.Sum(x => x.Producto.Precio * x.Cantidad);
    public string? ErrorCompra { get; set; }

    public async Task OnGetAsync() => await Cargar();

    private async Task Cargar()
    {
        Items.Clear();
        var carrito = HttpContext.Session.GetString("Carrito") ?? "";
        foreach (var registro in carrito.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var partes = registro.Split(':');
            if (partes.Length != 2 || !int.TryParse(partes[0], out int id) || !int.TryParse(partes[1], out int cantidad) || cantidad < 1)
                continue;
            var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (producto != null) Items.Add((producto, cantidad));
        }
    }

    public async Task<IActionResult> OnPostComprarAsync()
    {
        await Cargar();
        return await Finalizar(Items);
    }

    public async Task<IActionResult> OnPostComprarUnoAsync(int id, int cantidad)
    {
        if (cantidad < 1) return BadRequest();
        var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (producto == null) return NotFound();
        Items = new() { (producto, cantidad) };
        return await Finalizar(Items);
    }

    private async Task<IActionResult> Finalizar(List<(Producto Producto, int Cantidad)> lista)
    {
        if (HttpContext.Session.GetString("Rol") != "Cliente") return Forbid();
        if (lista.Count == 0) { ErrorCompra = "El carrito está vacío."; return Page(); }
        if (lista.Any(x => x.Cantidad < 1)) { ErrorCompra = "La cantidad indicada no es válida."; return Page(); }

        int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");
        if (!usuarioId.HasValue) return RedirectToPage("/Acceso");

        await using var transaccion = await db.Database.BeginTransactionAsync();
        var cuenta = await db.UsuariosSistema.FirstOrDefaultAsync(x => x.Id == usuarioId.Value && x.Rol == "Cliente" && x.Activo);
        if (cuenta == null) return Forbid();

        var lineas = new List<(Producto Producto, int Cantidad)>();
        foreach (var item in lista)
        {
            var productoActual = await db.Productos.FirstOrDefaultAsync(x => x.Id == item.Producto.Id);
            if (productoActual == null || productoActual.Stock < item.Cantidad)
            {
                await transaccion.RollbackAsync();
                ErrorCompra = $"No hay existencias suficientes de {item.Producto.Nombre}.";
                return Page();
            }
            lineas.Add((productoActual, item.Cantidad));
        }

        decimal total = lineas.Sum(x => x.Producto.Precio * x.Cantidad);
        if (cuenta.SaldoCuenta <= 0 || cuenta.SaldoCuenta < total)
        {
            await transaccion.RollbackAsync();
            ErrorCompra = $"Saldo insuficiente. Tu saldo es ${cuenta.SaldoCuenta:0.00} y necesitas ${total:0.00}. Ingresa dinero en la sección Mi cuenta.";
            return Page();
        }

        decimal gastoAnterior = cuenta.GastoAcumuladoRecompensas;
        decimal gastoNuevo = gastoAnterior + total;
        int bloquesAnteriores = (int)decimal.Floor(gastoAnterior / 400m);
        int bloquesNuevos = (int)decimal.Floor(gastoNuevo / 400m);
        decimal recompensa = (bloquesNuevos - bloquesAnteriores) * 8m; // 2% de cada bloque completo de $400.

        cuenta.SaldoCuenta -= total;
        cuenta.GastoAcumuladoRecompensas = gastoNuevo;
        cuenta.SaldoRecompensas += recompensa;

        var nombre = cuenta.NombreUsuario;
        var venta = new Venta
        {
            UsuarioId = cuenta.Id,
            NombreCliente = nombre,
            AtendidoPor = "Tienda web",
            Fecha = DateTime.Now,
            Total = total
        };

        foreach (var item in lineas)
        {
            item.Producto.Stock -= item.Cantidad;
            venta.Detalles.Add(new DetalleVenta
            {
                ProductoId = item.Producto.Id,
                ProductoNombre = item.Producto.Nombre,
                Cantidad = item.Cantidad,
                PrecioUnitario = item.Producto.Precio,
                Subtotal = item.Producto.Precio * item.Cantidad
            });
        }

        db.Ventas.Add(venta);
        db.Actividades.Add(new Actividad
        {
            Fecha = DateTime.Now,
            Categoria = "Ventas",
            Accion = "Compra registrada",
            Detalle = $"Cliente: {nombre}; productos: {string.Join("; ", lineas.Select(x => $"{x.Producto.Nombre} x{x.Cantidad}"))}; total: ${total:0.00}; saldo restante: ${cuenta.SaldoCuenta:0.00}; recompensa: ${recompensa:0.00}",
            UsuarioId = cuenta.Id,
            UsuarioNombre = nombre,
            UsuarioRol = "Cliente"
        });

        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        HttpContext.Session.Remove("Carrito");
        return RedirectToPage("/Tienda/Carrito", new { ok = true, recompensa = recompensa.ToString("0.00") });
    }

}
