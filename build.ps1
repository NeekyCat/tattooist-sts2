[CmdletBinding()]
param(
    [string] $GameDir = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Slay the Spire 2",
    [string] $Godot = "$HOME\Downloads\Godot_v4.6.1-stable_win64.exe",
    [switch] $CodeOnly,
    [string] $ReleaseTag,
    [string] $RepositoryUrl = 'https://github.com/NeekyCat/tattooist-sts2'
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
$previous = @{}
foreach ($name in 'APPDATA','LOCALAPPDATA','DOTNET_CLI_HOME','NUGET_PACKAGES','DOTNET_CLI_TELEMETRY_OPTOUT') {
    $previous[$name] = [Environment]::GetEnvironmentVariable($name)
}
try {
    $manifest = Get-Content Scar.json -Raw | ConvertFrom-Json
    $version = $manifest.version
    $project = [xml](Get-Content Scar.csproj -Raw)
    if ($version -cnotmatch '^\d+\.\d+\.\d+$' -or $project.Project.PropertyGroup.Version -cne $version) {
        throw 'Scar.json and Scar.csproj must specify the same X.Y.Z version.'
    }
    if ($ReleaseTag -and $CodeOnly) { throw 'Release builds require the full art and packaging steps.' }
    if ($ReleaseTag) {
        if ($ReleaseTag -cne "v$version") { throw "Expected release tag v$version." }
        if ($RepositoryUrl -cnotmatch '^https://github\.com/[A-Za-z0-9-]+/[A-Za-z0-9_.-]+$' -or $RepositoryUrl.EndsWith('.git')) {
            throw 'Use the HTTPS GitHub repository URL without a trailing slash or .git.'
        }
        $commit = git rev-parse --verify HEAD
        if ($LASTEXITCODE) { throw 'Release builds require a Git checkout.' }
        $tagCommit = git rev-parse --verify "refs/tags/$ReleaseTag^{commit}"
        if ($LASTEXITCODE -or $commit -cne $tagCommit) { throw "HEAD must match $ReleaseTag." }
        $changes = git status --porcelain --untracked-files=all
        if ($LASTEXITCODE -or $changes) { throw 'Release builds require a clean checkout.' }
        if (!(Select-String -LiteralPath src/Tattooist.cs -SimpleMatch "Loaded Scar The Tattooist v$version`"")) {
            throw "Update the version in the startup log in src/Tattooist.cs to $version."
        }
        Write-Host "Release $ReleaseTag from $commit"
    }
    if (!(Test-Path "$GameDir\data_sts2_windows_x86_64\sts2.dll")) { throw "Specify -GameDir with the installed game folder." }
    if (!$CodeOnly -and !(Test-Path -LiteralPath 'Scar/art/inklet.png')) {
        throw 'Full builds require the private artwork. Run ./build.ps1 -CodeOnly to compile and test this source checkout.'
    }
    if (!$CodeOnly -and !(Test-Path $Godot)) { throw "Specify -Godot with the path to Godot 4.6.1." }
    $env:DOTNET_CLI_HOME = "$PWD\.local"
    $env:NUGET_PACKAGES = "$PWD\.local\packages"
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:APPDATA = "$PWD\.local\appdata"
    $env:LOCALAPPDATA = "$PWD\.local\localappdata"
    foreach ($path in $env:APPDATA,$env:LOCALAPPDATA) {
        New-Item -ItemType Directory -Force -Path $path | Out-Null
    }
    if (!$CodeOnly) {
        foreach ($path in '.local/check','dist/mods/Scar','dist/mods/BaseLib') {
            New-Item -ItemType Directory -Force -Path $path | Out-Null
        }
        foreach ($path in '.local','dist','bin','obj','tests','tools','Scar/art') {
            if (!(Test-Path $path)) { New-Item -ItemType Directory -Path $path | Out-Null }
            if (!(Test-Path "$path/.gdignore")) { New-Item -ItemType File -Path "$path/.gdignore" | Out-Null }
        }
    }
    $lib = @{
        'BaseLib.dll' = '584832B77CA07DDD103DDDAE0030FAEC793DF8504C4C0E43932EAD6210C91487'
        'BaseLib.json' = '04D08B073DCF36013153F70719915B73FAF8B0B0C8B2B73BDC2155118A548F38'
        'BaseLib.pck' = '9CD2DAE356376F1E3216BA197FE5BBCDD4128BBEBEEECCC4AABEE2C1C63A8C0D'
        'BaseLib.LICENSE.txt' = '1847E0E0698142ED4347C1441A9FA81C8FBDDD44B1D8BBCD5E3647F991759D7F'
    }
    foreach ($file in $lib.Keys) {
        $path = ".local/$file"
        $url = "https://github.com/Alchyr/BaseLib-StS2/releases/download/v3.4.10/$file"
        if ($file -eq 'BaseLib.LICENSE.txt') { $url = 'https://raw.githubusercontent.com/Alchyr/BaseLib-StS2/v3.4.10/LICENSE.txt' }
        if (!(Test-Path $path)) { Invoke-WebRequest -Uri $url -OutFile $path -UseBasicParsing }
        if ((Get-FileHash $path).Hash -ne $lib[$file]) { throw "Unexpected hash for $file" }
        if (!$CodeOnly) { Copy-Item $path "dist/mods/BaseLib/$file" -Force }
    }

    dotnet build Scar.csproj -c Release "-p:GameDir=$GameDir" -p:UseSharedCompilation=false --nologo
    if ($LASTEXITCODE) { throw 'Scar build failed.' }
    if ([Reflection.AssemblyName]::GetAssemblyName("$PWD/bin/Release/net9.0/Scar.dll").Version.ToString(3) -cne $version) {
        throw 'Compiled DLL version does not match Scar.json.'
    }
    dotnet run --project tests/Smoke.csproj -c Release "-p:GameDir=$GameDir" -p:UseSharedCompilation=false -- "$GameDir/SlayTheSpire2.pck"
    if ($LASTEXITCODE) { throw 'Model smoke tests failed.' }
    if ($CodeOnly) {
        Write-Host "PASS Scar The Tattooist v$version code and localization tests. No release files were packaged."
        return
    }
    Copy-Item bin/Release/net9.0/Scar.dll,Scar.json,LICENSE,CREDITS.md dist/mods/Scar/ -Force
    'config_version=5' | Set-Content .local/check/project.godot -Encoding ascii
    function Invoke-ScarGodot([string]$Step, [string[]]$Options) {
        $log = "$PWD\.local\$Step.log"
        & $Godot --headless --log-file $log @Options 2>&1 | Out-Host
        if ($LASTEXITCODE -ne 0 -or (Select-String -Path $log -Pattern '^(?:SCRIPT |SHADER )?ERROR:')) {
            throw "Godot $Step failed. See $log"
        }
    }
    Invoke-ScarGodot 'art' @('--path','.', '--script','tools/art.gd')
    Invoke-ScarGodot 'import' @('--path','.', '--import')
    Invoke-ScarGodot 'motion' @('--path','.', '--script','tools/motion.gd')
    if (!(Select-String -Path .local/motion.log -SimpleMatch '[Scar] Battle scene exported')) { throw 'Battle animation export did not finish.' }
    Invoke-ScarGodot 'pack' @('--path','.', '--script','tools/pack.gd')
    Invoke-ScarGodot 'verify' @('--path','.local/check','--script',"$PWD/tools/verify.gd",'--',"$PWD/dist/mods/Scar/Scar.pck","$PWD/.local/ui-layout.json")
    if (!(Select-String -Path .local/verify.log -SimpleMatch '[Scar] PASS mounted PCK')) { throw 'The isolated pack check did not finish.' }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $payload = @('Scar.json','Scar.dll','Scar.pck','LICENSE','CREDITS.md')
    $docs = @('README.md','README.en.md','docs/CARDS.md','docs/CARDS.en.md','docs/CHANGELOG.md','docs/CHANGELOG.en.md',
              'CONTRIBUTING.md','CONTRIBUTING.en.md','CREDITS.md','LICENSE','SECURITY.md',
              'docs/VERIFY.md','docs/workshop/image.png',
              'docs/workshop/workshop.json','docs/workshop/description.txt','tools/verify-release.ps1')
    function New-ScarZip([string]$Name, [bool]$WithLibrary) {
        $path = Join-Path $PWD "dist/$Name.zip"
        $stream = [IO.File]::Open($path, [IO.FileMode]::Create)
        try {
            $archive = [IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
            try {
                $entries = @($payload | ForEach-Object { "Scar/$_" })
                if ($WithLibrary) { $entries += @($lib.Keys | ForEach-Object { "BaseLib/$_" }) }
                foreach ($file in $entries) {
                    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, "$PWD/dist/mods/$file", "mods/$file") | Out-Null
                }
                foreach ($file in $docs) {
                    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, "$PWD/$file", $file) | Out-Null
                }
            } finally { $archive.Dispose() }
        } finally { $stream.Dispose() }
        Write-Host "Created $path"
    }
    New-ScarZip "Scar-$version-with-BaseLib" $true
    New-ScarZip "Scar-$version" $false

    # Only publish the standard ZIP and its exact Scar payload. Never touch uploader state.
    $zipName = "Scar-$version.zip"
    $checksums = "dist/Scar-$version-SHA256SUMS.txt"
    $content = 'dist/workshop/content'
    New-Item -ItemType Directory -Force -Path "$content/Scar" | Out-Null
    $sums = @("$((Get-FileHash -Algorithm SHA256 -LiteralPath "dist/$zipName").Hash)  $zipName")
    foreach ($file in $payload) {
        Copy-Item -LiteralPath "dist/mods/Scar/$file" -Destination "$content/Scar/$file" -Force
        $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath "dist/mods/Scar/$file").Hash
        $sums += "$hash  Scar/$file"
    }
    Set-Content -LiteralPath $checksums -Value $sums -Encoding ascii
    & ./tools/verify-release.ps1 -Checksums $checksums -Zip "dist/$zipName" -Content $content

    $source = [IO.Compression.ZipFile]::Open("$PWD/dist/Scar-$version-source.zip.tmp-$PID", [IO.Compression.ZipArchiveMode]::Create)
    try {
        $entries = $docs + @('Scar.csproj','Scar.json','project.godot','build.ps1','.editorconfig','.gitattributes','.gitignore',
                     'tests/Program.cs','tests/LocalizationChecks.cs','tests/Smoke.csproj','docs/.gdignore',
                     'tools/.gdignore','tests/.gdignore','Scar/art/.gdignore',
                     'Scar/icon.tscn','Scar/select.tscn','.github/pull_request_template.md')
        foreach ($pattern in 'src/*.cs','tools/*.gd','tools/*.tscn','Scar/localization/*/*.json','.github/ISSUE_TEMPLATE/*.md') {
            foreach ($item in Get-ChildItem -Path $pattern -File) {
                $entries += [IO.Path]::GetRelativePath($PWD.Path, $item.FullName).Replace('\','/')
            }
        }
        foreach ($relative in $entries) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($source,"$PWD/$relative","Scar-source/$relative") | Out-Null
        }
    } finally { $source.Dispose() }
    Move-Item -LiteralPath "$PWD/dist/Scar-$version-source.zip.tmp-$PID" -Destination "$PWD/dist/Scar-$version-source.zip" -Force
    Write-Host "Created $PWD/dist/Scar-$version-source.zip"
    if ($ReleaseTag) {
        $changes = git status --porcelain --untracked-files=all
        if ($LASTEXITCODE -or $changes) { throw 'Checkout changed during the release build. Do not publish.' }
        $baseLib = $manifest.dependencies | Where-Object { $_.id -ceq 'BaseLib' }
        foreach ($file in 'workshop.json','description.txt') {
            $template = Get-Content -LiteralPath "docs/workshop/$file" -Raw
            $description = $template.Replace('{VERSION}', $version).Replace('{COMMIT}', $commit).
                Replace('{REPO}', $RepositoryUrl).Replace('{GAME_VERSION}', $manifest.min_game_version).
                Replace('{BASELIB_VERSION}', $baseLib.min_version)
            Set-Content -LiteralPath "dist/workshop/$file" -Value $description -Encoding utf8NoBOM -NoNewline
        }
        Copy-Item -LiteralPath docs/workshop/image.png -Destination dist/workshop/image.png -Force
        Write-Host "Prepared private Workshop draft in dist/workshop. No upload performed."
    }
} finally {
    foreach ($name in $previous.Keys) { [Environment]::SetEnvironmentVariable($name, $previous[$name]) }
    Pop-Location
}
