param(
    [Parameter(Mandatory)][string]$Managed,
    [Parameter(Mandatory)][string]$BepInEx,
    [string]$Plugin = '.local/bin/Mermaids/Release/netstandard2.1/Mermaids.dll'
)

$ErrorActionPreference = 'Stop'
Add-Type -Path "$BepInEx/core/Mono.Cecil.dll"
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path "$Managed/assembly_valheim.dll").Path)
$mod = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $Plugin).Path)
$count = 0
try {
    if ($mod.MainModule.AssemblyReferences.Name -notcontains 'YamlDotNet' -or
        $mod.MainModule.GetType('YamlDotNet.Serialization.DeserializerBuilder')) {
        throw 'Mermaids.dll must reference the shared YamlDotNet assembly'
    }
    foreach ($file in Get-ChildItem "$PSScriptRoot/../../src/translations" -File -Filter '*.yml') {
        if ($mod.MainModule.Resources.Name -cnotcontains "Siren.translations.$($file.Name)") {
            throw "Missing embedded translation for $($file.Name)"
        }
    }
    foreach ($type in $mod.MainModule.Types) {
        # ServerSync owns its patches and uses named Harmony arguments.
        if ($type.Namespace -eq 'ServerSync') { continue }
        foreach ($patch in $type.Methods) {
            foreach ($attr in $patch.CustomAttributes) {
                if ($attr.AttributeType.FullName -ne 'HarmonyLib.HarmonyPatch') { continue }
                $spec = $attr.ConstructorArguments
                $owner = $game.MainModule.GetType($spec[0].Value.FullName)
                $name = $spec[1].Value
                $label = "$($type.Name).$($patch.Name) -> $($spec[0].Value).$name"
                $targets = @($owner.Methods | Where-Object Name -CEQ $name)
                if ($spec.Count -eq 3) {
                    $argsExpected = $spec[2].Value.Value.FullName -join ','
                    $targets = @($targets | Where-Object { ($_.Parameters.ParameterType.FullName -join ',') -ceq $argsExpected })
                }
                if ($targets.Count -ne 1) { throw "$label has $($targets.Count) matching methods" }
                $target = $targets[0]
                foreach ($param in $patch.Parameters) {
                    $expected = switch -Regex ($param.Name) {
                        '^__instance$' { $owner.FullName }
                        '^__result$' { $target.ReturnType.FullName }
                        '^__state$' { 'local' }
                        '^__(\d+)$' { $target.Parameters[[int]$Matches[1]].ParameterType.FullName }
                        '^___(.+)$' { ($owner.Fields | Where-Object Name -CEQ $Matches[1]).FieldType.FullName }
                        default { throw "$label has unsupported injection $($param.Name)" }
                    }
                    if ($expected -ceq 'local') { continue }
                    $actual = $param.ParameterType.FullName.TrimEnd('&')
                    if (!$expected -or $expected.TrimEnd('&') -cne $actual) {
                        throw "$label parameter $($param.Name) expects $actual, found '$expected'"
                    }
                }
                $count++
            }
        }
    }
    if (!$count) { throw 'No Harmony patches found' }
    Write-Output "Validated $count Harmony handlers against $($game.Name.Name)"
} finally {
    $game.Dispose()
    $mod.Dispose()
}
