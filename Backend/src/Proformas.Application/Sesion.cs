namespace Proformas.Application;

public sealed record Sesion(string Empresa, string Usuario, int Anio, int Mes, string? IdSesion = null)
{
    public string Identidad => string.IsNullOrEmpty(IdSesion) ? $"WEB|API|{Usuario}" : $"WEB|{IdSesion}|{Usuario}";
}
