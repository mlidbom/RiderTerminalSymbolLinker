$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot '../../../tools/RiderTerminalSymbolLinker.DevelopmentTools'
$report = New-TemporaryFile

# A Gradle daemon can inherit stdout for hours. Give it a file and wait only for the CLI.
$run = Start-Process dotnet -ArgumentList @('run', '--no-build', '--project', ('"{0}"' -f $tools), '--', 'everyday', 'deploy', '--dry-run') `
    -RedirectStandardOutput $report.FullName -WindowStyle Hidden -PassThru
$run.WaitForExit()
$preview = @(Get-Content -LiteralPath $report.FullName)
$preview
if ($run.ExitCode -ne 0) { throw "The deploy dry run exited with $($run.ExitCode). See $report." }

$installed = @('Rider', 'IntelliJ IDEA', 'PyCharm' | Where-Object {
    Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA "Programs/$_/product-info.json")
})
if ($preview -cmatch 'RiderTerminalSymbolLinker') { throw "The dry run selected the Terminal Symbol Linker. See $report." }
if ($preview.Count -ne $installed.Count) { throw "Expected one Claude Sessions preview per installed IDE. See $report." }
foreach ($ide in $installed) {
    $forIde = @($preview | Where-Object { $_ -clike "*$ide*" -and $_ -clike '*ClaudeSessions*' })
    if ($forIde.Count -ne 1) { throw "Expected one Claude Sessions preview for $ide. See $report." }
}
