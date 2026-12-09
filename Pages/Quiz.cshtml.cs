using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PaginaWebOficial.Pages;

public record PreguntaQuiz(string Texto, string[] Opciones, int Correcta);

public class QuizModel : PageModel
{
    public string Modo { get; private set; } = "";
    public bool EsContraReloj => Modo == "contrarreloj";
    public bool Calificado { get; private set; }
    public bool TiempoAgotado { get; private set; }
    public int Puntos { get; private set; }
    public int Respondidas { get; private set; }
    public DateTimeOffset InicioUtc { get; private set; }
    public List<PreguntaQuiz> Preguntas { get; private set; } = new();
    public int[] Elegidas { get; private set; } = Array.Empty<int>();

    public static List<PreguntaQuiz> ObtenerPreguntasParaRol(string? rol)
    {
        var comunes = new List<PreguntaQuiz>
        {
            new("¿Para qué sirve la Calculadora del Centro de Gestión Digital?", new[] { "Para hacer operaciones matemáticas", "Para registrar empleados", "Para comprar productos", "Para cambiar contraseñas" }, 0),
            new("¿Qué conversiones permite realizar el Conversor?", new[] { "Solo temperaturas", "Monedas y unidades de longitud", "Solo fechas", "Nombres de usuario" }, 1),
            new("¿Qué puedes consultar en el Historial?", new[] { "Las actividades permitidas para tu cuenta y, cuando corresponde, compras", "Las contraseñas de todos", "Los archivos del ordenador", "Solo la hora del sistema" }, 0),
            new("¿Qué muestra el Dashboard?", new[] { "Un resumen y accesos a las secciones disponibles", "Únicamente las compras", "Solo el formulario de salida", "La configuración de Windows" }, 0),
            new("¿Qué ocurre al elegir Quiz sin límite?", new[] { "Puedes responder sin límite de tiempo", "Tienes 30 segundos", "Se bloquean las preguntas", "El sistema responde por ti" }, 0),
            new("¿Cuánto dura el modo Quiz contra reloj?", new[] { "1 minuto", "2 minutos", "5 minutos", "No tiene tiempo" }, 0)
        };

        if (rol == "Cliente")
        {
            comunes.AddRange(new[]
            {
                new PreguntaQuiz("¿Qué puedes hacer en la Tienda?", new[] { "Consultar los productos disponibles", "Administrar empleados", "Cambiar el pago por hora", "Crear proveedores" }, 0),
                new PreguntaQuiz("¿Para qué sirve el Carrito?", new[] { "Guardar varios productos antes de comprarlos juntos", "Modificar los salarios", "Editar las categorías", "Consultar jornadas" }, 0),
                new PreguntaQuiz("¿Qué hace el botón Comprar de un producto?", new[] { "Permite comprar directamente ese producto", "Abre el historial de empleados", "Cambia el nombre del usuario", "Elimina el producto del catálogo" }, 0),
                new PreguntaQuiz("¿Qué datos aparecen en el historial del cliente?", new[] { "Sus propias actividades y compras", "Las actividades privadas de otros clientes", "Las contraseñas del dueño", "Las jornadas de todos los empleados" }, 0),
                new PreguntaQuiz("¿Para qué sirve la pestaña Mi cuenta?", new[] { "Consultar el saldo, administrar la tarjeta demo y revisar recompensas", "Modificar los salarios de empleados", "Crear proveedores", "Cambiar las existencias de productos" }, 0),
                new PreguntaQuiz("¿Qué sucede si el saldo disponible no alcanza para una compra?", new[] { "La compra se rechaza y aparece saldo insuficiente", "El sistema aumenta el saldo automáticamente", "La compra se registra gratis", "Se descuenta del pago de un empleado" }, 0),
                new PreguntaQuiz("¿Cómo se obtiene la recompensa de compras?", new[] { "Se acreditan $8 por cada $400 acumulados en compras", "Se recibe $400 por cada producto", "Se duplica el saldo al iniciar sesión", "Se descuenta del saldo de la cuenta" }, 0)
            });
        }
        else if (rol == "Empleado")
        {
            comunes.AddRange(new[]
            {
                new PreguntaQuiz("¿Para qué sirve el módulo Clientes?", new[] { "Registrar y administrar datos de clientes", "Calcular salarios", "Convertir longitudes", "Iniciar el cronómetro" }, 0),
                new PreguntaQuiz("¿Qué información se administra en Productos?", new[] { "Nombre, precio y existencias", "Solo el nombre de los empleados", "Respuestas del quiz", "Operaciones de calculadora" }, 0),
                new PreguntaQuiz("¿Qué permite el módulo Proveedores?", new[] { "Administrar empresas y contactos proveedores", "Registrar resultados de compras personales", "Cambiar contraseñas de clientes", "Consultar el cronómetro" }, 0),
                new PreguntaQuiz("¿Para qué sirven las Categorías?", new[] { "Organizar los productos y registros", "Controlar la hora de entrada", "Calificar el quiz", "Comprar en la tienda" }, 0),
                new PreguntaQuiz("¿Qué restricción tiene la cuenta de empleado?", new[] { "No puede modificar el módulo de empleados", "No puede usar la calculadora", "No puede consultar sus actividades", "No puede administrar productos" }, 0),
                new PreguntaQuiz("¿Qué compras puede consultar un empleado en el historial?", new[] { "Las compras registradas de los clientes", "Solo las compras de su propia cuenta", "Las contraseñas de clientes", "Ninguna actividad" }, 0)
            });
        }
        else if (rol == "Dueño")
        {
            comunes.AddRange(new[]
            {
                new PreguntaQuiz("¿Qué permite el módulo Empleados?", new[] { "Administrar los datos de los trabajadores", "Convertir monedas", "Calificar compras", "Crear preguntas" }, 0),
                new PreguntaQuiz("¿Para qué sirve Jornadas y pagos?", new[] { "Consultar horas trabajadas y pagos por hora", "Comprar productos en el carrito", "Convertir unidades", "Registrar respuestas" }, 0),
                new PreguntaQuiz("¿Qué puede modificar el dueño en el pago de un empleado?", new[] { "La cantidad pagada por hora individualmente", "El tiempo del quiz", "La contraseña del sistema operativo", "La fecha de todas las compras" }, 0),
                new PreguntaQuiz("¿Qué permite Nuevo usuario?", new[] { "Crear cuentas de empleado, cliente o dueño", "Comprar productos", "Convertir monedas", "Borrar el historial del navegador" }, 0),
                new PreguntaQuiz("¿Qué información puede revisar el dueño en Historial?", new[] { "Las actividades de todas las cuentas y las compras", "Solo sus propias actividades", "Solo las compras de un cliente", "Ningún registro" }, 0),
                new PreguntaQuiz("¿Qué puede administrar el dueño?", new[] { "Todos los módulos y registros del sistema", "Solo calculadora y conversor", "Únicamente el quiz", "Solo los datos de su cuenta" }, 0)
            });
        }

        return comunes;
    }

    public IActionResult OnGet(string? modo, bool nuevo = false)
    {
        if (modo is not ("libre" or "contrarreloj")) return Page();

        string? modoGuardado = HttpContext.Session.GetString("QuizModo");
        string? inicioGuardado = HttpContext.Session.GetString("QuizInicioUtc");
        if (nuevo || modoGuardado != modo || string.IsNullOrWhiteSpace(inicioGuardado))
        {
            HttpContext.Session.SetString("QuizModo", modo);
            HttpContext.Session.SetString("QuizInicioUtc", DateTimeOffset.UtcNow.ToString("O"));
            inicioGuardado = HttpContext.Session.GetString("QuizInicioUtc");
        }

        Modo = modo;
        DateTimeOffset.TryParse(inicioGuardado, out var inicio);
        InicioUtc = inicio == default ? DateTimeOffset.UtcNow : inicio;
        Preguntas = ObtenerPreguntasParaRol(HttpContext.Session.GetString("Rol"));
        Elegidas = Enumerable.Repeat(-1, Preguntas.Count).ToArray();
        return Page();
    }

    public IActionResult OnPost()
    {
        string modoSesion = HttpContext.Session.GetString("QuizModo") ?? Request.Form["Modo"].ToString();
        Modo = modoSesion == "contrarreloj" ? "contrarreloj" : "libre";
        Preguntas = ObtenerPreguntasParaRol(HttpContext.Session.GetString("Rol"));
        Elegidas = Enumerable.Repeat(-1, Preguntas.Count).ToArray();

        DateTimeOffset.TryParse(HttpContext.Session.GetString("QuizInicioUtc"), out var inicio);
        InicioUtc = inicio == default ? DateTimeOffset.UtcNow : inicio;
        TiempoAgotado = EsContraReloj && DateTimeOffset.UtcNow - InicioUtc >= TimeSpan.FromMinutes(1);

        for (int i = 0; i < Preguntas.Count; i++)
        {
            if (!int.TryParse(Request.Form[$"q{i}"].ToString(), out int valor) || valor < 0 || valor >= Preguntas[i].Opciones.Length)
                continue;
            Elegidas[i] = valor;
            Respondidas++;
            if (valor == Preguntas[i].Correcta) Puntos++;
        }

        Calificado = true;
        HttpContext.Session.Remove("QuizModo");
        HttpContext.Session.Remove("QuizInicioUtc");
        return Page();
    }
}
