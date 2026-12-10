param([Parameter(Mandatory)][string]$Salida)

$ErrorActionPreference = 'Stop'
$Salida = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Salida)
$generacion = Join-Path $PSScriptRoot 'generacion'
$publicacion = Join-Path $generacion 'publicacion'
$dotnet = (Get-Command dotnet).Source
$raizDotnet = Split-Path $dotnet
$version = Get-ChildItem "$raizDotnet\shared\Microsoft.WindowsDesktop.App" -Directory |
    Where-Object { $_.Name -match '^10\.0\.\d+$' -and
        (Test-Path "$raizDotnet\shared\Microsoft.NETCore.App\$($_.Name)") -and
        (Test-Path "$raizDotnet\host\fxr\$($_.Name)") } |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1 -ExpandProperty Name
if (-not $version) { throw 'Instalá el SDK y el entorno de escritorio de .NET 10 para Windows x64.' }

dotnet publish "$PSScriptRoot\..\CSharp\DesarrolloSocial\DesarrolloSocial.csproj" -c Release --self-contained false -o $publicacion
if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación.' }

$runtime = Join-Path $publicacion 'runtime'
New-Item -ItemType Directory -Force "$runtime\host\fxr", "$runtime\shared\Microsoft.NETCore.App",
    "$runtime\shared\Microsoft.WindowsDesktop.App", (Split-Path $Salida) | Out-Null
Copy-Item $dotnet,"$raizDotnet\LICENSE.txt","$raizDotnet\ThirdPartyNotices.txt" -Destination $runtime
Copy-Item "$raizDotnet\host\fxr\$version" "$runtime\host\fxr" -Recurse -Force
Copy-Item "$raizDotnet\shared\Microsoft.NETCore.App\$version" "$runtime\shared\Microsoft.NETCore.App" -Recurse -Force
Copy-Item "$raizDotnet\shared\Microsoft.WindowsDesktop.App\$version" "$runtime\shared\Microsoft.WindowsDesktop.App" -Recurse -Force

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$desinstalar = Join-Path $publicacion 'Desinstalar.exe'
& $csc /nologo /codepage:65001 /platform:x64 /target:winexe "/out:$desinstalar" /reference:System.Windows.Forms.dll "$PSScriptRoot\Desinstalar.cs" "$PSScriptRoot\RegistroInstalacion.cs"
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del desinstalador.' }

$paquete = Join-Path $generacion 'Aplicacion.zip'
Compress-Archive -Path "$publicacion\*" -DestinationPath $paquete -CompressionLevel Optimal -Force
$opciones = @('/nologo','/codepage:65001','/platform:x64','/target:winexe',"/out:$Salida","/resource:$paquete,Aplicacion.zip",
    '/reference:System.Windows.Forms.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll',
    '/reference:Microsoft.CSharp.dll')
& $csc @opciones "$PSScriptRoot\Instalar.cs" "$PSScriptRoot\RegistroInstalacion.cs"
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del instalador.' }
