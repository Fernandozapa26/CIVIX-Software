<#
.SYNOPSIS
  Mide el tiempo de respuesta de las consultas principales de la API de CIVIX (RNF-008: 2 s o menos).

.DESCRIPTION
  Inicia sesión con una cuenta de prueba, hace una llamada de calentamiento a cada consulta y luego la
  repite varias veces midiendo el tiempo con un cronómetro. Guarda el detalle en CSV y un resumen en
  Markdown en docs/evidence/resultados. Solo hace consultas GET: no modifica datos.

  Requisitos: la API corriendo (dotnet run) y la base con los scripts 001 a 006 (cuentas del script 002).

.EXAMPLE
  .\scripts\verificacion\medir-rendimiento.ps1
  .\scripts\verificacion\medir-rendimiento.ps1 -ApiUrl http://localhost:5067 -Repeticiones 20
#>
param(
    [string]$ApiUrl = 'http://localhost:5067',
    [int]$Repeticiones = 10,
    [string]$Correo = 'admin@civix.co',
    [string]$Password = 'Admin123',
    [int]$UmbralMs = 2000
)

$ErrorActionPreference = 'Stop'
$raiz = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$salida = Join-Path $raiz 'docs\evidence\resultados'
New-Item -ItemType Directory -Force $salida | Out-Null
$fecha = Get-Date -Format 'yyyyMMdd_HHmm'

# 1. Salud e inicio de sesión
$salud = Invoke-WebRequest -UseBasicParsing "$ApiUrl/health"
Write-Host "GET /health -> $($salud.StatusCode) $($salud.Content)"

$cuerpo = @{ correo = $Correo; password = $Password } | ConvertTo-Json
$login = Invoke-RestMethod -Method Post -Uri "$ApiUrl/api/auth/login" -ContentType 'application/json' -Body $cuerpo
$cabeceras = @{ Authorization = "Bearer $($login.token)" }
Write-Host "Sesión iniciada como $Correo"

# 2. Consultas principales (las que cargan cada módulo)
$consultas = @(
    '/api/inicio',
    '/api/obras',
    '/api/avances',
    '/api/cotizaciones',
    '/api/materiales',
    '/api/usuarios',
    '/api/catalogos/obras'
)
$obras = Invoke-RestMethod -Uri "$ApiUrl/api/obras" -Headers $cabeceras
$primeraObra = @($obras) | Select-Object -First 1
if ($primeraObra -and $primeraObra.id) { $consultas += "/api/obras/$($primeraObra.id)/materiales" }

$detalle = @()
foreach ($ruta in $consultas) {
    Invoke-WebRequest -UseBasicParsing -Uri "$ApiUrl$ruta" -Headers $cabeceras | Out-Null   # calentamiento
    for ($i = 1; $i -le $Repeticiones; $i++) {
        $reloj = [System.Diagnostics.Stopwatch]::StartNew()
        $r = Invoke-WebRequest -UseBasicParsing -Uri "$ApiUrl$ruta" -Headers $cabeceras
        $reloj.Stop()
        $detalle += [pscustomobject]@{
            Consulta = "GET $ruta"; Intento = $i; Estado = $r.StatusCode
            Bytes = $r.RawContentLength; Milisegundos = [math]::Round($reloj.Elapsed.TotalMilliseconds, 1)
        }
    }
}
$detalle | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $salida "RNF-008_detalle_$fecha.csv")

# 3. Resumen
$resumen = $detalle | Group-Object Consulta | ForEach-Object {
    $ms = $_.Group.Milisegundos | Sort-Object
    $p95 = $ms[[math]::Ceiling(0.95 * $ms.Count) - 1]
    [pscustomobject]@{
        Consulta = $_.Name
        Minimo   = ($ms | Measure-Object -Minimum).Minimum
        Promedio = [math]::Round(($ms | Measure-Object -Average).Average, 1)
        P95      = $p95
        Maximo   = ($ms | Measure-Object -Maximum).Maximum
        Resultado = if ((($ms | Measure-Object -Maximum).Maximum) -le $UmbralMs) { 'Cumple' } else { 'No cumple' }
    }
}
$resumen | Format-Table -AutoSize

$equipo = Get-CimInstance Win32_ComputerSystem
$cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1).Name
$so = (Get-CimInstance Win32_OperatingSystem).Caption
$global = if ($resumen.Resultado -contains 'No cumple') { 'NO CUMPLE' } else { 'CUMPLE' }

$md = @()
$md += "# RNF-008 - Medición de tiempos de respuesta"
$md += ""
$md += "- Fecha: $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
$md += "- Equipo: $($equipo.Model), $cpu, $([math]::Round($equipo.TotalPhysicalMemory / 1GB, 1)) GB RAM, $so"
$md += "- API: $ApiUrl (SQL Server LocalDB), usuario $Correo"
$md += "- Método: 1 llamada de calentamiento y $Repeticiones mediciones por consulta con cronómetro en PowerShell"
$md += "- Umbral: $UmbralMs ms por respuesta (se evalúa el máximo)"
$md += "- Resultado global: **$global**"
$md += ""
$md += "| Consulta | Mínimo (ms) | Promedio (ms) | P95 (ms) | Máximo (ms) | Resultado |"
$md += "|---|---|---|---|---|---|"
foreach ($f in $resumen) { $md += "| $($f.Consulta) | $($f.Minimo) | $($f.Promedio) | $($f.P95) | $($f.Maximo) | $($f.Resultado) |" }
$md | Set-Content -Encoding UTF8 (Join-Path $salida "RNF-008_resumen_$fecha.md")

Write-Host ""
Write-Host "Resultado global: $global"
Write-Host "Archivos en $salida"
