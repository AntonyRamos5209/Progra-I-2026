using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using PaginaWebOficial.Services;
using PaginaWebOficial.Pages;

namespace PaginaWebOficial.Filters;

/// <summary>
/// Registra en SQL Server cada navegación y cada envío de formulario de las páginas Razor.
/// De esta forma también quedan auditados los botones de búsqueda, filtros, edición,
/// cancelación, operaciones, conversiones, calificación, limpieza y salida.
/// </summary>
public sealed class AuditoriaRazorPageFilter : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
        => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(
        PageHandlerExecutingContext context,
        PageHandlerExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        string rutaPagina = ObtenerRutaPagina(context);
        string metodo = request.Method;

        // El acceso/inicio de sesión no forma parte del historial. Tampoco se
        // registran eventos públicos o anónimos antes de autenticar una cuenta.
        if (rutaPagina.Equals("/Acceso", StringComparison.OrdinalIgnoreCase) ||
            context.HttpContext.Session.GetInt32("UsuarioId") is null)
        {
            await next();
            return;
        }

        // Las navegaciones GET se registran antes de ejecutar la página para que
        // la consulta del historial incluya también la visita actual.
        if (HttpMethods.IsGet(metodo))
        {
            var eventoGet = CrearEventoGet(context, rutaPagina);
            await RegistrarAsync(context, eventoGet.Categoria, eventoGet.Accion, eventoGet.Detalle);
            await next();
            return;
        }

        // Los POST se registran después de ejecutar el formulario. Es importante
        // para que el evento "Borrar historial" permanezca después de limpiar la tabla.
        try
        {
            await next();
        }
        catch (Exception ex)
        {
            if (HttpMethods.IsPost(metodo))
            {
                var eventoError = await CrearEventoPostAsync(context, rutaPagina);
                await RegistrarAsync(
                    context,
                    eventoError.Categoria,
                    eventoError.Accion + " (error)",
                    eventoError.Detalle + " Error: " + ex.GetType().Name);
            }

            throw;
        }

        if (HttpMethods.IsPost(metodo))
        {
            var evento = await CrearEventoPostAsync(context, rutaPagina);
            string detalle = evento.Detalle + $" Código HTTP: {context.HttpContext.Response.StatusCode}.";
            await RegistrarAsync(context, evento.Categoria, evento.Accion, detalle);
        }
    }

    private static string ObtenerRutaPagina(PageHandlerExecutingContext context)
    {
        // PageHandlerExecutingContext hereda de FilterContext y expone
        // ActionDescriptor directamente; no contiene una propiedad PageContext.
        var descriptor = context.ActionDescriptor;

        if (!string.IsNullOrWhiteSpace(descriptor.ViewEnginePath))
            return descriptor.ViewEnginePath;

        if (descriptor.RouteValues is not null &&
            descriptor.RouteValues.TryGetValue("page", out var pagina) &&
            !string.IsNullOrWhiteSpace(pagina))
        {
            return pagina;
        }

        return context.HttpContext.Request.Path.Value ?? "/Desconocido";
    }

    private static (string Categoria, string Accion, string Detalle) CrearEventoGet(
        PageHandlerExecutingContext context,
        string rutaPagina)
    {
        var request = context.HttpContext.Request;
        string tipo = ObtenerTipo(context);
        string handler = context.HandlerMethod?.Name ?? "OnGet";

        if (rutaPagina.Equals("/Registros/Crud", StringComparison.OrdinalIgnoreCase))
        {
            string buscar = request.Query["buscar"].ToString().Trim();
            string editar = request.Query["editar"].ToString().Trim();

            if (handler.Contains("Cancelar", StringComparison.OrdinalIgnoreCase))
                return (tipo, "Cancelar edición", $"Se canceló la edición del formulario de {tipo}.");

            if (handler.Contains("Limpiar", StringComparison.OrdinalIgnoreCase))
                return (tipo, "Limpiar búsqueda", $"Se limpió el texto de búsqueda del formulario de {tipo}.");

            if (editar.Length > 0)
                return (tipo, "Abrir edición", $"Se abrió el formulario de {tipo} para editar el registro ID {editar}.");

            if (buscar.Length > 0)
                return (tipo, "Buscar registros", $"Se realizó una búsqueda en {tipo}. Texto: {Limitar(buscar, 150)}.");

            return (tipo, "Abrir formulario", $"Se abrió el formulario de gestión de {tipo}.");
        }

        if (rutaPagina.Equals("/Historial", StringComparison.OrdinalIgnoreCase))
        {
            string filtro = request.Query["cat"].ToString().Trim();
            string buscar = request.Query["q"].ToString().Trim();
            if (!string.IsNullOrWhiteSpace(buscar))
                return ("Historial", "Buscar en historial", $"Se buscó el texto: {Limitar(buscar, 100)}.");
            return filtro.Length > 0
                ? ("Historial", "Filtrar historial", $"Se filtraron las actividades por módulo: {Limitar(filtro, 80)}.")
                : ("Historial", "Consultar historial", "Se abrió la lista general de actividades.");
        }

        if (rutaPagina.Equals("/Usuarios/Nuevo", StringComparison.OrdinalIgnoreCase))
            return ("Usuarios", "Consultar registro de usuarios", "Se abrió la pantalla para crear y consultar opciones de cuentas de usuario.");

        if (rutaPagina.Equals("/Calculadora", StringComparison.OrdinalIgnoreCase) &&
            handler.Contains("Limpiar", StringComparison.OrdinalIgnoreCase))
            return ("Calculadora", "Limpiar calculadora", "Se presionó el botón Limpiar para volver a dejar vacía la calculadora.");

        return rutaPagina.ToLowerInvariant() switch
        {
            "/index" or "/" => ("Dashboard", "Abrir Dashboard", "Se abrió la pantalla principal del Centro de Gestión Digital."),
            "/calculadora" => ("Calculadora", "Abrir calculadora", "Se abrió el módulo de operaciones matemáticas."),
            "/conversor" => ("Conversor", "Abrir conversor", "Se abrió el módulo de conversión de monedas y longitudes."),
            "/quiz" => ("Quiz", "Abrir quiz", "Se abrió el cuestionario sobre los botones y funciones del portal."),
            "/salir" => ("Salida", "Abrir opción Salir", "Se abrió la pantalla de salida de la aplicación."),
            _ => ("Sistema", "Abrir página", $"Se abrió la página {Limitar(rutaPagina, 120)}.")
        };
    }

    private static async Task<(string Categoria, string Accion, string Detalle)> CrearEventoPostAsync(
        PageHandlerExecutingContext context,
        string rutaPagina)
    {
        var request = context.HttpContext.Request;
        var form = request.HasFormContentType
            ? await request.ReadFormAsync()
            : null;
        string handler = context.HandlerMethod?.Name ?? "OnPost";

        if (rutaPagina.Equals("/Calculadora", StringComparison.OrdinalIgnoreCase))
        {
            string operacion = form?["op"].ToString() ?? "";
            string nombre = operacion switch
            {
                "suma" => "Sumar",
                "resta" => "Restar",
                "mult" => "Multiplicar",
                "div" => "Dividir",
                "pot" => "Calcular potencia",
                "mod" => "Calcular residuo",
                _ => "Ejecutar operación"
            };
            string a = Limitar(form?["A"].ToString() ?? "No indicado", 40);
            string b = Limitar(form?["B"].ToString() ?? "No indicado", 40);
            return ("Calculadora", nombre, $"Botón seleccionado: {nombre}. Número A: {a}. Número B: {b}.");
        }

        if (rutaPagina.Equals("/Conversor", StringComparison.OrdinalIgnoreCase))
        {
            string monto = Limitar(form?["Monto"].ToString() ?? "No indicado", 40);
            string de = Limitar(form?["De"].ToString() ?? "No indicado", 20);
            string hacia = Limitar(form?["Hacia"].ToString() ?? "No indicado", 20);
            bool moneda = handler.Contains("Moneda", StringComparison.OrdinalIgnoreCase);
            string accion = moneda ? "Convertir moneda" : "Convertir longitud";
            return ("Conversor", accion, $"Botón seleccionado: {accion}. Cantidad: {monto}. De: {de}. A: {hacia}.");
        }

        if (rutaPagina.Equals("/Quiz", StringComparison.OrdinalIgnoreCase))
        {
            var preguntas = QuizModel.ObtenerPreguntasParaRol(context.HttpContext.Session.GetString("Rol"));
            int respondidas = 0;
            int puntos = 0;
            if (form is not null)
            {
                for (int i = 0; i < preguntas.Count; i++)
                {
                    if (!int.TryParse(form[$"q{i}"].ToString(), out int respuesta))
                        continue;

                    respondidas++;
                    if (respuesta == preguntas[i].Correcta)
                        puntos++;
                }
            }

            string modo = form?["Modo"].ToString() == "contrarreloj" ? "contra reloj" : "sin límite";
            return ("Quiz", "Calificar cuestionario", $"Modo {modo}. Preguntas respondidas: {respondidas} de {preguntas.Count}. Respuestas correctas: {puntos}.");
        }

        if (rutaPagina.Equals("/Registros/Crud", StringComparison.OrdinalIgnoreCase))
        {
            string tipo = ObtenerTipo(context);
            if (handler.Contains("Guardar", StringComparison.OrdinalIgnoreCase))
            {
                string id = form?["Formulario.Id"].ToString() ?? "0";
                bool nuevo = id == "0" || string.IsNullOrWhiteSpace(id);
                string accion = nuevo ? "Crear registro" : "Actualizar registro";
                string nombre = Limitar(form?["Formulario.Nombre"].ToString() ?? "No indicado", 120);
                var detalles = new List<string> { $"Nombre: {nombre}" };
                string correo = form?["Formulario.Correo"].ToString() ?? "";
                string telefono = form?["Formulario.Telefono"].ToString() ?? "";
                string contacto = form?["Formulario.Contacto"].ToString() ?? "";
                string cargo = form?["Formulario.Cargo"].ToString() ?? "";
                string descripcion = form?["Formulario.Descripcion"].ToString() ?? "";
                string precio = form?["Formulario.Precio"].ToString() ?? "";
                string stock = form?["Formulario.Stock"].ToString() ?? "";
                if (!string.IsNullOrWhiteSpace(contacto)) detalles.Add($"Contacto: {Limitar(contacto, 100)}");
                if (!string.IsNullOrWhiteSpace(correo)) detalles.Add($"Correo: {Limitar(correo, 120)}");
                if (!string.IsNullOrWhiteSpace(telefono)) detalles.Add($"Teléfono: {Limitar(telefono, 30)}");
                if (!string.IsNullOrWhiteSpace(cargo)) detalles.Add($"Cargo: {Limitar(cargo, 80)}");
                if (!string.IsNullOrWhiteSpace(descripcion)) detalles.Add($"Descripción: {Limitar(descripcion, 180)}");
                if (!string.IsNullOrWhiteSpace(precio)) detalles.Add($"Precio: ${Limitar(precio, 30)}");
                if (!string.IsNullOrWhiteSpace(stock)) detalles.Add($"Existencias: {Limitar(stock, 20)}");
                return (tipo, accion, $"{accion} de {tipo}. ID: {Limitar(id, 20)}. Datos: {string.Join("; ", detalles)}.");
            }

            if (handler.Contains("Eliminar", StringComparison.OrdinalIgnoreCase))
            {
                string? id = request.RouteValues["id"]?.ToString();
                if (string.IsNullOrWhiteSpace(id))
                    id = request.Query["id"].ToString();
                if (string.IsNullOrWhiteSpace(id))
                    id = "No indicado";
                return (tipo, "Eliminar registro", $"Se presionó Eliminar en el formulario de {tipo}. ID del registro: {Limitar(id, 20)}.");
            }

            return (tipo, "Enviar formulario", $"Se envió una acción del formulario de {tipo}: {handler}.");
        }

        if (rutaPagina.Equals("/Usuarios/Nuevo", StringComparison.OrdinalIgnoreCase))
        {
            string usuarioCreado = Limitar(form?["Usuario"].ToString() ?? "No indicado", 60);
            string rolCreado = Limitar(form?["Rol"].ToString() ?? "No indicado", 20);
            return ("Usuarios", "Crear cuenta", $"Se creó la cuenta {usuarioCreado} con tipo de usuario {rolCreado}. La contraseña no se incluye en el historial.");
        }

        if (rutaPagina.Equals("/Historial", StringComparison.OrdinalIgnoreCase))
        {
            if (handler.Contains("Limpiar", StringComparison.OrdinalIgnoreCase))
                return ("Historial", "Borrar historial", "Se presionó el botón Borrar historial. Se eliminaron las actividades anteriores y esta acción se registró nuevamente.");

            return ("Historial", "Acción de historial", $"Se ejecutó el botón o formulario {handler}.");
        }

        if (rutaPagina.Equals("/Salir", StringComparison.OrdinalIgnoreCase))
            return ("Salida", "Cerrar pestaña", "Se presionó el botón para cerrar la pestaña de la aplicación.");

        if (rutaPagina.Equals("/Index", StringComparison.OrdinalIgnoreCase) &&
            handler.Contains("RegistrarAccion", StringComparison.OrdinalIgnoreCase))
        {
            string accionUi = Limitar(form?["accion"].ToString() ?? "Acción de interfaz", 100);
            return ("Dashboard", "Acción de interfaz", $"Se presionó el control: {accionUi}.");
        }

        string categoria = rutaPagina switch
        {
            "/Index" => "Dashboard",
            _ => "Sistema"
        };
        return (categoria, "Enviar formulario", $"Se ejecutó {handler} en {Limitar(rutaPagina, 120)}.");
    }

    private static string ObtenerTipo(PageHandlerExecutingContext context)
    {
        string tipo = context.HttpContext.Request.RouteValues["tipo"]?.ToString() ?? "";
        return tipo.Trim().ToLowerInvariant() switch
        {
            "clientes" => "Clientes",
            "productos" => "Productos",
            "proveedores" => "Proveedores",
            "categorias" or "categorías" => "Categorias",
            "empleados" => "Empleados",
            _ => "Registros"
        };
    }

    private static string Limitar(string valor, int maximo)
    {
        string limpio = valor.Replace("\r", " ").Replace("\n", " ").Trim();
        return limpio.Length <= maximo ? limpio : limpio[..maximo] + "…";
    }

    private static async Task RegistrarAsync(
        PageHandlerExecutingContext context,
        string categoria,
        string accion,
        string detalle)
    {
        var servicio = context.HttpContext.RequestServices.GetRequiredService<RegistroHistorial>();
        var http = context.HttpContext;
        await servicio.RegistrarAsync(
            categoria,
            Limitar(accion, 80),
            detalle,
            http.Session.GetInt32("UsuarioId"),
            http.Session.GetString("Usuario") ?? "Invitado",
            http.Session.GetString("Rol") ?? "Invitado");
    }
}
