using PaginaWebOficial.Data;
using PaginaWebOficial.Models;

namespace PaginaWebOficial.Services;

/// <summary>Guarda cada acción junto al usuario y rol que la realizó.</summary>
public class RegistroHistorial
{
    private readonly AppDbContext _db;

    public RegistroHistorial(AppDbContext db) => _db = db;

    public async Task RegistrarAsync(
        string categoria,
        string accion,
        string detalle,
        int? usuarioId,
        string usuarioNombre,
        string usuarioRol)
    {
        _db.Actividades.Add(new Actividad
        {
            Fecha = DateTime.Now,
            Categoria = categoria,
            Accion = accion,
            Detalle = detalle,
            UsuarioId = usuarioId,
            UsuarioNombre = Limitar(usuarioNombre, 60),
            UsuarioRol = Limitar(usuarioRol, 20)
        });

        await _db.SaveChangesAsync();
    }

    private static string Limitar(string? valor, int maximo)
    {
        var texto = string.IsNullOrWhiteSpace(valor) ? "Invitado" : valor.Trim();
        return texto.Length <= maximo ? texto : texto[..maximo];
    }
}
