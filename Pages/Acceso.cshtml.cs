using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Services;
namespace PaginaWebOficial.Pages;
public class AccesoModel : PageModel
{
 private readonly AppDbContext db; public AccesoModel(AppDbContext d)=>db=d;
 [BindProperty] public string Rol {get;set;}="Dueño"; [BindProperty] public string Usuario {get;set;}=""; [BindProperty] public string Contrasena {get;set;}=""; public string? Error {get;set;} public bool RolSeleccionado {get;set;}
 public void OnGet(string? rol){ if(rol is "Dueño" or "Empleado" or "Cliente"){ Rol=rol; RolSeleccionado=true; } }
 public async Task<IActionResult> OnPostAsync(){ RolSeleccionado=true; var u=await db.UsuariosSistema.FirstOrDefaultAsync(x=>x.NombreUsuario==Usuario.Trim() && x.Rol==Rol && x.Activo); if(u==null || !Seguridad.Verificar(Contrasena,u.HashContrasena)){ Error="El nombre, la contraseña o el tipo de usuario no son correctos."; return Page(); }
 HttpContext.Session.SetInt32("UsuarioId",u.Id); HttpContext.Session.SetString("Usuario",u.NombreUsuario); HttpContext.Session.SetString("Rol",u.Rol);
 if(u.Rol=="Empleado"){ var jornadaAnterior=await db.JornadasEmpleados.Where(x=>x.UsuarioId==u.Id && x.Fin==null).ToListAsync(); foreach(var anterior in jornadaAnterior) anterior.Fin=DateTime.Now; var jornada=new PaginaWebOficial.Models.JornadaEmpleado{UsuarioId=u.Id,NombreEmpleado=u.NombreUsuario,Inicio=DateTime.Now,PagoPorHora=u.PagoPorHora}; db.JornadasEmpleados.Add(jornada); await db.SaveChangesAsync(); HttpContext.Session.SetInt32("JornadaId",jornada.Id); }
 return RedirectToPage("/Index"); }
}
