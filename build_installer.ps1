# ============================================================
#  POS System - Generador de Instalador MSI
#  Estructura esperada:
#    POSFinal\
#      POSApp\            ← proyecto C#
#      POSApp.Installer\  ← proyecto WiX
#      build_installer.ps1
#      build_installer.bat
# ============================================================

$dotnet = "C:\Program Files\dotnet\dotnet.exe"
$wix    = "$env:USERPROFILE\.dotnet\tools\wix.exe"

Write-Host ""
Write-Host "================================================" -ForegroundColor Cyan
Write-Host "   POS System - Generador de Instalador MSI"    -ForegroundColor Cyan
Write-Host "================================================" -ForegroundColor Cyan
Write-Host ""

# ── Verificar dotnet ──────────────────────────────────────
if (-not (Test-Path $dotnet)) {
    Write-Host "[ERROR] No se encontro dotnet en:" -ForegroundColor Red
    Write-Host "        $dotnet"                   -ForegroundColor Red
    Write-Host "        Descarga .NET 8 SDK desde https://dotnet.microsoft.com" -ForegroundColor Yellow
    Read-Host "Presiona Enter para salir"; exit 1
}
Write-Host "[OK] dotnet $( & $dotnet --version )" -ForegroundColor Green

# ── Verificar / instalar WiX v5 ──────────────────────────
if (-not (Test-Path $wix)) {
    Write-Host "[INFO] Instalando WiX Toolset v5..." -ForegroundColor Yellow
    & $dotnet tool install --global wix --version 5.0.0
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[ERROR] No se pudo instalar WiX." -ForegroundColor Red
        Read-Host; exit 1
    }
}
# Asegurar extensión UI
& $wix extension add WixToolset.UI.wixext/5.0.0 2>$null | Out-Null
Write-Host "[OK] WiX listo." -ForegroundColor Green
Write-Host ""

# Situar en la carpeta del script (POSFinal\)
Set-Location $PSScriptRoot

# ── 1. Publicar aplicación ───────────────────────────────
Write-Host "[1/3] Publicando aplicacion..." -ForegroundColor Cyan

$publishDir = Join-Path $PSScriptRoot "POSApp\bin\publish"

& $dotnet publish "POSApp\POSApp.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained false `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERROR] Fallo al publicar la aplicacion." -ForegroundColor Red
    Read-Host; exit 1
}

# Eliminar DLLs de recursos Roslyn (causan ICE30 en subcarpetas de idioma)
$roslynDlls = @(
    "Microsoft.CodeAnalysis.CSharp.resources.dll",
    "Microsoft.CodeAnalysis.CSharp.Workspaces.resources.dll",
    "Microsoft.CodeAnalysis.resources.dll",
    "Microsoft.CodeAnalysis.Workspaces.resources.dll"
)
$removed = 0
Get-ChildItem -Path $publishDir -Recurse -File |
    Where-Object { $roslynDlls -contains $_.Name } |
    ForEach-Object { Remove-Item $_.FullName -Force; $removed++ }

# Limpiar carpetas vacías
Get-ChildItem -Path $publishDir -Recurse -Directory |
    Sort-Object FullName -Descending |
    ForEach-Object {
        $n = (Get-ChildItem $_.FullName -Recurse -File -ErrorAction SilentlyContinue).Count
        if ($n -eq 0) { Remove-Item $_.FullName -Force -Recurse -ErrorAction SilentlyContinue }
    }

Write-Host "[OK] Publicado. Eliminados $removed recursos Roslyn." -ForegroundColor Green
Write-Host ""

# ── 2. Generar Product.wxs ───────────────────────────────
Write-Host "[2/3] Generando Product.wxs..." -ForegroundColor Cyan

$script:idxCounter = 1
$script:compRefs   = [System.Text.StringBuilder]::new()

function Build-DirXml {
    param(
        [string]$rootPath,
        [string]$dirPath,
        [string]$indent
    )

    $sb    = [System.Text.StringBuilder]::new()
    $items = Get-ChildItem -Path $dirPath -ErrorAction SilentlyContinue

    # ── Archivos en este nivel ────────────────────────────
    foreach ($file in ($items | Where-Object { -not $_.PSIsContainer })) {
        $rel  = $file.FullName.Substring($rootPath.Length).TrimStart('\')
        $src  = "..\POSApp\bin\publish\$rel"
        $guid = [System.Guid]::NewGuid().ToString().ToUpper()
        $cId  = "Comp_{0:D4}" -f $script:idxCounter
        $fId  = "File_{0:D4}" -f $script:idxCounter
        $script:idxCounter++

        $null = $sb.AppendLine("$indent<Component Id=`"$cId`" Guid=`"{$guid}`">")
        $null = $sb.AppendLine("$indent  <File Id=`"$fId`" Source=`"$src`" KeyPath=`"yes`" />")
        $null = $sb.AppendLine("$indent</Component>")
        $null = $script:compRefs.AppendLine("      <ComponentRef Id=`"$cId`" />")
    }

    # ── Subdirectorios recursivos ─────────────────────────
    foreach ($sub in ($items | Where-Object { $_.PSIsContainer })) {
        $safeName = $sub.FullName.Substring($rootPath.Length).TrimStart('\') -replace '[\\.\-\s]','_'
        $dirId    = "Dir_$safeName"
        $null = $sb.AppendLine("$indent<Directory Id=`"$dirId`" Name=`"$($sub.Name)`">")
        $null = $sb.Append( (Build-DirXml -rootPath $rootPath -dirPath $sub.FullName -indent "$indent  ") )
        $null = $sb.AppendLine("$indent</Directory>")
    }

    return $sb.ToString()
}

$innerXml = Build-DirXml -rootPath $publishDir -dirPath $publishDir -indent "        "

# ── Accesos directos ──────────────────────────────────────
$sguid     = [System.Guid]::NewGuid().ToString().ToUpper()
$innerXml += @"

        <Component Id="Comp_Shortcuts" Guid="{$sguid}">
          <Shortcut Id="DesktopShortcut"
                    Directory="DesktopFolder"
                    Name="POS System"
                    Target="[INSTALLDIR]POSApp.exe"
                    WorkingDirectory="INSTALLDIR"
                    Description="Sistema de Punto de Venta" />
          <Shortcut Id="StartMenuShortcut"
                    Directory="ProgramMenuFolder"
                    Name="POS System"
                    Target="[INSTALLDIR]POSApp.exe"
                    WorkingDirectory="INSTALLDIR"
                    Description="Sistema de Punto de Venta" />
          <RegistryValue Root="HKCU"
                         Key="Software\POSSystem"
                         Name="installed"
                         Type="integer"
                         Value="1"
                         KeyPath="yes" />
        </Component>
"@
$null = $script:compRefs.AppendLine("      <ComponentRef Id=`"Comp_Shortcuts`" />")

$totalFiles = (Get-ChildItem -Path $publishDir -Recurse -File).Count

$wxs = @"
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs"
     xmlns:ui="http://wixtoolset.org/schemas/v4/wxs/ui">
  <Package Name="POS System"
           Manufacturer="Mi Empresa"
           Version="1.0.0.0"
           UpgradeCode="12345678-1234-1234-1234-123456789012"
           Language="3082">

    <MajorUpgrade DowngradeErrorMessage="Ya esta instalada una version mas nueva." />
    <MediaTemplate EmbedCab="yes" />
    <ui:WixUI Id="WixUI_InstallDir" />
    <Property Id="WIXUI_INSTALLDIR" Value="INSTALLDIR" />

    <StandardDirectory Id="ProgramFiles6432Folder">
      <Directory Id="INSTALLDIR" Name="POS System">
$innerXml
      </Directory>
    </StandardDirectory>

    <StandardDirectory Id="DesktopFolder" />
    <StandardDirectory Id="ProgramMenuFolder" />

    <Feature Id="ProductFeature" Title="POS System" Level="1">
$($script:compRefs.ToString())
    </Feature>

  </Package>
</Wix>
"@

$wxsPath = Join-Path $PSScriptRoot "POSApp.Installer\Product.wxs"
[System.IO.File]::WriteAllText($wxsPath, $wxs, [System.Text.Encoding]::UTF8)
Write-Host "[OK] Product.wxs generado ($totalFiles archivos, $($script:idxCounter - 1) componentes)." -ForegroundColor Green
Write-Host ""

# ── 3. Compilar MSI ──────────────────────────────────────
Write-Host "[3/3] Compilando instalador MSI..." -ForegroundColor Cyan

Set-Location "POSApp.Installer"
& $dotnet build -c Release
$exitCode = $LASTEXITCODE
Set-Location ".."

if ($exitCode -ne 0) {
    Write-Host "[ERROR] Fallo al compilar el instalador." -ForegroundColor Red
    Read-Host "Presiona Enter para salir"; exit 1
}
Write-Host "[OK] MSI compilado." -ForegroundColor Green
Write-Host ""

# ── 4. Copiar MSI a la raíz ──────────────────────────────
$msiFile = Get-ChildItem -Path "POSApp.Installer\bin" -Recurse -Filter "*.msi" |
           Select-Object -First 1

if (-not $msiFile) {
    Write-Host "[ERROR] No se encontro el archivo .msi generado." -ForegroundColor Red
    Read-Host; exit 1
}

$destino = Join-Path $PSScriptRoot "POSApp_Setup.msi"
Copy-Item $msiFile.FullName $destino -Force

Write-Host ""
Write-Host "================================================" -ForegroundColor Green
Write-Host "   INSTALADOR LISTO:"                            -ForegroundColor White
Write-Host "   $destino"                                     -ForegroundColor Yellow
Write-Host "================================================" -ForegroundColor Green
Write-Host ""

$resp = Read-Host "Abrir carpeta con el instalador? (S/N)"
if ($resp -ieq "S") {
    Start-Process explorer.exe "/select,`"$destino`""
}
