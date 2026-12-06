<#
.SYNOPSIS
    Verificación de usuarios y credenciales de Keycloak para Ferretería Joel.

.DESCRIPTION
    Complemento de Scripts/01-usuarios.sql (que ya integra la migración de
    apellidos y la auditoría numérica).

    - Comprueba que los usuarios sembrados existan en el realm 'ferreteria'.
    - NO elimina usuarios ni cambia contraseñas.
    - Verifica que jrios/admin123 y mlopez/clave123 puedan obtener token (ROPC).

    Ejecutar:
        powershell -ExecutionPolicy Bypass -File Scripts\migrar_usuarios_apellidos.ps1
#>

[CmdletBinding()]
param(
    [string] $KeycloakUrl = 'http://localhost:8081',
    [string] $Realm = 'ferreteria',
    [string] $AdminUser = 'admin',
    [string] $AdminPassword = 'admin',
    [string] $WebClientId = 'ferreteria-web'
)

$ErrorActionPreference = 'Stop'

function Obtener-TokenAdmin {
    $body = @{
        client_id  = 'admin-cli'
        username   = $AdminUser
        password   = $AdminPassword
        grant_type = 'password'
    }

    $respuesta = Invoke-RestMethod `
        -Uri "$KeycloakUrl/realms/master/protocol/openid-connect/token" `
        -Method Post -Body $body -ContentType 'application/x-www-form-urlencoded'

    return $respuesta.access_token
}

function Obtener-Usuarios {
    param([string] $Token)

    $headers = @{ Authorization = "Bearer $Token" }

    return @(Invoke-RestMethod `
        -Uri "$KeycloakUrl/admin/realms/$Realm/users?max=1000" `
        -Headers $headers)
}

function Probar-Login {
    param(
        [string] $Usuario,
        [string] $Contrasena
    )

    $body = @{
        client_id  = $WebClientId
        username   = $Usuario
        password   = $Contrasena
        grant_type = 'password'
    }

    try {
        $respuesta = Invoke-RestMethod `
            -Uri "$KeycloakUrl/realms/$Realm/protocol/openid-connect/token" `
            -Method Post -Body $body -ContentType 'application/x-www-form-urlencoded'

        return [pscustomobject]@{
            Usuario = $Usuario
            OK      = -not [string]::IsNullOrWhiteSpace($respuesta.access_token)
            Detalle = 'Token obtenido'
        }
    }
    catch {
        $codigo = $_.Exception.Response.StatusCode.value__
        return [pscustomobject]@{
            Usuario = $Usuario
            OK      = $false
            Detalle = "HTTP $codigo - $($_.ErrorDetails.Message)"
        }
    }
}

$tokenAdmin = Obtener-TokenAdmin
$usuarios = Obtener-Usuarios -Token $tokenAdmin

Write-Host "Realm: $Realm"
Write-Host "Usuarios registrados: $($usuarios.Count)"
$usuarios | Select-Object username, email, enabled | Format-Table -AutoSize | Out-String | Write-Host

$esperados = @('jrios', 'mlopez', 'cmendoza', 'agutierrez',
               'lfernandez', 'sramirez', 'dtorres', 'lvargas',
               'pcastillo', 'erojas')
$faltantes = @($esperados | Where-Object { $usuarios.username -notcontains $_ })

if ($faltantes.Count -gt 0) {
    Write-Warning "Usuarios esperados que faltan: $($faltantes -join ', ')"
}

Write-Host 'Verificación de credenciales (no se modifican):'
$credenciales = @(
    @{ Usuario = 'jrios';  Contrasena = 'admin123' },
    @{ Usuario = 'mlopez'; Contrasena = 'clave123' }
)

$resultados = foreach ($credencial in $credenciales) {
    Probar-Login -Usuario $credencial.Usuario -Contrasena $credencial.Contrasena
}

$resultados | Format-Table -AutoSize | Out-String | Write-Host

if ($faltantes.Count -gt 0 -or ($resultados | Where-Object { -not $_.OK }).Count -gt 0) {
    throw 'La verificación de Keycloak no terminó correctamente. Revise la salida.'
}

Write-Host 'Verificación de Keycloak completada: usuarios sembrados presentes y credenciales válidas.'
