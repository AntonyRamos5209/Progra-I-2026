using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PaginaWebOficial.Pages;

public class IndexModel : PageModel
{
    // La auditoría de apertura del Dashboard se realiza desde el filtro global.
    public void OnGet() { }

    // Registra pequeños controles de interfaz que no generan una navegación, como "Ir al principio".
    public IActionResult OnPostRegistrarAccion(string accion) => Content("OK");
}
