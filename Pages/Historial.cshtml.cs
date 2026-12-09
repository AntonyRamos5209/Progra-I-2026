using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;

namespace PaginaWebOficial.Pages;

public class HistorialModel : PageModel
{
    private readonly AppDbContext _db;
    public HistorialModel(AppDbContext db) => _db = db;

    public List<Actividad> Items { get; private set; } = new();
    public List<string> Categorias { get; private set; } = new();
    public List<Venta> Compras { get; private set; } = new();
    public int Total { get; private set; }
    public string Filtro { get; private set; } = "Todos";
    public string Buscar { get; private set; } = "";
    public string UsuarioActual { get; private set; } = "";
    public string RolActual { get; private set; } = "";
    public bool EsDueno => RolActual == "Dueño";
    public bool EsEmpleado => RolActual == "Empleado";
    public bool EsCliente => RolActual == "Cliente";

    public async Task OnGetAsync(string? cat, string? q)
    {
        UsuarioActual = HttpContext.Session.GetString("Usuario") ?? "Usuario";
        RolActual = HttpContext.Session.GetString("Rol") ?? "";
        int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");
        Buscar = (q ?? "").Trim();
        if (Buscar.Length > 100) Buscar = Buscar[..100];

        // Primero se limita la consulta por permisos; nunca se busca sobre datos
        // ajenos a la cuenta del cliente o del empleado.
        IQueryable<Actividad> consulta = _db.Actividades.AsNoTracking();
        if (EsEmpleado)
        {
            consulta = usuarioId.HasValue
                ? consulta.Where(x => x.UsuarioId == usuarioId.Value || x.Categoria == "Ventas")
                : consulta.Where(x => (x.UsuarioNombre == UsuarioActual && x.UsuarioRol == "Empleado") || x.Categoria == "Ventas");
        }
        else if (EsCliente)
        {
            consulta = usuarioId.HasValue
                ? consulta.Where(x => x.UsuarioId == usuarioId.Value || (x.UsuarioId == null && x.UsuarioNombre == UsuarioActual && x.UsuarioRol == "Cliente"))
                : consulta.Where(x => x.UsuarioNombre == UsuarioActual && x.UsuarioRol == "Cliente");
        }

        Categorias = await consulta.Select(x => x.Categoria).Distinct().OrderBy(x => x).ToListAsync();

        if (!string.IsNullOrWhiteSpace(Buscar))
        {
            string texto = Buscar;
            consulta = consulta.Where(x => x.UsuarioNombre.Contains(texto) ||
                                           x.Categoria.Contains(texto) ||
                                           x.Accion.Contains(texto) ||
                                           x.Detalle.Contains(texto));
        }

        // Total cuenta todas las actividades coincidentes con la búsqueda,
        // antes de aplicar el filtro de categoría.
        Total = await consulta.CountAsync();
        Filtro = !string.IsNullOrWhiteSpace(cat) && (cat == "Todos" || Categorias.Contains(cat)) ? cat : "Todos";
        if (Filtro != "Todos") consulta = consulta.Where(x => x.Categoria == Filtro);

        Items = await consulta.OrderByDescending(x => x.Fecha).ThenByDescending(x => x.Id).Take(500).ToListAsync();

        IQueryable<Venta> ventas = _db.Ventas.AsNoTracking().Include(x => x.Detalles);
        if (EsCliente)
        {
            ventas = usuarioId.HasValue
                ? ventas.Where(x => x.UsuarioId == usuarioId.Value || (x.UsuarioId == null && x.NombreCliente == UsuarioActual))
                : ventas.Where(x => x.NombreCliente == UsuarioActual);
        }

        if (!string.IsNullOrWhiteSpace(Buscar))
        {
            string texto = Buscar;
            ventas = ventas.Where(x => x.NombreCliente.Contains(texto) ||
                                       x.AtendidoPor.Contains(texto) ||
                                       x.Detalles.Any(d => d.ProductoNombre.Contains(texto)));
        }

        Compras = await ventas.OrderByDescending(x => x.Fecha).ThenByDescending(x => x.Id).Take(500).ToListAsync();
    }

    public async Task<IActionResult> OnPostLimpiarAsync()
    {
        if (HttpContext.Session.GetString("Rol") != "Dueño") return Forbid();
        var registros = await _db.Actividades.ToListAsync();
        _db.Actividades.RemoveRange(registros);
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }
}
