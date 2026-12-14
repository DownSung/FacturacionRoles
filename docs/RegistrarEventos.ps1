#Requires -RunAsAdministrator
# Opcional. Registrar una fuente en el Visor de eventos de Windows una sola vez.
$ErrorActionPreference = 'Stop'
if (-not [System.Diagnostics.EventLog]::SourceExists('FacturacionRoles')) {
    New-EventLog -LogName Application -Source 'FacturacionRoles'
}
Write-Output 'Fuente FacturacionRoles disponible en el registro de aplicaciones.'
