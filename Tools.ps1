$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$ProgressPreference = 'SilentlyContinue'

function Invoke-SystemTool([string]$Name, [string[]]$Arguments) {
    $path = Join-Path ([Environment]::SystemDirectory) $Name
    & $path @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "$Name terminou com o código $LASTEXITCODE."
    }
}

function Invoke-WinGet([string[]]$Arguments) {
    $winget = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe'
    if (-not (Test-Path -LiteralPath $winget)) {
        throw 'O WinGet requer a aplicação Instalador de Aplicações da Microsoft Store.'
    }
    & $winget @Arguments --disable-interactivity | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "O WinGet terminou com o código $LASTEXITCODE. Consulta o resultado acima."
    }
}

function Get-TemporaryFiles {
    $root = Get-Item -LiteralPath ([IO.Path]::GetTempPath())
    $profile = [IO.Path]::GetFullPath($env:LOCALAPPDATA).TrimEnd('\') + '\'
    if (-not $root.FullName.StartsWith($profile, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'A pasta temporária está fora dos dados locais deste perfil.'
    }
    for ($ancestor = $root; $null -ne $ancestor; $ancestor = $ancestor.Parent) {
        if ($ancestor.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'A pasta temporária está num caminho redirecionado.'
        }
    }
    $limit = (Get-Date).AddDays(-7)
    Get-ChildItem -LiteralPath $root.FullName -File | Where-Object {
        $_.LastWriteTime -lt $limit -and -not ($_.Attributes -band [IO.FileAttributes]::ReparsePoint)
    }
}

$exitCode = 0
try {
    switch ($task) {
        'system' {
            $os = Get-CimInstance Win32_OperatingSystem
            $cpus = (Get-CimInstance Win32_Processor).Name -join ' / '
            $gpus = (Get-CimInstance Win32_VideoController).Name -join ' / '
            @(
                "Windows   $($os.Caption) · build $($os.BuildNumber)"
                "CPU       $cpus"
                "GPU       $gpus"
                ('Memória   {0:N1} GB' -f ($os.TotalVisibleMemorySize / 1MB))
            ) | Out-Host
            Get-CimInstance Win32_LogicalDisk -Filter 'DriveType = 3' |
                Select-Object DeviceID, VolumeName, @{ N='Livre (GB)'; E={ [math]::Round($_.FreeSpace / 1GB, 1) }},
                    @{ N='Capacidade (GB)'; E={ [math]::Round($_.Size / 1GB, 1) }} | Format-Table -AutoSize
        }
        'post-export' {
            $name = 'Digiwise-Programas-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
            $directory = New-Item -ItemType Directory -Path (Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) $name)
            $destination = Join-Path $directory.FullName 'programas.json'
            Invoke-WinGet -Arguments @('export', '--output', $destination, '--source', 'winget')
            $destination
        }
        'post-import' {
            $source = Join-Path $value 'programas.json'
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw 'A pasta selecionada não contém programas.json.' }
            $manifest = Get-Content -LiteralPath $source -Raw | ConvertFrom-Json
            if (-not $manifest.Sources -or @($manifest.Sources | Where-Object { $_.SourceDetails.Identifier -ne 'Microsoft.Winget.Source_8wekyb3d8bbwe' -or $_.SourceDetails.Argument.TrimEnd('/') -ne 'https://cdn.winget.microsoft.com/cache' }).Count) {
                throw 'A lista tem de usar exclusivamente o catálogo oficial WinGet.'
            }
            Invoke-WinGet -Arguments @('import', '--import-file', $source, '--ignore-unavailable')
        }
        'install'   { Invoke-WinGet -Arguments @('install', '--id', $value, '--exact', '--source', 'winget') }
        'apps'      { Invoke-WinGet -Arguments @('list', '--source', 'winget') }
        'updates'   { Invoke-WinGet -Arguments @('upgrade', '--source', 'winget') }
        'upgrade'   { Invoke-WinGet -Arguments @('upgrade', '--id', $value, '--exact', '--source', 'winget') }
        'uninstall' { Invoke-WinGet -Arguments @('uninstall', '--id', $value, '--exact', '--source', 'winget') }
        'temp' {
            $files = @(Get-TemporaryFiles)
            $bytes = ($files | Measure-Object -Property Length -Sum).Sum
            '{0} ficheiro(s) com mais de 7 dias · {1:N1} MB' -f $files.Count, ($bytes / 1MB)
        }
        'clean' {
            Add-Type -AssemblyName Microsoft.VisualBasic
            $removed = 0
            $skipped = 0
            foreach ($file in @(Get-TemporaryFiles)) {
                try {
                    [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteFile($file.FullName, 'OnlyErrorDialogs', 'SendToRecycleBin', 'ThrowException')
                    $removed++
                } catch {
                    $skipped++
                    Write-Output "Ignorado: $($file.Name) · $($_.Exception.Message)"
                }
            }
            "Movidos para a Reciclagem: $removed. Ignorados: $skipped."
            if ($skipped -gt 0) { $exitCode = 2 }
        }
        'disk' { Get-PhysicalDisk | Select-Object FriendlyName, MediaType, HealthStatus, OperationalStatus | Format-Table -AutoSize }
        'drivers' {
            Get-CimInstance Win32_PnPSignedDriver | Where-Object DeviceName |
                Sort-Object DeviceName | Select-Object DeviceName, DriverVersion, DriverProviderName |
                Format-Table -AutoSize | Out-String -Width 200
        }
        'battery' {
            $outputPath = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) ('Digiwise-Bateria-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.html')
            Invoke-SystemTool 'powercfg.exe' @('/batteryreport', '/output', $outputPath)
            $outputPath
        }
        'win11' {
            Get-Tpm | Select-Object TpmPresent, TpmReady | Format-List | Out-Host
            Get-CimInstance -Namespace 'root\CIMV2\Security\MicrosoftTpm' -ClassName Win32_Tpm |
                Select-Object SpecVersion | Format-List | Out-Host
            try { "Arranque Seguro ativo: $(Confirm-SecureBootUEFI)" } catch { 'Arranque Seguro indisponível ou em modo Legacy.' }
            'RAM instalada: {0:N1} GB' -f ((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
            'A compatibilidade completa exige a validação do processador e dos restantes requisitos.'
        }
        'network' {
            try {
                $ping = [Net.NetworkInformation.Ping]::new()
                try {
                    $reply = $ping.Send('www.microsoft.com', 2500)
                    if ($reply.Status -eq 'Success') { "Latência ICMP: $($reply.RoundtripTime) ms" }
                    else { "ICMP: $($reply.Status)" }
                } finally { $ping.Dispose() }
            } catch { 'ICMP indisponível.' }
            $watch = [Diagnostics.Stopwatch]::StartNew()
            $http = Invoke-WebRequest -Uri 'https://www.microsoft.com' -Method Head -UseBasicParsing -TimeoutSec 12
            "HTTPS: $($http.StatusCode) · $($watch.ElapsedMilliseconds) ms"
        }
        'cpu' {
            $buffer = [byte[]]::new(1MB)
            $sha = [Security.Cryptography.SHA256]::Create()
            try {
                $null = $sha.ComputeHash($buffer)
                $timer = [Diagnostics.Stopwatch]::StartNew()
                $iterations = 0
                do {
                    $null = $sha.ComputeHash($buffer)
                    $iterations++
                } while ($timer.Elapsed.TotalSeconds -lt 3)
                'SHA-256 · {0:N1} MB/s' -f ($iterations / $timer.Elapsed.TotalSeconds)
            } finally { $sha.Dispose() }
        }
        'memory' {
            $source = [byte[]]::new(128MB)
            $target = [byte[]]::new($source.Length)
            [Array]::Copy($source, $target, $source.Length)
            $timer = [Diagnostics.Stopwatch]::StartNew()
            $iterations = 0
            do {
                [Array]::Copy($source, $target, $source.Length)
                $iterations++
            } while ($timer.Elapsed.TotalSeconds -lt 3)
            'Cópia em memória · {0:N2} GB/s' -f ($iterations * ($source.Length / 1GB) / $timer.Elapsed.TotalSeconds)
        }
        'devices' {
            Get-PnpDevice -PresentOnly | Sort-Object Class, FriendlyName |
                Select-Object Status, Class, FriendlyName | Format-Table -AutoSize | Out-String -Width 180
        }
        'checkdisk' { Invoke-SystemTool 'chkdsk.exe' @($env:SystemDrive, '/scan') }
        'repair' {
            Invoke-SystemTool 'Dism.exe' @('/Online', '/Cleanup-Image', '/RestoreHealth')
            Invoke-SystemTool 'sfc.exe' @('/scannow')
        }
        'restore' {
            $name = "Digiwise $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
            Checkpoint-Computer -Description $name -RestorePointType 'MODIFY_SETTINGS'
            if (-not (Get-ComputerRestorePoint | Where-Object Description -eq $name)) {
                throw 'O Windows não confirmou a criação do ponto. Verifica a Proteção do Sistema e o intervalo desde o último ponto.'
            }
            "Criado: $name"
        }
        'backup' {
            $name = 'Digiwise-Drivers-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
            $folder = New-Item -ItemType Directory -Path (Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) $name)
            Export-WindowsDriver -Online -Destination $folder.FullName | Select-Object Driver, ProviderName, Version
            $folder.FullName
        }
        'driver-import' { Invoke-SystemTool 'pnputil.exe' @('/add-driver', (Join-Path $value '*.inf'), '/subdirs', '/install') }
        default { throw 'Operação desconhecida.' }
    }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    $exitCode = 1
}

if ($task -in 'win11', 'checkdisk', 'repair', 'restore', 'backup', 'driver-import') {
    $null = Read-Host 'Prima Enter para voltar ao Digiwise PC Optimizer'
}
exit $exitCode
