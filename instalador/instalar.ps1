# Digoo - by @Havylliard (8bits.tec.br)
# Instalador do leitor leve de temperatura para display DIGOO VID_5131&PID_2007.
# Execute como administrador: clique com o botao direito em instalar.bat > Executar como administrador.

$ErrorActionPreference = 'Stop'
$Destino = 'C:\DigooLeve'
$Raiz = Split-Path -Parent $PSScriptRoot

Write-Host '== Digoo - by @Havylliard ==' -ForegroundColor Cyan

# 1) Confere se o display compativel esta conectado
$display = Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
    Where-Object InstanceId -like '*VID_5131&PID_2007*'
if (-not $display) {
    Write-Host 'Display VID_5131&PID_2007 nao encontrado. Confira o cabo USB interno do water cooler.' -ForegroundColor Yellow
    Write-Host 'A instalacao continua mesmo assim; o leitor tenta reconectar sozinho.'
} else {
    Write-Host 'Display compativel encontrado.'
}

# 2) Instala o LibreHardwareMonitor (leitura do sensor) se ainda nao tiver
$dll = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter 'LibreHardwareMonitorLib.dll' -ErrorAction SilentlyContinue |
    Select-Object -First 1
if (-not $dll) {
    Write-Host 'Instalando LibreHardwareMonitor via winget...'
    winget install --id LibreHardwareMonitor.LibreHardwareMonitor --accept-source-agreements --accept-package-agreements
    $dll = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter 'LibreHardwareMonitorLib.dll' -ErrorAction SilentlyContinue |
        Select-Object -First 1
}
if (-not $dll) { throw 'Nao encontrei LibreHardwareMonitorLib.dll apos a instalacao.' }

# 3) Copia DLLs e codigo-fonte para C:\DigooLeve
New-Item -ItemType Directory -Force $Destino | Out-Null
Copy-Item (Join-Path $dll.DirectoryName '*.dll') $Destino -Force
$config = Join-Path $dll.DirectoryName 'LibreHardwareMonitorLib.dll.config'
if (Test-Path $config) { Copy-Item $config (Join-Path $Destino 'DigooLeve.exe.config') -Force }
Copy-Item (Join-Path $Raiz 'src\DigooLeve.cs') $Destino -Force
Copy-Item (Join-Path $Raiz 'assets\digoo-8b.ico') $Destino -Force

# 4) Compila o executavel
Write-Host 'Compilando DigooLeve.exe...'
Stop-ScheduledTask -TaskName DigooLeve -ErrorAction SilentlyContinue
Stop-Process -Name DigooLeve -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /target:winexe /platform:x64 `
    /win32icon:"$Destino\digoo-8b.ico" /out:"$Destino\DigooLeve.exe" `
    /reference:"$Destino\LibreHardwareMonitorLib.dll" "$Destino\DigooLeve.cs"
if ($LASTEXITCODE -ne 0) { throw "Compilacao falhou (codigo $LASTEXITCODE)." }

# 5) Pergunta antes de tirar o aplicativo original da inicializacao (com backup)
$resposta = Read-Host 'Tirar o DIGOO Display original da inicializacao do Windows? (S/N)'
if ($resposta -match '^[sS]') {
    $backup = Join-Path $Destino 'backup-inicializacao.txt'
    "Backup da inicializacao - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" | Out-File $backup -Encoding utf8
    Get-Process -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -like 'C:\Program Files\DIGOO Display*' } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    foreach ($chave in 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run',
                       'HKLM:\Software\Microsoft\Windows\CurrentVersion\Run',
                       'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run') {
        if (Test-Path $chave) {
            $props = Get-ItemProperty $chave
            foreach ($nome in $props.PSObject.Properties.Name) {
                if ($props.$nome -is [string] -and $props.$nome -match 'DIGOO') {
                    "$chave :: $nome = $($props.$nome)" | Out-File $backup -Append -Encoding utf8
                    Remove-ItemProperty $chave $nome -ErrorAction SilentlyContinue
                }
            }
        }
    }
    Get-ScheduledTask -ErrorAction SilentlyContinue |
        Where-Object { $_.TaskName -ne 'DigooLeve' -and ($_.Actions.Execute -join ' ') -match 'DIGOO' } |
        ForEach-Object {
            "Tarefa desativada: $($_.TaskName)" | Out-File $backup -Append -Encoding utf8
            Disable-ScheduledTask -TaskName $_.TaskName | Out-Null
        }
    Write-Host "Original fora da inicializacao. Backup em $backup"
}

# 6) Tarefa agendada no logon e primeira execucao
$acao = New-ScheduledTaskAction -Execute "$Destino\DigooLeve.exe" -WorkingDirectory $Destino
$gatilho = New-ScheduledTaskTrigger -AtLogOn
$principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -RunLevel Highest -LogonType Interactive
Register-ScheduledTask -TaskName DigooLeve -Action $acao -Trigger $gatilho -Principal $principal -Force | Out-Null
Start-ScheduledTask -TaskName DigooLeve

Write-Host ''
Write-Host 'Pronto! O display deve mostrar a temperatura da CPU em alguns segundos.' -ForegroundColor Green
Write-Host "Log: $Destino\DigooLeve.log"
Write-Host 'Para remover: execute desinstalar.ps1 como administrador.'
