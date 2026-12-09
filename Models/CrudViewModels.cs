using System.ComponentModel.DataAnnotations;

namespace PaginaWebOficial.Models;

public class RegistroFormulario
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Escribe el nombre.")]
    [StringLength(150, ErrorMessage = "El nombre es demasiado largo.")]
    public string Nombre { get; set; } = "";
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public string? Descripcion { get; set; }
    public string? Contacto { get; set; }
    public string? Cargo { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "El precio debe ser igual o mayor que cero.")]
    public decimal? Precio { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Las existencias no pueden ser negativas.")]
    public int? Stock { get; set; }
}

public class RegistroFila
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public string? Descripcion { get; set; }
    public string? Contacto { get; set; }
    public string? Cargo { get; set; }
    public decimal? Precio { get; set; }
    public int? Stock { get; set; }
}
