using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;
namespace PaginaWebOficial.Pages.Tienda;
public class IndexModel : PageModel
{
    private readonly AppDbContext db;
    public IndexModel(AppDbContext context) => db = context;
    public List<Producto> Productos { get; set; } = new();
    public decimal SaldoCuenta { get; set; }
    public decimal SaldoRecompensas { get; set; }
    public async Task OnGetAsync()
    {
        Productos = await db.Productos.Where(x => x.Stock > 0).OrderBy(x => x.Nombre).ToListAsync();
        int? id = HttpContext.Session.GetInt32("UsuarioId");
        if (id.HasValue)
        {
            var cuenta = await db.UsuariosSistema.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id.Value && x.Rol == "Cliente");
            if (cuenta != null) { SaldoCuenta = cuenta.SaldoCuenta; SaldoRecompensas = cuenta.SaldoRecompensas; }
        }
    }
    public async Task<IActionResult> OnPostAgregarAsync(int id, int cantidad)
    {
        if (cantidad < 1) return BadRequest();
        var producto = await db.Productos.FindAsync(id);
        if (producto == null || producto.Stock < cantidad) return BadRequest("Existencias insuficientes");
        var cart = HttpContext.Session.GetString("Carrito") ?? "";
        var parts = cart.Split(',', StringSplitOptions.RemoveEmptyEntries).ToDictionary(x => int.Parse(x.Split(':')[0]), x => int.Parse(x.Split(':')[1]));
        parts[id] = parts.GetValueOrDefault(id) + cantidad;
        HttpContext.Session.SetString("Carrito", string.Join(",", parts.Select(x => $"{x.Key}:{x.Value}")));
        return RedirectToPage();
    }
}
