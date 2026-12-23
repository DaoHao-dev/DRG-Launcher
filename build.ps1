param([string]$DataDir, [switch]$Test)
$ErrorActionPreference = "Stop"
$private = [bool]$DataDir
if ($private) {$DataDir = (Resolve-Path -LiteralPath $DataDir).Path}
Push-Location -LiteralPath $PSScriptRoot
try {
    $clr = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $clr 'csc.exe'
    $wpf = @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object {"/reference:$clr\WPF\$_"}
    $argsCommon = @('/nologo','/platform:x64','/optimize+','/codepage:65001','/reference:System.Xaml.dll') + $wpf
    $resources = @('/resource:Main.xaml,window','/resource:main.lua,lua','/win32icon:launcher.ico')
    $out = 'out\public'
    if ($private){
        $out = 'out\local'
        $assets = @(
            @('pack.gz','pack','B6926D194AFC8511E4787832C4FF2A2C4617BC2F7E6AEB64A699ECAABDD5C72B'),
            @('wardrobe.gz','wardrobe','BDA955936BEE38DBFD3CC9F209A20340B780289C8C81398F57863A0586FCC084'),
            @('runtime.zip','runtime','05E9497F2D636DE0B1E5FA740282B4D98066CAD42356C2AFC4F77B3D08C01AFE')
        )
        foreach ($asset in $assets) {
            $p = Join-Path $DataDir $asset[0]
            if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash -ne $asset[2]) {throw "Unexpected data: $p"}
            $resources += "/resource:$p,$($asset[1])"
        }
    }
    [void][System.IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $out))
    & $compiler @argsCommon @resources /target:winexe "/out:$out\DRG Launcher.exe" /reference:System.IO.Compression.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll Program.cs Core.cs UI.cs Wardrobe.cs Artwork.cs
    if ($LASTEXITCODE -ne 0) {throw 'Compilation failed'}
    if ($Test){
        & $compiler @argsCommon /target:exe "/out:$out\VerifyRelease.exe" VerifyRelease.cs
        if ($LASTEXITCODE -ne 0) {throw 'Verification build failed'}
        Push-Location $out
        try {
            & .\VerifyRelease.exe
            if ($LASTEXITCODE -ne 0) {throw 'UI smoke test failed'}
        } finally {Pop-Location}
    }
    Write-Output "Built $out\DRG Launcher.exe"
} finally {Pop-Location}
