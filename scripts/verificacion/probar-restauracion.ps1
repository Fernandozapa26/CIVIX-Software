<#
.SYNOPSIS
  Prueba el procedimiento de respaldo y restauración (PRC-01) sin tocar la base CIVIX.

.DESCRIPTION
  1. Toma un respaldo completo de CIVIX con CHECKSUM en C:\Respaldos\CIVIX.
  2. Verifica el archivo con RESTORE VERIFYONLY.
  3. Lo restaura como una base aparte, CIVIX_Restaurada, con archivos nuevos.
  4. Compara el número de filas de cada tabla entre CIVIX y la copia restaurada.
  5. Borra CIVIX_Restaurada (salvo que se use -ConservarCopia) y deja el informe en docs/evidence/resultados.

  La base CIVIX solo se lee para tomar el respaldo; nunca se reemplaza.

.EXAMPLE
  .\scripts\verificacion\probar-restauracion.ps1
#>
param(
    [string]$Servidor = '(localdb)\MSSQLLocalDB',
    [string]$CarpetaRespaldos = 'C:\Respaldos\CIVIX',
    [switch]$ConservarCopia
)

$ErrorActionPreference = 'Stop'
$raiz = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$salida = Join-Path $raiz 'docs\evidence\resultados'
New-Item -ItemType Directory -Force $salida, $CarpetaRespaldos | Out-Null
$fecha = Get-Date -Format 'yyyyMMdd_HHmm'
$bak = Join-Path $CarpetaRespaldos "CIVIX_$fecha.bak"
$log = @()

function Sql([string]$consulta, [string]$base = 'master') {
    $r = & sqlcmd -S $Servidor -d $base -E -b -h -1 -W -s '|' -Q "SET NOCOUNT ON; $consulta"
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd falló: $consulta`n$r" }
    return @($r | Where-Object { $_ -and $_.Trim() })
}
function Paso([string]$texto) { $script:log += "$(Get-Date -Format 'HH:mm:ss') $texto"; Write-Host $texto }

$conteo = "SELECT t.name, SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0,1) GROUP BY t.name ORDER BY t.name"

# 1. Respaldo
$inicio = Get-Date
Sql "BACKUP DATABASE [CIVIX] TO DISK = N'$bak' WITH INIT, CHECKSUM" | Out-Null
$tam = [math]::Round((Get-Item $bak).Length / 1MB, 2)
Paso "1. Respaldo creado: $bak ($tam MB)"

# 2. Verificación del archivo
Sql "RESTORE VERIFYONLY FROM DISK = N'$bak' WITH CHECKSUM" | Out-Null
Paso "2. RESTORE VERIFYONLY: el respaldo es válido"

# 3. Restauración en una base aparte
$datos = @(Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))")[0].ToString().Trim()
$archivos = @(Sql "RESTORE FILELISTONLY FROM DISK = N'$bak'")
$moves = foreach ($linea in $archivos) {
    $c = $linea -split '\|'
    $ext = if ($c[2] -eq 'L') { 'ldf' } else { 'mdf' }
    "MOVE N'$($c[0])' TO N'$(Join-Path $datos "CIVIX_Restaurada_$($c[0]).$ext")'"
}
Sql "IF DB_ID('CIVIX_Restaurada') IS NOT NULL BEGIN ALTER DATABASE [CIVIX_Restaurada] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [CIVIX_Restaurada]; END" | Out-Null
$t = Measure-Command { Sql "RESTORE DATABASE [CIVIX_Restaurada] FROM DISK = N'$bak' WITH $($moves -join ', '), CHECKSUM, RECOVERY" | Out-Null }
Paso "3. Restaurada como CIVIX_Restaurada en $([math]::Round($t.TotalSeconds, 1)) s"

# 4. Comparación de filas por tabla
$orig = @{}; foreach ($l in Sql $conteo 'CIVIX') { $c = $l -split '\|'; $orig[$c[0]] = [long]$c[1] }
$rest = @{}; foreach ($l in Sql $conteo 'CIVIX_Restaurada') { $c = $l -split '\|'; $rest[$c[0]] = [long]$c[1] }
$tablas = @($orig.Keys + $rest.Keys | Sort-Object -Unique)
$filas = foreach ($n in $tablas) {
    [pscustomobject]@{ Tabla = $n; CIVIX = $orig[$n]; Restaurada = $rest[$n]; Igual = ($orig[$n] -eq $rest[$n]) }
}
$filas | Format-Table -AutoSize
$ok = -not ($filas.Igual -contains $false)
Paso "4. Tablas comparadas: $($tablas.Count); coinciden: $(@($filas | Where-Object Igual).Count)"

# 5. Limpieza
if (-not $ConservarCopia) {
    Sql "ALTER DATABASE [CIVIX_Restaurada] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [CIVIX_Restaurada]" | Out-Null
    Paso "5. CIVIX_Restaurada eliminada (el respaldo .bak se conserva)"
}
$total = [math]::Round(((Get-Date) - $inicio).TotalSeconds, 1)
$global = if ($ok) { 'EXITOSA' } else { 'CON DIFERENCIAS' }

$md = @()
$md += "# DAT-06 - Prueba de respaldo y restauración (PRC-01)"
$md += ""
$md += "- Fecha: $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
$md += "- Servidor: $Servidor"
$md += "- Respaldo: ``$bak`` ($tam MB, BACKUP con CHECKSUM)"
$md += "- Tiempo total: $total s"
$md += "- Resultado: **$global**"
$md += ""
$md += "## Pasos"
$md += ""
foreach ($l in $log) { $md += "- $l" }
$md += ""
$md += "## Filas por tabla"
$md += ""
$md += "| Tabla | CIVIX | CIVIX_Restaurada | Coincide |"
$md += "|---|---|---|---|"
foreach ($f in $filas) { $md += "| $($f.Tabla) | $($f.CIVIX) | $($f.Restaurada) | $(if ($f.Igual) { 'Sí' } else { 'No' }) |" }
$md | Set-Content -Encoding UTF8 (Join-Path $salida "DAT-06_restauracion_$fecha.md")

Write-Host ""
Write-Host "Resultado: $global  (informe en $salida)"
