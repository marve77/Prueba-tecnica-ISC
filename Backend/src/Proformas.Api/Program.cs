using Proformas.Api;
using Proformas.Application;
using Proformas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.Configure<EscenarioOptions>(builder.Configuration.GetSection("Escenario"));
builder.Services.AddSingleton<IPermisos, PermisosEscenario>();
builder.Services.AddSingleton<ConexionSql>();
builder.Services.AddScoped<VerificadorBaseDatos>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ErrorHandler>();

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health/database", async (VerificadorBaseDatos database, CancellationToken cancellationToken) =>
{
    await database.VerificarAsync(cancellationToken);
    return Results.Ok(new { estado = "disponible" });
}).WithTags("Diagnóstico");

app.MapGroup("/api/proformas").WithTags("Proformas").AddEndpointFilter<FiltroSesion>();
app.Run();

public partial class Program;
