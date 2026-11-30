using System.Threading.RateLimiting;
using AppWeb.Data;
using AppWeb.Repositories;
using AppWeb.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Mensajes de conversión de datos en español. Sin esto, ASP.NET Core muestra textos en inglés
    // como "The value 'abc' is not valid for stockActual." cuando se envía texto en un campo numérico.
    var mensajes = options.ModelBindingMessageProvider;
    mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para el campo {campo}.");
    mensajes.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número.");
    mensajes.SetValueMustNotBeNullAccessor(valor => "Este campo es obligatorio.");
    mensajes.SetMissingBindRequiredValueAccessor(campo => $"Falta el valor del campo {campo}.");
    mensajes.SetMissingKeyOrValueAccessor(() => "Falta un valor obligatorio.");
    mensajes.SetMissingRequestBodyRequiredValueAccessor(() => "La solicitud no contiene datos.");
    mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor ingresado no es válido para el campo {campo}.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor ingresado no es válido.");
    mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "El valor debe ser un número.");
});

builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var logger = serviceProvider.GetRequiredService<ILogger<AppDbContext>>();
    options.UseSqlServer(configuration.GetConnectionString("CadenaSQL"))
           .UseSeeding((context, _) => ((AppDbContext)context).InicializarDatosBase(configuration, logger))
           .UseAsyncSeeding((context, _, cancellationToken) =>
               ((AppDbContext)context).InicializarDatosBaseAsync(configuration, logger, cancellationToken));
});

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<ICompraService, CompraService>();
builder.Services.AddScoped<IVentaService, VentaService>();
builder.Services.AddScoped<ICajaService, CajaService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<IConfiguracionService, ConfiguracionService>();

//SESIONES Y CACHÉ EN MEMORIA
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Antes se devolvía una página en blanco; ahora el usuario sabe por qué no puede ingresar
    options.OnRejected = async (contexto, cancelacion) =>
    {
        contexto.HttpContext.Response.ContentType = "text/html; charset=utf-8";
        await contexto.HttpContext.Response.WriteAsync(
            "<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Demasiados intentos</title></head>"
            + "<body style=\"font-family:sans-serif;text-align:center;padding:60px;\">"
            + "<h2>Demasiados intentos de inicio de sesión</h2>"
            + "<p>Por seguridad, espere un minuto antes de volver a intentarlo.</p>"
            + "<p><a href=\"/Usuario/Login\">Volver al inicio de sesión</a></p>"
            + "</body></html>", cancelacion);
    };
    options.AddPolicy("LoginLimit", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});
var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});
//Autenticaciones con cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Usuario/Login";
    options.AccessDeniedPath = "/Usuario/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// Respuestas de error sin contenido (por ejemplo 404 de una ruta que no existe) muestran un texto en
// lugar de una página en blanco. No afecta al 403, que ya redirige a AccesoDenegado.
app.UseStatusCodePages("text/html; charset=utf-8",
    "<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\"><title>Error {0}</title></head>"
    + "<body style=\"font-family:sans-serif;text-align:center;padding:60px;\">"
    + "<h2>Error {0}</h2><p>La página solicitada no existe o la solicitud no se pudo procesar.</p>"
    + "<p><a href=\"/Home/Index\">Volver al inicio</a></p></body></html>");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();

app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.Expires = "0";
    }
    await next();
});

app.UseAuthorization();

app.UseSession();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Usuario}/{action=Login}/{id?}")
    .WithStaticAssets();


app.Run();
