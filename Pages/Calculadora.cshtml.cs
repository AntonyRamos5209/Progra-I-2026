using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PaginaWebOficial.Pages;

public class CalculadoraModel : PageModel
{
    [BindProperty] public double? A { get; set; }
    [BindProperty] public double? B { get; set; }
    public string? Resultado { get; set; }
    public bool HayError { get; set; }

    // La apertura y cada operación se registran mediante AuditoriaRazorPageFilter.
    public void OnGet() { }
    public void OnGetLimpiar() { }

    public IActionResult OnPost(string op)
    {
        if (!A.HasValue || !B.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Ingresa los dos números.");
            return Page();
        }

        if (op is not ("suma" or "resta" or "mult" or "div" or "pot" or "mod"))
        {
            HayError = true;
            Resultado = "Error: selecciona una operación válida.";
            return Page();
        }

        double a = A.Value;
        double b = B.Value;
        string simbolo = op switch
        {
            "suma" => "+", "resta" => "−", "mult" => "×",
            "div" => "÷", "pot" => "^", _ => "mod"
        };
        string expresion = $"{a.ToString(CultureInfo.InvariantCulture)} {simbolo} {b.ToString(CultureInfo.InvariantCulture)}";

        if ((op == "div" || op == "mod") && b == 0)
        {
            HayError = true;
            Resultado = "Error: no se puede dividir entre cero.";
            return Page();
        }

        double r = op switch
        {
            "suma" => a + b,
            "resta" => a - b,
            "mult" => a * b,
            "div" => a / b,
            "pot" => Math.Pow(a, b),
            "mod" => a % b,
            _ => double.NaN
        };

        if (!double.IsFinite(r))
        {
            HayError = true;
            Resultado = "Error: el resultado no es un número válido.";
            return Page();
        }

        Resultado = $"{expresion} = {Math.Round(r, 10).ToString("G12", CultureInfo.InvariantCulture)}";
        return Page();
    }
}
