using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;
using PaginaWebOficial.Services;

namespace PaginaWebOficial.Pages.Cuenta;

public class IndexModel : PageModel
{
    private readonly AppDbContext db;
    public IndexModel(AppDbContext context) => db = context;

    public UsuarioSistema? Cuenta { get; private set; }
    public string? Mensaje { get; set; }
    public string? Error { get; set; }

    [BindProperty] public string NumeroTarjetaDemo { get; set; } = "";
    [BindProperty] public string Pin { get; set; } = "";
    [BindProperty] public int MesVencimiento { get; set; }
    [BindProperty] public int AnioVencimiento { get; set; }
    [BindProperty] public decimal Monto { get; set; }
    [BindProperty] public string PinConfirmacion { get; set; } = "";

    public async Task<IActionResult> OnGetAsync(string? mensaje = null)
    {
        if (!EsCliente()) return Forbid();
        Mensaje = mensaje;
        await CargarCuenta();
        return Page();
    }

    public async Task<IActionResult> OnPostVincularAsync()
    {
        if (!EsCliente()) return Forbid();
        await CargarCuenta();
        if (Cuenta == null) return NotFound();
        if (NumeroTarjetaDemo.Length != 16 || !NumeroTarjetaDemo.All(char.IsDigit))
        {
            Error = "Para esta demostración escribe un número ficticio de 16 dígitos. No uses una tarjeta bancaria real.";
            return Page();
        }
        if (Pin.Length is < 4 or > 6 || !Pin.All(char.IsDigit))
        {
            Error = "El PIN de demostración debe contener entre 4 y 6 números.";
            return Page();
        }
        var ahora = DateTime.Today;
        if (MesVencimiento is < 1 or > 12 || AnioVencimiento < ahora.Year ||
            (AnioVencimiento == ahora.Year && MesVencimiento < ahora.Month))
        {
            Error = "La fecha de vencimiento no es válida o ya venció.";
            return Page();
        }

        Cuenta.TarjetaDemo = "DEMO-••••-••••-" + NumeroTarjetaDemo[^4..];
        Cuenta.PinTarjetaHash = Seguridad.Hash(Pin);
        Cuenta.TarjetaVencimientoMes = MesVencimiento;
        Cuenta.TarjetaVencimientoAnio = AnioVencimiento;
        Cuenta.TarjetaVinculada = true;
        Cuenta.TarjetaDemoInicialProcesada = true;
        await db.SaveChangesAsync();
        Registrar("Tarjeta demo vinculada", $"Se vinculó la tarjeta de demostración {Cuenta.TarjetaDemo}.");
        await db.SaveChangesAsync();
        return RedirectToPage(new { mensaje = "Tarjeta de demostración vinculada correctamente." });
    }

    public async Task<IActionResult> OnPostDesvincularAsync()
    {
        if (!EsCliente()) return Forbid();
        await CargarCuenta();
        if (Cuenta == null) return NotFound();
        Cuenta.TarjetaVinculada = false;
        Cuenta.TarjetaDemoInicialProcesada = true;
        Cuenta.TarjetaDemo = null;
        Cuenta.PinTarjetaHash = null;
        Cuenta.TarjetaVencimientoMes = null;
        Cuenta.TarjetaVencimientoAnio = null;
        await db.SaveChangesAsync();
        Registrar("Tarjeta demo desvinculada", "El cliente desvinculó su tarjeta de demostración.");
        await db.SaveChangesAsync();
        return RedirectToPage(new { mensaje = "Tarjeta desvinculada. El saldo guardado se conserva." });
    }

    public async Task<IActionResult> OnPostIngresarDineroAsync()
    {
        if (!EsCliente()) return Forbid();
        await CargarCuenta();
        if (Cuenta == null) return NotFound();
        if (!Cuenta.TarjetaVinculada || string.IsNullOrWhiteSpace(Cuenta.PinTarjetaHash))
        {
            Error = "Primero debes vincular una tarjeta de demostración.";
            return Page();
        }
        if (!Seguridad.Verificar(PinConfirmacion, Cuenta.PinTarjetaHash))
        {
            Error = "El PIN es incorrecto. No se agregó dinero.";
            return Page();
        }
        if (Monto <= 0 || Monto > 10000)
        {
            Error = "Ingresa un monto mayor que $0 y no superior a $10,000.";
            return Page();
        }

        Cuenta.SaldoCuenta += decimal.Round(Monto, 2);
        Registrar("Saldo recargado", $"Se agregaron ${Monto:0.00} al saldo de la cuenta de demostración.");
        await db.SaveChangesAsync();
        return RedirectToPage(new { mensaje = $"Se agregaron ${Monto:0.00} a tu saldo de demostración." });
    }

    private bool EsCliente() => HttpContext.Session.GetString("Rol") == "Cliente" && HttpContext.Session.GetInt32("UsuarioId").HasValue;

    private async Task CargarCuenta()
    {
        int id = HttpContext.Session.GetInt32("UsuarioId") ?? 0;
        Cuenta = await db.UsuariosSistema.FirstOrDefaultAsync(x => x.Id == id && x.Rol == "Cliente" && x.Activo);
    }

    private void Registrar(string accion, string detalle)
    {
        if (Cuenta == null) return;
        db.Actividades.Add(new Actividad
        {
            Fecha = DateTime.Now,
            Categoria = "Cuenta cliente",
            Accion = accion,
            Detalle = detalle,
            UsuarioId = Cuenta.Id,
            UsuarioNombre = Cuenta.NombreUsuario,
            UsuarioRol = "Cliente"
        });
    }
}
