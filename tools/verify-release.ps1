#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Checksums,
    [string] $Zip,
    # The uploader's content folder, or the installed Workshop item directory.
    [string] $Content
)

$ErrorActionPreference = 'Stop'
if (!$Zip -and !$Content) { throw 'Specify -Zip, -Content, or both.' }

# Accept only the release format. Never read a path supplied by the checksum file.
$expected = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
$files = @('Scar/Scar.json','Scar/Scar.dll','Scar/Scar.pck','Scar/LICENSE','Scar/CREDITS.md')
foreach ($line in Get-Content -LiteralPath $Checksums) {
    if ($line -cnotmatch '^([A-Fa-f0-9]{64})  (.+)$') { throw "Invalid checksum line: $line" }
    $name = $Matches[2]
    $hash = $Matches[1]
    if ($name -cmatch '^Scar-(\d+\.\d+\.\d+)\.zip$') {
        $version = $Matches[1]
        $archiveName = $name
    } elseif ($files -cnotcontains $name) { throw "Unknown checksum entry: $name" }
    $expected.Add($name, $hash)
}
if (!$archiveName -or $expected.Count -ne 6 -or ($files | Where-Object { !$expected.ContainsKey($_) })) {
    throw 'Expected one standard ZIP and all five Scar files.'
}

function Assert-ScarHash([string] $Name, [string] $Actual) {
    if ($Actual -ne $expected[$Name]) { throw "SHA-256 mismatch: $Name" }
}

if ($Zip) {
    $file = Get-Item -LiteralPath $Zip
    if ($file.Name -cne $archiveName) { throw "Expected $archiveName" }
    Assert-ScarHash $archiveName (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
    try {
        $entries = @($archive.Entries | Where-Object { $_.FullName -like 'mods/*' })
        if ($entries.Count -ne $files.Count) { throw 'Unexpected contents under mods/ in ZIP.' }
        foreach ($name in $files) {
            $entry = $archive.GetEntry("mods/$name")
            if (!$entry) { throw "Missing from ZIP: $name" }
            $stream = $entry.Open()
            try { Assert-ScarHash $name (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
            finally { $stream.Dispose() }
        }
    } finally { $archive.Dispose() }
    Write-Host "PASS $archiveName and all five files in mods/Scar"
}

if ($Content) {
    $root = Get-Item -LiteralPath $Content -Force
    if (!$root.PSIsContainer -or ($root.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Expected a regular Workshop content directory.'
    }
    $items = @(Get-ChildItem -LiteralPath $root.FullName -Force)
    if ($items.Count -ne 1 -or !$items[0].PSIsContainer -or $items[0].Name -cne 'Scar' -or
        ($items[0].Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Workshop content must contain only the Scar directory.'
    }
    $payload = @(Get-ChildItem -LiteralPath $items[0].FullName -Force)
    if ($payload.Count -ne $files.Count) { throw 'Expected exactly five files in Scar/.' }
    foreach ($item in $payload) {
        $name = "Scar/$($item.Name)"
        if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            $files -cnotcontains $name) { throw "Unexpected file or link: $name" }
        Assert-ScarHash $name (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
    }
    $manifest = Get-Content -Raw -LiteralPath (Join-Path $root.FullName 'Scar/Scar.json') | ConvertFrom-Json
    if ($manifest.id -cne 'Scar' -or $manifest.version -cne $version) { throw 'Wrong mod ID or version.' }
    Write-Host "PASS Scar v$version, all five Workshop files and no extras"
}
