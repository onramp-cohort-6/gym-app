# Regenerates the Dart API client in lib/infrastructure/api/generated/ from openapi/v1.json.
# Windows twin of tool/generate_api.sh.
#
#   tool/generate_api.ps1                     regenerate from the committed snapshot
#   tool/generate_api.ps1 --from <url|file>   refresh the snapshot first, for example
#                                             --from http://localhost:5121/openapi/v1.json
#
# Run it from anywhere; it works in Core.Mobile/. Never edit the generated folder by hand: it is deleted and
# written again on every run.
$ErrorActionPreference = 'Stop'

$from = $null
for ($i = 0; $i -lt $args.Count; $i++) {
    switch -Regex ($args[$i]) {
        '^(--from|-From)$' {
            if ($i + 1 -ge $args.Count) { [Console]::Error.WriteLine('--from needs a URL or a file.'); exit 2 }
            $from = $args[$i + 1]; $i++
        }
        '^(-h|--help)$' { Get-Content $PSCommandPath -TotalCount 9 | ForEach-Object { $_ -replace '^# ?', '' }; exit 0 }
        default { [Console]::Error.WriteLine("Unknown argument: $($args[$i])"); exit 2 }
    }
}

Set-Location (Join-Path $PSScriptRoot '..')
$generated = 'lib/infrastructure/api/generated'

function Invoke-Step([string[]] $command) {
    & $command[0] $command[1..($command.Count - 1)]
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if ($from) {
    $tmp = New-TemporaryFile
    try {
        if ($from -match '^https?://') { Invoke-WebRequest -Uri $from -OutFile $tmp -UseBasicParsing }
        else { Copy-Item -LiteralPath $from -Destination $tmp -Force }
        Move-Item -LiteralPath $tmp -Destination 'openapi/v1.json' -Force
    } finally { if (Test-Path $tmp) { Remove-Item $tmp -Force } }
    Write-Host "Snapshot updated from $from"
}

if (Test-Path $generated) { Remove-Item -Recurse -Force $generated }
Invoke-Step @('fvm', 'dart', 'run', 'swagger_parser')
Invoke-Step @('fvm', 'dart', 'run', 'build_runner', 'build', '--delete-conflicting-outputs')
Invoke-Step @('fvm', 'dart', 'format', $generated)
Write-Host "Generated $generated from openapi/v1.json"
