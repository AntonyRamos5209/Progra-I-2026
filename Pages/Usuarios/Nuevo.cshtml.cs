using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;
using PaginaWebOficial.Services;

namespace PaginaWebOficial.Pages.Usuarios;

public class NuevoModel : PageModel
{
    private readonly AppDbContext db;

    public NuevoModel(AppDbContext context) => db = context;

    [BindProperty] public string Rol { get; set; } = "Empleado";
    [BindProperty] public string Usuario { get; set; } = "";
    [BindProperty] public string Contrasena { get; set; } = "";
    [BindProperty] public string UsuarioDuenoActual { get; set; } = "";
    [BindProperty] public string ContrasenaDuenoActual { get; set; } = "";

    public string? Mensaje { get; set; }
    public bool RolSeleccionado { get; set; }

    public void OnGet(string? rol)
    {
        if (rol is "Empleado" or "Cliente" or "Dueño")
        {
            Rol = rol;
            RolSeleccionado = true;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        RolSeleccionado = true;

        if (Rol is not ("Empleado" or "Cliente" or "Dueño"))
        {
            Mensaje = "Selecciona un tipo de usuario válido.";
            return Page();
        }

        if (Usuario.Trim().Length < 3 || Contrasena.Length < 4)
        {
            Mensaje = "El usuario debe tener al menos 3 caracteres y la contraseña 4.";
            return Page();
        }

        string nombreUsuario = Usuario.Trim();
        if (await db.UsuariosSistema.AnyAsync(x => x.NombreUsuario == nombreUsuario))
        {
            Mensaje = "Ese nombre de usuario ya existe.";
            return Page();
        }

        if (Rol == "Dueño")
        {
            // No es necesario iniciar sesión como dueño: se valida directamente
            // el nombre y la contraseña de la cuenta Dueño que está registrada.
            string nombreDuenoActual = UsuarioDuenoActual.Trim();
            var duenoActual = await db.UsuariosSistema
                .FirstOrDefaultAsync(x => x.NombreUsuario == nombreDuenoActual && x.Rol == "Dueño" && x.Activo);

            if (duenoActual == null || !Seguridad.Verificar(ContrasenaDuenoActual, duenoActual.HashContrasena))
            {
                Mensaje = "El nombre de usuario o la contraseña del dueño actual son incorrectos. No se realizaron cambios.";
                return Page();
            }

            // La transacción garantiza que nunca quede el sistema sin dueño por un fallo intermedio.
            await using var transaccion = await db.Database.BeginTransactionAsync();
            try
            {
                var nuevoDueno = new UsuarioSistema
                {
                    NombreUsuario = nombreUsuario,
                    Rol = "Dueño",
                    HashContrasena = Seguridad.Hash(Contrasena),
                    Activo = true
                };

                // Se elimina la cuenta del dueño anterior y cualquier otra cuenta antigua con ese rol.
                var duenosAnteriores = await db.UsuariosSistema
                    .Where(x => x.Rol == "Dueño")
                    .ToListAsync();
                db.UsuariosSistema.RemoveRange(duenosAnteriores);
                db.UsuariosSistema.Add(nuevoDueno);

                await db.SaveChangesAsync();
                await transaccion.CommitAsync();

                // La sesión actual pasa a pertenecer al nuevo dueño.
                HttpContext.Session.SetInt32("UsuarioId", nuevoDueno.Id);
                HttpContext.Session.SetString("Usuario", nuevoDueno.NombreUsuario);
                HttpContext.Session.SetString("Rol", "Dueño");
                HttpContext.Session.Remove("JornadaId");

                return RedirectToPage("/Index");
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();
                Mensaje = "No se pudo reemplazar al dueño. Comprueba que el nuevo nombre de usuario esté disponible.";
                return Page();
            }
        }

        // Los empleados y clientes pueden registrarse sin modificar la cuenta del dueño.
        db.UsuariosSistema.Add(new UsuarioSistema
        {
            NombreUsuario = nombreUsuario,
            Rol = Rol,
            HashContrasena = Seguridad.Hash(Contrasena)
        });

        if (Rol == "Empleado")
        {
            db.Empleados.Add(new Empleado
            {
                Nombre = nombreUsuario,
                Cargo = "Empleado",
                Correo = "",
                Telefono = ""
            });
        }
        else
        {
            db.Clientes.Add(new Cliente
            {
                Nombre = nombreUsuario,
                Correo = "",
                Telefono = ""
            });
        }

        await db.SaveChangesAsync();
        Mensaje = "Usuario creado correctamente. Ya puede iniciar sesión.";
        Usuario = "";
        Contrasena = "";
        ContrasenaDuenoActual = "";
        UsuarioDuenoActual = "";
        return Page();
    }
}
