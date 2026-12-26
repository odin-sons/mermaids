param([string]$Tag)

$ErrorActionPreference = 'Stop'
$version = ([xml](Get-Content src/Mermaids.csproj -Raw)).Project.PropertyGroup.Version
if ($version -cnotmatch '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$' -or ($Tag -and $Tag -cne "v$version")) {
    throw "Expected tag v$version, got '$Tag'. Use vMAJOR.MINOR.PATCH."
}
$escaped = [regex]::Escape($version)
if ((Get-Content src/Plugin.cs -Raw) -cnotmatch "\[BepInPlugin\(Id,\s*""Mermaids"",\s*""$escaped""\)\]") {
    throw "BepInPlugin must declare Mermaids $version"
}
$section = [regex]::Matches((Get-Content CHANGELOG.md -Raw), "(?ms)^## \[$escaped\][^\r\n]*\r?\n(.*?)(?=^## |\z)")
if ($section.Count -ne 1 -or !$section[0].Groups[1].Value.Trim()) {
    throw "Expected one nonempty CHANGELOG.md section for [$version]"
}

tcli build
if ($LASTEXITCODE) { throw 'TCLI build failed' }

$name = "Odin_Sons-Mermaids-$version.zip"
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path ".local/packages/$name"))
try {
    $expected = @('manifest.json','README.md','icon.png','plugins/Mermaids.dll','LICENSE.md','CHANGELOG.md')
    if (Compare-Object $expected $zip.Entries.FullName -CaseSensitive) { throw 'Unexpected ZIP contents' }
    $reader = [IO.StreamReader]::new($zip.GetEntry('LICENSE.md').Open())
    try { $license = $reader.ReadToEnd().ReplaceLineEndings() } finally { $reader.Dispose() }
    if ($license -cne (Get-Content LICENSE.md -Raw).ReplaceLineEndings()) {
        throw 'Packaged LICENSE.md differs from the repository copy'
    }
    foreach ($file in Get-ChildItem 'src/third-party/*/LICENSE.txt' -File) {
        $notice = (Get-Content $file.FullName -Raw).Trim().ReplaceLineEndings()
        if (!$notice -or !$license.Contains($notice)) {
            throw "Missing or outdated license for $($file.Directory.Name) in LICENSE.md"
        }
    }
    $reader = [IO.StreamReader]::new($zip.GetEntry('manifest.json').Open())
    try { $manifest = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    if (!($manifest.dependencies -cmatch '^ValheimModding-YamlDotNet-\d+\.\d+\.\d+$')) {
        throw 'Missing ValheimModding-YamlDotNet dependency'
    }
    if ($manifest.name -cne 'Mermaids' -or $manifest.namespace -cne 'Odin_Sons' -or $manifest.version_number -cne $version) {
        throw 'thunderstore.toml does not match the project'
    }
    $dll = '.local/bin/Mermaids/Release/netstandard2.1/Mermaids.dll'
    $stream = $zip.GetEntry('plugins/Mermaids.dll').Open()
    try { $hash = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
    if ($hash -ne (Get-FileHash $dll).Hash) { throw 'Packaged DLL differs from Release build' }
} finally { $zip.Dispose() }

New-Item -ItemType Directory -Force .local/release | Out-Null
Copy-Item ".local/packages/$name" .local/release/
Set-Content .local/release/notes.md $section[0].Groups[1].Value.Trim() -Encoding utf8NoBOM
if ($env:GITHUB_OUTPUT) { "zip=$name" >> $env:GITHUB_OUTPUT }
