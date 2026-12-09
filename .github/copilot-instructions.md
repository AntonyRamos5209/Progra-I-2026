# Instrucciones para GitHub Copilot

- Este proyecto es ASP.NET Core Razor Pages y usa .NET 10 (`net10.0`).
- Conserva Entity Framework Core SQL Server en la version definida en `PaginaWebOficial.csproj`; no actualices versiones NuGet sin verificar compatibilidad.
- Conserva el modelo de roles Dueño, Empleado y Cliente, la autorización existente y el aislamiento de historiales por usuario.
- No guardes contraseñas en texto plano ni registres credenciales en el historial.
- Mantén las operaciones de compras, jornadas y cambio de dueño transaccionales cuando corresponda.
- Antes de cambiar una página Razor, revisa su PageModel y los modelos/servicios relacionados.
- No generes código que desactive Smart App Control, App Control for Business, WDAC o AppLocker.
- Un error 0x800711C7 de Windows no se resuelve cambiando C# ni la configuración de Copilot; debe revisarse el evento de Code Integrity/AppLocker y solicitar autorización al administrador.
- Después de cada cambio, compila con `dotnet build PaginaWebOficial.csproj`.
