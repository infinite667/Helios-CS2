$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework C# compiler not found.' }
$output = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $output | Out-Null
Push-Location -LiteralPath $projectRoot
try {
    & $compiler /nologo /target:winexe /out:native\bin\HeliosLauncher.exe /win32icon:assets\darkus-icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:assets\darkus-logo.png,darkus_logo /resource:assets\github-infinite667-avatar.png,github_avatar native\Theme.cs native\Launcher.cs
    if ($LASTEXITCODE -ne 0) { throw 'Launcher compilation failed.' }
    & $compiler /nologo /target:winexe /out:native\bin\HeliosMenu.exe /win32icon:assets\darkus-icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:assets\darkus-logo.png,darkus_logo native\Theme.cs native\Menu.cs
    if ($LASTEXITCODE -ne 0) { throw 'Menu compilation failed.' }
    $launcher = Start-Process -FilePath (Join-Path $output 'HeliosLauncher.exe') -ArgumentList '--render', 'native\bin\launcher-preview.png' -WindowStyle Hidden -Wait -PassThru
    $menu = Start-Process -FilePath (Join-Path $output 'HeliosMenu.exe') -ArgumentList '--render', 'native\bin\menu-preview.png' -WindowStyle Hidden -Wait -PassThru
    if ($launcher.ExitCode -ne 0 -or $menu.ExitCode -ne 0) { throw 'Render verification failed.' }
    Write-Output "Built: $output"
} finally { Pop-Location }
