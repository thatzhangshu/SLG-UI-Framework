param([string]$PackageCache, [string]$SourceRoot)
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot
if (!$PSBoundParameters.ContainsKey('PackageCache')) { $PackageCache = Join-Path $project 'Library/PackageCache' }
if (!$PSBoundParameters.ContainsKey('SourceRoot')) { $SourceRoot = $project }
$version = ((Get-Content "$project/ProjectSettings/ProjectVersion.txt" | Select-String '^m_EditorVersion: ').Line -split ': ')[1]
$runtime = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge"
$mono = "$runtime/bin/mono.exe"
$nunit = Get-Item "$PackageCache/com.unity.ext.nunit@1.0.6/net35/unity-custom/nunit.framework.dll"
$dir = New-Item -Type Directory -Path "$project/HarnessRuns/domain-$([guid]::NewGuid().ToString('N'))"
Copy-Item $nunit.FullName $dir
$node = "$SourceRoot/Assets/_Project/Scripts/Runtime/Framework/RedPoints/RedPointNode.cs"
$tests = "$project/Assets/_Project/Scripts/Tests/EditMode/RedPointTreeTests.cs"
& $mono "$runtime/lib/mono/4.5/mcs.exe" "-out:$dir/probe.exe" "-r:$($nunit.FullName)" "$PSScriptRoot/RedPointProbe.cs" $node $tests
if ($LASTEXITCODE) { exit $LASTEXITCODE }
& $mono "$dir/probe.exe" "$dir/results.xml"
$code = $LASTEXITCODE
Write-Output "$dir/results.xml"
exit $code
