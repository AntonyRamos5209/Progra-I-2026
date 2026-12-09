using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaginaWebOficial.Data;
using PaginaWebOficial.Models;

namespace PaginaWebOficial.Pages.Registros;

public class CrudModel : PageModel
{
    private readonly AppDbContext _db;
    public CrudModel(AppDbContext db)
    {
        _db = db;
    }

    public string Tipo { get; private set; } = "";
    public string Titulo => Tipo == "Categorias" ? "Categorías" : Tipo;
    public string Buscar { get; private set; } = "";
    public List<RegistroFila> Items { get; private set; } = new();

    [BindProperty]
    public RegistroFormulario Formulario { get; set; } = new();

    public bool EsCliente => Tipo == "Clientes";
    public bool EsProducto => Tipo == "Productos";
    public bool EsProveedor => Tipo == "Proveedores";
    public bool EsCategoria => Tipo == "Categorias";
    public bool EsEmpleado => Tipo == "Empleados";

    public async Task<IActionResult> OnGetAsync(string tipo, string? buscar, int? editar)
    {
        if (!ConfigurarTipo(tipo)) return NotFound();

        Buscar = buscar?.Trim() ?? "";
        await CargarItemsAsync();

        if (editar.HasValue)
            await CargarFormularioAsync(editar.Value);

        return Page();
    }

    public async Task<IActionResult> OnGetLimpiarAsync(string tipo)
    {
        if (!ConfigurarTipo(tipo)) return NotFound();
        Buscar = "";
        Formulario = new RegistroFormulario();
        await CargarItemsAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetCancelarAsync(string tipo)
    {
        if (!ConfigurarTipo(tipo)) return NotFound();
        Buscar = "";
        Formulario = new RegistroFormulario();
        await CargarItemsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostGuardarAsync(string tipo)
    {
        if (!ConfigurarTipo(tipo)) return NotFound();
        if (Tipo == "Empleados" && HttpContext.Session.GetString("Rol") != "Dueño") return Forbid();

        if (!ModelState.IsValid)
        {
            await CargarItemsAsync();
            return Page();
        }

        try
        {
            await GuardarPorTipoAsync();
            return RedirectToPage("/Registros/Crud", new { tipo = Tipo });
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar el registro. Revisa los datos e inténtalo de nuevo.");
            await CargarItemsAsync();
            return Page();
        }
    }

    public async Task<IActionResult> OnPostEliminarAsync(string tipo, int id)
    {
        if (!ConfigurarTipo(tipo)) return NotFound();
        if (Tipo == "Empleados" && HttpContext.Session.GetString("Rol") != "Dueño") return Forbid();

        await EliminarPorTipoAsync(id);
        return RedirectToPage("/Registros/Crud", new { tipo = Tipo });
    }

    public string Informacion(RegistroFila fila)
    {
        return Tipo switch
        {
            "Clientes" => $"Correo: {fila.Correo} | Teléfono: {fila.Telefono}",
            "Productos" => $"Precio: ${fila.Precio:0.00} | Existencias: {fila.Stock} | {fila.Descripcion}",
            "Proveedores" => $"Contacto: {fila.Contacto} | Correo: {fila.Correo} | Teléfono: {fila.Telefono}",
            "Categorias" => fila.Descripcion ?? "Sin descripción",
            "Empleados" => $"Cargo: {fila.Cargo} | Correo: {fila.Correo} | Teléfono: {fila.Telefono}",
            _ => ""
        };
    }

    private bool ConfigurarTipo(string? tipo)
    {
        Tipo = (tipo ?? "").Trim().ToLowerInvariant() switch
        {
            "clientes" => "Clientes",
            "productos" => "Productos",
            "proveedores" => "Proveedores",
            "categorias" or "categorías" => "Categorias",
            "empleados" => "Empleados",
            _ => ""
        };
        return Tipo.Length > 0;
    }

    private async Task CargarItemsAsync()
    {
        string termino = Buscar;
        switch (Tipo)
        {
            case "Clientes":
                var clientes = _db.Clientes.AsNoTracking();
                if (termino.Length > 0)
                    clientes = clientes.Where(x => x.Nombre.Contains(termino) || x.Correo.Contains(termino) || x.Telefono.Contains(termino));
                Items = await clientes.OrderBy(x => x.Nombre)
                    .Select(x => new RegistroFila { Id = x.Id, Nombre = x.Nombre, Correo = x.Correo, Telefono = x.Telefono })
                    .ToListAsync();
                break;

            case "Productos":
                var productos = _db.Productos.AsNoTracking();
                if (termino.Length > 0)
                    productos = productos.Where(x => x.Nombre.Contains(termino) || (x.Descripcion ?? "").Contains(termino));
                Items = await productos.OrderBy(x => x.Nombre)
                    .Select(x => new RegistroFila { Id = x.Id, Nombre = x.Nombre, Descripcion = x.Descripcion, Precio = x.Precio, Stock = x.Stock })
                    .ToListAsync();
                break;

            case "Proveedores":
                var proveedores = _db.Proveedores.AsNoTracking();
                if (termino.Length > 0)
                    proveedores = proveedores.Where(x => x.Empresa.Contains(termino) || x.Contacto.Contains(termino) || x.Correo.Contains(termino));
                Items = await proveedores.OrderBy(x => x.Empresa)
                    .Select(x => new RegistroFila { Id = x.Id, Nombre = x.Empresa, Contacto = x.Contacto, Correo = x.Correo, Telefono = x.Telefono })
                    .ToListAsync();
                break;

            case "Categorias":
                var categorias = _db.Categorias.AsNoTracking();
                if (termino.Length > 0)
                    categorias = categorias.Where(x => x.Nombre.Contains(termino) || (x.Descripcion ?? "").Contains(termino));
                Items = await categorias.OrderBy(x => x.Nombre)
                    .Select(x => new RegistroFila { Id = x.Id, Nombre = x.Nombre, Descripcion = x.Descripcion })
                    .ToListAsync();
                break;

            case "Empleados":
                var empleados = _db.Empleados.AsNoTracking();
                if (termino.Length > 0)
                    empleados = empleados.Where(x => x.Nombre.Contains(termino) || x.Cargo.Contains(termino) || x.Correo.Contains(termino));
                Items = await empleados.OrderBy(x => x.Nombre)
                    .Select(x => new RegistroFila { Id = x.Id, Nombre = x.Nombre, Cargo = x.Cargo, Correo = x.Correo, Telefono = x.Telefono })
                    .ToListAsync();
                break;
        }
    }

    private async Task CargarFormularioAsync(int id)
    {
        switch (Tipo)
        {
            case "Clientes":
                var cliente = await _db.Clientes.FindAsync(id);
                if (cliente is not null)
                    Formulario = new RegistroFormulario { Id = cliente.Id, Nombre = cliente.Nombre, Correo = cliente.Correo, Telefono = cliente.Telefono };
                break;
            case "Productos":
                var producto = await _db.Productos.FindAsync(id);
                if (producto is not null)
                    Formulario = new RegistroFormulario { Id = producto.Id, Nombre = producto.Nombre, Descripcion = producto.Descripcion, Precio = producto.Precio, Stock = producto.Stock };
                break;
            case "Proveedores":
                var proveedor = await _db.Proveedores.FindAsync(id);
                if (proveedor is not null)
                    Formulario = new RegistroFormulario { Id = proveedor.Id, Nombre = proveedor.Empresa, Contacto = proveedor.Contacto, Correo = proveedor.Correo, Telefono = proveedor.Telefono };
                break;
            case "Categorias":
                var categoria = await _db.Categorias.FindAsync(id);
                if (categoria is not null)
                    Formulario = new RegistroFormulario { Id = categoria.Id, Nombre = categoria.Nombre, Descripcion = categoria.Descripcion };
                break;
            case "Empleados":
                var empleado = await _db.Empleados.FindAsync(id);
                if (empleado is not null)
                    Formulario = new RegistroFormulario { Id = empleado.Id, Nombre = empleado.Nombre, Cargo = empleado.Cargo, Correo = empleado.Correo, Telefono = empleado.Telefono };
                break;
        }
    }

    private async Task<int> GuardarPorTipoAsync()
    {
        switch (Tipo)
        {
            case "Clientes":
                var cliente = Formulario.Id == 0 ? new Cliente() : await _db.Clientes.FindAsync(Formulario.Id) ?? throw new InvalidOperationException();
                cliente.Nombre = Formulario.Nombre.Trim();
                cliente.Correo = Formulario.Correo?.Trim() ?? "";
                cliente.Telefono = Formulario.Telefono?.Trim() ?? "";
                if (Formulario.Id == 0) _db.Clientes.Add(cliente);
                await _db.SaveChangesAsync();
                return cliente.Id;

            case "Productos":
                var producto = Formulario.Id == 0 ? new Producto() : await _db.Productos.FindAsync(Formulario.Id) ?? throw new InvalidOperationException();
                producto.Nombre = Formulario.Nombre.Trim();
                producto.Descripcion = Formulario.Descripcion?.Trim();
                producto.Precio = Formulario.Precio ?? 0;
                producto.Stock = Formulario.Stock ?? 0;
                if (Formulario.Id == 0) _db.Productos.Add(producto);
                await _db.SaveChangesAsync();
                return producto.Id;

            case "Proveedores":
                var proveedor = Formulario.Id == 0 ? new Proveedor() : await _db.Proveedores.FindAsync(Formulario.Id) ?? throw new InvalidOperationException();
                proveedor.Empresa = Formulario.Nombre.Trim();
                proveedor.Contacto = Formulario.Contacto?.Trim() ?? "";
                proveedor.Correo = Formulario.Correo?.Trim() ?? "";
                proveedor.Telefono = Formulario.Telefono?.Trim() ?? "";
                if (Formulario.Id == 0) _db.Proveedores.Add(proveedor);
                await _db.SaveChangesAsync();
                return proveedor.Id;

            case "Categorias":
                var categoria = Formulario.Id == 0 ? new Categoria() : await _db.Categorias.FindAsync(Formulario.Id) ?? throw new InvalidOperationException();
                categoria.Nombre = Formulario.Nombre.Trim();
                categoria.Descripcion = Formulario.Descripcion?.Trim();
                if (Formulario.Id == 0) _db.Categorias.Add(categoria);
                await _db.SaveChangesAsync();
                return categoria.Id;

            case "Empleados":
                var empleado = Formulario.Id == 0 ? new Empleado() : await _db.Empleados.FindAsync(Formulario.Id) ?? throw new InvalidOperationException();
                empleado.Nombre = Formulario.Nombre.Trim();
                empleado.Cargo = Formulario.Cargo?.Trim() ?? "";
                empleado.Correo = Formulario.Correo?.Trim() ?? "";
                empleado.Telefono = Formulario.Telefono?.Trim() ?? "";
                if (Formulario.Id == 0) _db.Empleados.Add(empleado);
                await _db.SaveChangesAsync();
                return empleado.Id;
        }

        throw new InvalidOperationException("Tipo de formulario no válido.");
    }

    private async Task<string> EliminarPorTipoAsync(int id)
    {
        string nombre = "";
        switch (Tipo)
        {
            case "Clientes":
                var cliente = await _db.Clientes.FindAsync(id);
                if (cliente is not null) { nombre = cliente.Nombre; _db.Clientes.Remove(cliente); }
                break;
            case "Productos":
                var producto = await _db.Productos.FindAsync(id);
                if (producto is not null) { nombre = producto.Nombre; _db.Productos.Remove(producto); }
                break;
            case "Proveedores":
                var proveedor = await _db.Proveedores.FindAsync(id);
                if (proveedor is not null) { nombre = proveedor.Empresa; _db.Proveedores.Remove(proveedor); }
                break;
            case "Categorias":
                var categoria = await _db.Categorias.FindAsync(id);
                if (categoria is not null) { nombre = categoria.Nombre; _db.Categorias.Remove(categoria); }
                break;
            case "Empleados":
                var empleado = await _db.Empleados.FindAsync(id);
                if (empleado is not null) { nombre = empleado.Nombre; _db.Empleados.Remove(empleado); }
                break;
        }

        if (nombre.Length > 0) await _db.SaveChangesAsync();
        return nombre;
    }
}
