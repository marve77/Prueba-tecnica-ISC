# Inicia la API usando la configuración local del contenedor de SQL Server.
$ErrorActionPreference = 'Stop'
$archivoEntorno = Join-Path $PSScriptRoot 'db/.env'
if (-not (Test-Path -LiteralPath $archivoEntorno)) {
    throw 'No se encontró Backend/db/.env. Configúralo según Backend/db/README.md.'
}

$opciones = @{}
foreach ($linea in Get-Content -LiteralPath $archivoEntorno) {
    if ($linea -match '^\s*(MSSQL_SA_PASSWORD|MSSQL_PORT)\s*=\s*(.*?)\s*$') {
        $valor = $Matches[2]
        if ($valor.Length -ge 2 -and (($valor.StartsWith('"') -and $valor.EndsWith('"')) -or ($valor.StartsWith("'") -and $valor.EndsWith("'")))) {
            $valor = $valor.Substring(1, $valor.Length - 2)
        }
        $opciones[$Matches[1]] = $valor
    }
}
if (-not $opciones['MSSQL_SA_PASSWORD']) {
    throw 'MSSQL_SA_PASSWORD no está configurada en Backend/db/.env.'
}
$puerto = if ($opciones['MSSQL_PORT']) { $opciones['MSSQL_PORT'] } else { '1433' }
$numeroPuerto = 0
if (-not [int]::TryParse($puerto, [ref]$numeroPuerto) -or $numeroPuerto -lt 1 -or $numeroPuerto -gt 65535) {
    throw 'MSSQL_PORT debe ser un puerto válido.'
}

$cadena = [System.Data.Common.DbConnectionStringBuilder]::new()
$cadena['Server'] = "127.0.0.1,$numeroPuerto"
$cadena['Database'] = 'Proformas'
$cadena['User ID'] = 'sa'
$cadena['Password'] = $opciones['MSSQL_SA_PASSWORD']
$cadena['Encrypt'] = 'True'
$cadena['TrustServerCertificate'] = 'True'

$anterior = $env:ConnectionStrings__Default
try {
    $env:ConnectionStrings__Default = $cadena.ConnectionString
    & dotnet run --project (Join-Path $PSScriptRoot 'src/Proformas.Api')
    if ($LASTEXITCODE -ne 0) { throw "El backend terminó con código $LASTEXITCODE." }
}
finally {
    $env:ConnectionStrings__Default = $anterior
    $cadena.Clear()
    $opciones.Remove('MSSQL_SA_PASSWORD')
}
