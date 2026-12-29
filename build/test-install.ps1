#Requires -Version 5.1
#Requires -PSEdition Desktop
# Run with Windows PowerShell after building MicaSetup.csproj in Release.
# Stop the startup probe at the single-instance check, then test installation helpers in process.
$ErrorActionPreference = 'Stop'
$setup = Join-Path $PSScriptRoot 'MicaSetup\bin\Release\MicaSetup.exe'
$sevenZip = Join-Path $PSScriptRoot 'MicaSetup.Tools\7-Zip\7z.exe'
$null = [Reflection.Assembly]::LoadFrom($setup)
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$root = Join-Path $temp ("MicaSetup-test-" + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $root

function Assert-InstallFailure([scriptblock]$Action, [string]$Pattern) {
    try {
        & $Action
    }
    catch {
        if ($_.Exception.ToString() -notmatch $Pattern) { throw }
        return
    }
    throw "Expected an installation failure matching $Pattern"
}

try {
    # A downloaded, renamed EXE must reach the single-instance check before forking or elevation.
    $download = Join-Path $root 'Setup & Example %20.exe'
    Copy-Item -LiteralPath $setup -Destination $download
    Set-Content -LiteralPath $download -Stream Zone.Identifier -Encoding Ascii -Value "[ZoneTransfer]`r`nZoneId=3"
    $created = $false
    $instance = [Threading.EventWaitHandle]::new($false, 'AutoReset', 'MicaSetup', [ref]$created)
    try {
        if (!$created) { throw 'Another MicaSetup instance is running' }
        $start = [Diagnostics.ProcessStartInfo]::new($download)
        $start.UseShellExecute = $false
        $start.WindowStyle = 'Hidden'
        $probe = [Diagnostics.Process]::Start($start)
        try {
            if (!$probe.WaitForExit(15000)) {
                $probe.Kill()
                $probe.WaitForExit()
                throw 'Downloaded installer startup timed out'
            }
            if ($probe.ExitCode -ne 0xFFFF -or !$instance.WaitOne(0)) {
                throw "Downloaded installer failed before the single-instance check (exit $($probe.ExitCode))"
            }
        }
        finally { $probe.Dispose() }
    }
    finally { $instance.Dispose() }

    [MicaSetup.Helper.SpecialPathHelper]::SetApplicationDataFolder($root)
    $payload = Join-Path $root 'payload'
    $archive = Join-Path $root 'sample.7z'
    $dest = Join-Path $root 'installed'
    $null = New-Item -ItemType Directory -Path "$payload\empty", "$payload\data", $dest -Force
    [IO.File]::WriteAllText("$payload\data\sample.txt", 'sample')
    [IO.File]::WriteAllText("$payload\empty.txt", '')
    [IO.File]::WriteAllText("$dest\user.txt", 'keep')
    & $sevenZip a -t7z -y $archive "$payload\*" | Out-Null
    if ($LASTEXITCODE) { throw 'Cannot create the sample archive' }

    # Load the embedded compression assembly before constructing extraction options.
    if ([MicaSetup.Helper.ArchiveFileHelper]::TotalUncompressSize($archive) -ne 6) { throw 'Invalid package size' }
    $options = New-Object PureSharpCompress.Common.ExtractionOptions
    $options.ExtractFullPath = $true
    $options.Overwrite = $true
    function Invoke-TestExtraction([Action[double,string]]$Progress) {
        $stream = [IO.File]::OpenRead($archive)
        try {
            [MicaSetup.Helper.ArchiveFileHelper]::ExtractAll($dest, $stream, $Progress, $null, $options)
        }
        finally { $stream.Dispose() }
    }

    $entries = @(Invoke-TestExtraction)
    if ($entries.Count -ne 4 -or !(Test-Path "$dest\empty" -PathType Container) -or
        (Get-Item "$dest\empty.txt").Length -ne 0 -or [IO.File]::ReadAllText("$dest\user.txt") -ne 'keep') {
        throw 'Unexpected extraction result'
    }

    # Change an already extracted file before the final verification pass.
    $file = Join-Path $dest 'data\sample.txt'
    Assert-InstallFailure {
        Invoke-TestExtraction { param($fraction, $key) if ($fraction -eq 1) { [IO.File]::WriteAllText($file, 'x') } }
    } '\[Verify\].*sample\.txt.*ExpectedSize=6, ActualSize=1\b'
    Assert-InstallFailure {
        Invoke-TestExtraction { param($fraction, $key) if ($fraction -eq 1) { [IO.File]::Delete($file) } }
    } '\[Verify\].*sample\.txt.*ActualSize=-1'

    $null = New-Item -ItemType Directory -Path $file
    Assert-InstallFailure { Invoke-TestExtraction } '\[Extract\].*sample\.txt.*completedFiles='
    [MicaSetup.Option]::Current.InstallLocation = $dest
    [MicaSetup.Option]::Current.IsCreateUninst = $true
    $null = New-Item -ItemType Directory -Path "$dest\Uninst.exe"
    Assert-InstallFailure { [MicaSetup.Helper.InstallHelper]::CreateUninst([IO.MemoryStream]::new([byte[]](1,2,3))) } 'Uninst\.exe'

    # ZIP permits multiple entries that resolve to the same Windows path.
    Add-Type -AssemblyName System.IO.Compression
    $upgrade = Join-Path $root 'upgrade'
    $null = New-Item -ItemType Directory -Path $upgrade
    $config = [MicaSetup.Option]::Current
    $config.InstallLocation = $upgrade
    $config.ExeName = 'App.exe'
    $config.OverlayInstallRemoveExt = 'exe,dll'
    $config.IsCreateRegistryKeys = $false
    $previousFiles = 'App.exe', 'Lib.dll', 'Uninst.exe', 'Uninst.dat'
    foreach ($name in $previousFiles) {
        [IO.File]::WriteAllText("$upgrade\$name", 'old')
    }

    function Assert-PreviousInstall {
        foreach ($name in $previousFiles) {
            if ([IO.File]::ReadAllText("$upgrade\$name") -cne 'old') {
                throw "Failed preflight modified $name"
            }
        }
    }

    function Invoke-TestUpgrade([string[]]$Names, [switch]$Empty,
        [ValidateSet('Valid','Missing','Empty')] [string]$Uninstaller = 'Valid') {
        $stream = [IO.MemoryStream]::new()
        $uninstStream = $null
        try {
            $zip = [IO.Compression.ZipArchive]::new($stream, 'Create', $true)
            try {
                foreach ($name in $Names) {
                    $entry = $zip.CreateEntry($name).Open()
                    try { if (!$Empty) { $entry.WriteByte(1) } }
                    finally { $entry.Dispose() }
                }
            }
            finally { $zip.Dispose() }
            $stream.Position = 0
            # Stop a valid install before writing files or making shell changes.
            $progress = [Action[double,string]]{ throw 'Reached extraction' }
            if (!$config.IsCreateUninst) {
                [MicaSetup.Helper.InstallHelper]::Install($stream, $progress)
                return
            }
            if ($Uninstaller -eq 'Valid') { $uninstStream = [IO.MemoryStream]::new([byte[]](1,2,3)) }
            if ($Uninstaller -eq 'Empty') { $uninstStream = [IO.MemoryStream]::new() }
            [MicaSetup.Helper.InstallHelper]::Install($stream, $uninstStream, $progress)
        }
        finally {
            if ($null -ne $uninstStream) { $uninstStream.Dispose() }
            $stream.Dispose()
        }
    }

    Assert-InstallFailure { Invoke-TestUpgrade 'Lib.dll' } 'Missing or empty main executable'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe' -Empty } 'Missing or empty main executable'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe','app.exe' } 'Duplicate target'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe','bin/a','bin\.\A' } 'Duplicate target'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe','./UNINST.exe' } 'reserved uninstall path.*Uninst\.exe'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe','uninst.dat' } 'reserved uninstall path.*Uninst\.dat'
    Assert-InstallFailure { Invoke-TestUpgrade 'App.exe','uninst.exe/data' } 'reserved uninstall path.*Uninst\.exe'
    # A shared reader permits writing but prevents exclusive replacement.
    foreach ($name in 'Uninst.exe','Uninst.dat','App.exe') {
        foreach ($share in 'None','ReadWrite') {
            $lock = [IO.File]::Open("$upgrade\$name", 'Open', 'Read', $share)
            try { Assert-InstallFailure { Invoke-TestUpgrade 'App.exe' } ([regex]::Escape($name) + '.*locked') }
            finally { $lock.Dispose() }
            Assert-PreviousInstall
        }

        $path = Join-Path $upgrade $name
        [IO.File]::Delete($path)
        $null = [IO.Directory]::CreateDirectory($path)
        try { Assert-InstallFailure { Invoke-TestUpgrade 'App.exe' } ('directory.*' + [regex]::Escape($name)) }
        finally { [IO.Directory]::Delete($path); [IO.File]::WriteAllText($path, 'old') }
        Assert-PreviousInstall
    }

    # Only this uniquely named test process may be closed.
    $config.ExeName = 'MicaTest' + [guid]::NewGuid().ToString('N') + '.exe'
    $exe = Join-Path $upgrade $config.ExeName
    Add-Type -OutputAssembly $exe -OutputType ConsoleApplication -TypeDefinition 'class WaitForSetup { static void Main() { System.Threading.Thread.Sleep(60000); } }'
    $close = New-Object MicaSetup.Helper.CloseApplicationInfo
    $close.Target = $config.ExeName
    $close.CloseMessage = $false
    $config.CloseApplications = @($close)
    $process = Start-Process -FilePath $exe -WindowStyle Hidden -PassThru
    try {
        if ($process.HasExited -or [MicaSetup.Helper.FileWritableHelper]::CheckWritable($exe)) {
            throw 'Expected the test executable to be locked'
        }
        Assert-InstallFailure { Invoke-TestUpgrade 'Lib.dll' } 'Missing or empty main executable'
        if ($process.HasExited) { throw 'Invalid package closed the running application' }
        foreach ($resource in 'Missing','Empty') {
            Assert-InstallFailure { Invoke-TestUpgrade $config.ExeName -Uninstaller $resource } 'Missing or empty uninstaller resource.*Uninst\.exe'
            if ($process.HasExited) { throw "$resource uninstaller closed the running application" }
            Assert-PreviousInstall
        }
        $config.IsCreateUninst = $false
        Assert-InstallFailure { Invoke-TestUpgrade $config.ExeName,'Uninst.exe','Uninst.dat' } 'Reached extraction'
        if (!$process.HasExited -or (Test-Path -LiteralPath $exe)) { throw 'Application was not closed before overlay cleanup' }
    }
    finally {
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
    Write-Output 'Installation verification checks passed.'
}
finally {
    $resolved = (Resolve-Path -LiteralPath $root).Path
    if ($resolved -eq $root -and (Split-Path $resolved -Leaf) -match '^MicaSetup-test-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
