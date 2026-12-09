$ErrorActionPreference = 'Continue'
Write-Host ''
Write-Host '==============================================================' -ForegroundColor Cyan
Write-Host 'INFORME DE DIAGNOSTICO - WEB FINAL' -ForegroundColor Cyan
Write-Host '==============================================================' -ForegroundColor Cyan
Write-Host 'Solo consulta el equipo. No cambia politicas ni desactiva protecciones.'
Write-Host "Equipo: $env:COMPUTERNAME   Usuario: $env:USERNAME"
Write-Host "Fecha: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"

$dll = Join-Path $PSScriptRoot 'bin\Debug\net10.0\PaginaWebOficial.dll'
if (Test-Path -LiteralPath $dll) {
    Write-Host "`nDLL: $dll" -ForegroundColor Green
    Get-FileHash -LiteralPath $dll -Algorithm SHA256 | Format-List
    Get-AuthenticodeSignature -FilePath $dll | Select-Object Status, StatusMessage, SignerCertificate | Format-List
    try {
      Get-Item -LiteralPath $dll -Stream * -ErrorAction Stop | Format-Table -AutoSize
    } catch { Write-Host 'No se pudieron consultar flujos NTFS.' }
} else {
    Write-Host "`nNo se encuentra DLL compilada en $dll" -ForegroundColor Yellow
}

Write-Host "`nEstado de Smart App Control (si Windows expone el valor):" -ForegroundColor Cyan
try {
  $sac = Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -Name 'VerifiedAndReputablePolicyState' -ErrorAction Stop
  switch ([int]$sac.VerifiedAndReputablePolicyState) {
    0 { 'Estado 0: Desactivado' }
    1 { 'Estado 1: Activado' }
    2 { 'Estado 2: Evaluacion' }
    default { "Estado no reconocido: $($sac.VerifiedAndReputablePolicyState)" }
  }
} catch { Write-Host 'No se pudo leer el estado (puede no estar disponible en esta edicion/compilacion).' }

Write-Host "`nPoliticas App Control disponibles (si CiTool existe):" -ForegroundColor Cyan
$ci = Get-Command 'CiTool.exe' -ErrorAction SilentlyContinue
if ($ci) { & $ci.Source -lp 2>&1 | Select-Object -First 80 } else { Write-Host 'CiTool.exe no esta disponible en este Windows.' }

$since = (Get-Date).AddDays(-3)
$channels = @(
  @{ Name = 'Microsoft-Windows-CodeIntegrity/Operational'; Ids = @(3077,3076,3089,3033,3004) },
  @{ Name = 'Microsoft-Windows-AppLocker/EXE and DLL'; Ids = @(8004,8003,8002) }
)
foreach ($ch in $channels) {
  Write-Host "`nEventos de $($ch.Name):" -ForegroundColor Cyan
  try {
    $evs = Get-WinEvent -FilterHashtable @{ LogName=$ch.Name; Id=$ch.Ids; StartTime=$since } -MaxEvents 40 -ErrorAction Stop
    if (-not $evs) { Write-Host 'No hay eventos coincidentes en los ultimos 3 dias.' }
    foreach ($ev in $evs) {
      Write-Host "`n[$($ev.TimeCreated)] ID $($ev.Id)"
      Write-Host $ev.Message
    }
  } catch { Write-Host "No se pudo consultar el registro: $($_.Exception.Message)" -ForegroundColor Yellow }
}
Write-Host "`nComo interpretar:" -ForegroundColor Cyan
Write-Host '3077 = bloqueo de App Control aplicado; 3076 = se habria bloqueado en modo auditoria.'
Write-Host '8004 = AppLocker bloqueo un EXE/DLL. El administrador debe revisar la regla/politica indicada.'
Write-Host 'Si el evento identifica Smart App Control en un equipo personal, revisa Seguridad de Windows > Control de aplicaciones y navegador. No cambies esta proteccion sin comprender las consecuencias.'
Write-Host 'Si el equipo esta administrado por escuela/empresa, solicita al administrador autorizar la DLL o firmar el proyecto con un certificado confiable.'
