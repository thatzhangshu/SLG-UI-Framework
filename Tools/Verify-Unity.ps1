[CmdletBinding()]
param(
    [ValidateSet('Compile','EditMode','PlayMode')] [string]$Mode = 'EditMode',
    [string]$Filter,
    [string]$Project,
    [string]$Editor,
    [ValidateRange(1,120)] [int]$TimeoutMinutes = 15,
    [switch]$StandardTestRunner
)
$ErrorActionPreference = 'Stop'
if (!$PSBoundParameters.ContainsKey('Project')) {
    $Project = Split-Path -Parent $PSScriptRoot
}
$Project = (Resolve-Path $Project).Path
$version = ((Get-Content "$Project/ProjectSettings/ProjectVersion.txt" | Select-String '^m_EditorVersion: ').Line -split ': ')[1]
if (!$Editor) { $Editor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Unity.exe" }
$dir = Join-Path $Project ("HarnessRuns/{0}-{1}-{2}" -f (Get-Date -Format yyyyMMdd-HHmmss), $Mode, [guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $dir | Out-Null
$log = "$dir/editor.log"
$xml = "$dir/results.xml"
$summary = [ordered]@{mode=$Mode; filter=$Filter; version=$version; editor=$Editor; status='Error'; editorExit=$null; passed=0; failed=0; skipped=0; diagnostics=@()}
try {
    $arguments = @('-batchmode','-nographics','-projectPath', $Project,'-logFile',$log)
    if ($Mode -eq 'Compile') {
        if ($Filter) { throw 'Filter requires a test mode.' }
        $arguments += @('-executeMethod','SLG.Editor.HarnessCompile.Check','-quit')
    } elseif (!$StandardTestRunner -and $Mode -eq 'EditMode' -and $Filter -ceq 'RedPointTreeTests' -and
              (Test-Path -LiteralPath "$Project/Assets/_Project/Scripts/Tests/EditMode/RedPointBatch.cs")) {
        $summary.runner = 'SLG.Tests.EditMode.RedPointBatch.Run'
        $arguments += @('-executeMethod',$summary.runner,'-testResults',$xml,'-quit')
    } else {
        $summary.runner = 'Unity Test Framework CLI'
        $arguments += @('-runTests','-testPlatform',$Mode,'-testResults',$xml)
        if ($Filter) { $arguments += @('-testFilter',$Filter) }
    }
    $quoted = $arguments | ForEach-Object { if ($_ -match '"') { throw 'Invalid quote in argument.' }; '"'+$_+'"' }
    $process = Start-Process -FilePath $Editor -ArgumentList $quoted -PassThru -WindowStyle Hidden
    $summary.editorPid = $process.Id
    $deadline = [DateTime]::UtcNow.AddMinutes($TimeoutMinutes)
    $timedOut = $false
    while (!$process.WaitForExit(1000)) {
        $process.Refresh()
        $title = $process.MainWindowTitle
        if ($title -and $summary.diagnostics -notcontains $title) {
            $summary.diagnostics += $title
        }
        if ([DateTime]::UtcNow -lt $deadline) { continue }
        $timedOut = $true
        $summary.diagnostics += 'Editor timed out.'
        $process.Kill()
        $process.WaitForExit()
        break
    }
    $summary.editorExit = $process.ExitCode
    if (Test-Path $log) {
        $summary.diagnostics += @(Select-String -LiteralPath $log -Pattern 'error CS\d+|fatal error|licensing.*(fail|error)|Aborting batchmode|Access is denied' | Select-Object -First 12 -ExpandProperty Line)
    }
    if ($Mode -eq 'Compile') {
        if (!(Test-Path $log) -or !(Select-String -LiteralPath $log -SimpleMatch '[Harness] compile-ok' -Quiet)) { throw 'Compile entry point did not confirm completion.' }
    } else {
        if (!(Test-Path -LiteralPath $xml)) { throw "Editor exited with $($process.ExitCode) before writing test results. Editor log present: $(Test-Path -LiteralPath $log)." }
        [xml]$report = Get-Content -LiteralPath $xml -Raw
        $run = $report.'test-run'
        $summary.passed = [int]$run.passed
        $summary.failed = [int]$run.failed
        $summary.skipped = [int]$run.skipped
        $summary.diagnostics += @($report.SelectNodes('//test-case[failure]') | ForEach-Object { "$($_.fullname) | $($_.failure.message.InnerText)" })
        if ($summary.failed -or $run.result -eq 'Failed') { $summary.status='Failed'; throw 'Test run failed.' }
        if ($run.result -ne 'Passed' -or !$summary.passed) { throw 'No passing test run.' }
    }
    if ($timedOut -or $process.ExitCode -ne 0) { throw "Editor exited with $($process.ExitCode)." }
    $summary.status = 'Passed'
} catch {
    $summary.diagnostics += $_.Exception.Message
} finally {
    $summary | ConvertTo-Json -Depth 4 | Set-Content "$dir/summary.json" -Encoding UTF8
    Write-Output "$dir/summary.json"
}
if ($summary.status -ne 'Passed') { exit 1 }
exit 0
