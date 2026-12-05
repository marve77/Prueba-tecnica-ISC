using Proformas.Api;
using Proformas.Application;
using Proformas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<EscenarioOptions>(builder.Configuration.GetSection("Escenario"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<EscenarioOptions>>().Value.Parametros);
builder.Services.AddSingleton<IPermisos, PermisosEscenario>();
builder.Services.Configure<ResultadosFijosOptions>(builder.Configuration.GetSection("Escenario:ResultadosFijos"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ResultadosFijosOptions>>().Value);
builder.Services.AddSingleton<ConexionSql>();
builder.Services.AddScoped<VerificadorBaseDatos>();
builder.Services.AddScoped<IDocumentosRepository, DocumentosRepository>();
builder.Services.AddScoped<DocumentosService>();
builder.Services.AddScoped<ICabeceraRepository, CabeceraRepository>();
builder.Services.AddScoped<CabeceraService>();
builder.Services.AddScoped<IPreciosLineaRepository, PreciosLineaRepository>();
builder.Services.AddScoped<PreciosLineaService>();
builder.Services.AddScoped<IAltaLineasRepository, AltaLineasRepository>();
builder.Services.AddScoped<AltaLineasService>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ErrorHandler>();
builder.Services.AddCors(options => options.AddPolicy("FlutterLocal", policy =>
    policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
        .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseCors("FlutterLocal");
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health/database", async (VerificadorBaseDatos database, CancellationToken cancellationToken) =>
{
    await database.VerificarAsync(cancellationToken);
    return Results.Ok(new { estado = "disponible" });
}).WithTags("Diagnóstico");

var proformas = app.MapGroup("/api/proformas").WithTags("Proformas").AddEndpointFilter<FiltroSesion>();
proformas.MapGet("/tipos", (HttpContext http, DocumentosService service, CancellationToken ct) =>
    service.ListarTiposAsync((Sesion)http.Items[typeof(Sesion)]!, ct));
proformas.MapGet("/", (HttpContext http, DocumentosService service, CancellationToken ct) =>
    service.ListarAsync((Sesion)http.Items[typeof(Sesion)]!, ct));
proformas.MapPost("/", async (CrearProformaSolicitud solicitud, HttpContext http, DocumentosService service, CancellationToken ct) =>
    Results.Json(await service.CrearAsync((Sesion)http.Items[typeof(Sesion)]!, solicitud, ct), statusCode: StatusCodes.Status201Created));
proformas.MapGet("/clientes/{cliente}", (string cliente, HttpContext http, CabeceraService service, CancellationToken ct) => service.ClienteAsync((Sesion)http.Items[typeof(Sesion)]!, cliente, ct));
proformas.MapGet("/vendedores/{vendedor:int}", async (int vendedor, HttpContext http, CabeceraService service, CancellationToken ct) => Results.Ok(new { existe = await service.ExisteVendedorAsync((Sesion)http.Items[typeof(Sesion)]!, vendedor, ct) }));
proformas.MapGet("/vendedores/{vendedor:int}/nombre", async (int vendedor, HttpContext http, CabeceraService service, CancellationToken ct) => Results.Ok(new { nombre = await service.NombreVendedorAsync((Sesion)http.Items[typeof(Sesion)]!, vendedor, ct) }));
proformas.MapGet("/bodegas/{bodega}", async (string bodega, HttpContext http, CabeceraService service, CancellationToken ct) => Results.Ok(new { existe = await service.ExisteBodegaAsync((Sesion)http.Items[typeof(Sesion)]!, bodega, ct) }));
proformas.MapPost("/{tipo}/{numero}/abrir", (string tipo, string numero, HttpContext http, CabeceraService service, CancellationToken ct) => service.AbrirAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, ct));
proformas.MapPost("/{tipo}/{numero}/precio-linea", (string tipo, string numero, PrecioLineaSolicitud solicitud, HttpContext http, PreciosLineaService service, CancellationToken ct) => service.ConsultarAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud, ct));
proformas.MapGet("/{tipo}/{numero}/lineas", (string tipo, string numero, HttpContext http, AltaLineasService service, CancellationToken ct) => service.ConsultarEstadoAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, ct));
proformas.MapPost("/{tipo}/{numero}/lineas/preparar", (string tipo, string numero, PrepararLineaSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.PrepararAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud, ct));
proformas.MapPost("/{tipo}/{numero}/lineas/precio", (string tipo, string numero, ConsultaAltaSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.ConsultarPrecioAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud, ct));
proformas.MapPost("/{tipo}/{numero}/lineas", (string tipo, string numero, AgregarLineaSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.AgregarAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud, ct));
proformas.MapPost("/{tipo}/{numero}/lineas/{item:int}/preparar-modificacion", (string tipo, string numero, int item, PrepararModificacionSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.PrepararModificacionAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, item, solicitud, ct));
proformas.MapPost("/{tipo}/{numero}/lineas/{item:int}/calcular-modificacion", (string tipo, string numero, int item, ModificarLineaSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.CalcularModificacionAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, item, solicitud, ct));
proformas.MapPut("/{tipo}/{numero}/lineas/{item:int}", (string tipo, string numero, int item, ModificarLineaSolicitud solicitud, HttpContext http, AltaLineasService service, CancellationToken ct) => service.ModificarAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, item, solicitud, ct));
proformas.MapPut("/{tipo}/{numero}/cliente", (string tipo, string numero, SeleccionarClienteSolicitud solicitud, HttpContext http, CabeceraService service, CancellationToken ct) => service.SeleccionarClienteAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud.Cliente, ct));
proformas.MapPost("/{tipo}/{numero}/recalcular-condicion", (string tipo, string numero, RecalculoCondicionSolicitud solicitud, HttpContext http, CabeceraService service, CancellationToken ct) => service.RecalcularCondicionAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, solicitud, ct));
proformas.MapPut("/{tipo}/{numero}/cabecera", async (string tipo, string numero, CabeceraSolicitud datos, HttpContext http, CabeceraService service, CancellationToken ct) =>
{
    await service.ActualizarAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, datos, ct);
    return Results.NoContent();
});
proformas.MapPost("/{tipo}/{numero}/liberar", async (string tipo, string numero, HttpContext http, DocumentosService service, CancellationToken ct) =>
{
    await service.LiberarAsync((Sesion)http.Items[typeof(Sesion)]!, tipo, numero, ct);
    return Results.NoContent();
});
app.Run();

public partial class Program;
