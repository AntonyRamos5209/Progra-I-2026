using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PaginaWebOficial.Pages;

public class ConversorModel : PageModel
{
    public static readonly Dictionary<string, decimal> Monedas = new()
    {
        ["USD"] = 1m, ["EUR"] = 0.92m, ["GBP"] = 0.78m, ["MXN"] = 18.0m,
        ["GTQ"] = 7.7m, ["COP"] = 4000m, ["CRC"] = 520m, ["JPY"] = 150m
    };

    public static readonly Dictionary<string, decimal> Longitudes = new()
    {
        ["mm"] = 0.001m, ["cm"] = 0.01m, ["m"] = 1m, ["km"] = 1000m,
        ["in"] = 0.0254m, ["ft"] = 0.3048m, ["yd"] = 0.9144m, ["mi"] = 1609.344m
    };

    [BindProperty] public decimal? Monto { get; set; }
    [BindProperty] public string? De { get; set; }
    [BindProperty] public string? Hacia { get; set; }
    public string Tipo { get; private set; } = "";
    public string? Resultado { get; private set; }
    public string? Error { get; private set; }

    // Las aperturas y las conversiones se registran mediante el filtro global.
    public void OnGet() { }

    public IActionResult OnPostMoneda()
    {
        Tipo = "moneda";
        if (!Monto.HasValue || Monto.Value < 0 || De is null || Hacia is null ||
            !Monedas.TryGetValue(De, out decimal origen) || !Monedas.TryGetValue(Hacia, out decimal destino))
        {
            Error = "Verifica la cantidad y las monedas seleccionadas.";
            return Page();
        }

        decimal resultado = Monto.Value / origen * destino;
        Resultado = $"{Monto.Value:0.####} {De} = {resultado:0.####} {Hacia}";
        return Page();
    }

    public IActionResult OnPostLongitud()
    {
        Tipo = "longitud";
        if (!Monto.HasValue || Monto.Value < 0 || De is null || Hacia is null ||
            !Longitudes.TryGetValue(De, out decimal origen) || !Longitudes.TryGetValue(Hacia, out decimal destino))
        {
            Error = "Verifica la cantidad y las unidades seleccionadas.";
            return Page();
        }

        decimal resultado = Monto.Value * origen / destino;
        Resultado = $"{Monto.Value:0.####} {De} = {resultado:0.####} {Hacia}";
        return Page();
    }
}
