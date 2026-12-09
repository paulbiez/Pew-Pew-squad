# Builds and tests the Unity game from the command line, in batch mode
# (same pipeline as Breakitthru). Close the Unity Editor first: batch mode
# can't open a project that's open.
#
#   .\build.ps1 test      EditMode tests -> Builds\test-results.xml
#                         (-Filter runs only the tests whose names match, e.g. -Filter SimulationTests)
#   .\build.ps1 android   test APK, debug-signed -> Builds\Android\PewPewSquad.apk
#   .\build.ps1 windows   Builds\Windows\PewPewSquad.exe (quick test on the PC)
#   .\build.ps1 install   installs Builds\Android\PewPewSquad.apk on the phone connected over USB (adb) and starts it
#
# Every command first copies the art (Tools\sync-assets.mjs, needs Node.js).
# Logs: Builds\<command>.log. Set UNITY to use another Unity install.
param(
    [Parameter(Mandatory = $true)][ValidateSet('test', 'android', 'windows', 'install')][string]$Command,
    [string]$Filter
)
$ErrorActionPreference = 'Stop'

$project = $PSScriptRoot
$builds = Join-Path $project 'Builds'
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor'
$unity = if ($env:UNITY) { $env:UNITY } else { Join-Path $editor 'Unity.exe' }
$adb = Join-Path $editor 'Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$bundleId = 'tech.systemware.game.pewpewsquad'
New-Item -ItemType Directory -Force $builds | Out-Null

function Invoke-Unity([string]$log, [string[]]$arguments, [int[]]$okCodes = @(0)) {
    $logFile = Join-Path $builds "$log.log"
    Write-Host "Unity $log... (log: $logFile)"
    $p = Start-Process -FilePath $unity -Wait -PassThru -NoNewWindow `
        -ArgumentList (@('-batchmode', '-projectPath', "`"$project`"", '-logFile', "`"$logFile`"") + $arguments)
    if ($okCodes -notcontains $p.ExitCode) {
        Get-Content $logFile -Tail 30 | Write-Host
        throw "Unity $log failed (exit $($p.ExitCode)); see $logFile"
    }
}

if ($Command -ne 'install') {
    & node (Join-Path $project 'Tools\sync-assets.mjs')
    if ($LASTEXITCODE -ne 0) { throw 'sync-assets failed (is Node.js installed?)' }
}

switch ($Command) {
    'test' {
        $results = Join-Path $builds 'test-results.xml'
        $testArgs = @('-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$results`"")
        if ($Filter) { $testArgs += @('-testFilter', "`"$Filter`"") }
        Remove-Item $results -ErrorAction SilentlyContinue
        # Unity exits 2 when tests ran and some failed
        Invoke-Unity 'test' $testArgs @(0, 2)
        $xml = [xml](Get-Content $results)
        $run = $xml.'test-run'
        foreach ($case in $xml.SelectNodes("//test-case[@result='Failed']")) {
            Write-Host "FAILED $($case.fullname)"
            Write-Host "  $(($case.failure.message.InnerText -split "`n")[0])"
        }
        Write-Host "$($run.passed) passed, $($run.failed) failed, $($run.skipped) skipped"
        if ([int]$run.failed -gt 0) { exit 1 }
    }
    'android' {
        Invoke-Unity 'android' @('-quit', '-buildTarget', 'Android', '-executeMethod', 'PewPewSquad.EditorTools.ProjectSetup.BuildAndroid')
        Write-Host "-> $builds\Android\PewPewSquad.apk"
    }
    'windows' {
        Invoke-Unity 'windows' @('-quit', '-buildTarget', 'Win64', '-executeMethod', 'PewPewSquad.EditorTools.ProjectSetup.BuildWindows')
        Write-Host "-> $builds\Windows\PewPewSquad.exe"
    }
    'install' {
        $apk = Join-Path $builds 'Android\PewPewSquad.apk'
        if (-not (Test-Path $apk)) { throw "no ${apk}: run .\build.ps1 android first" }
        & $adb install -r $apk
        if ($LASTEXITCODE -ne 0) { throw 'adb install failed (is the phone connected, with USB debugging on?)' }
        & $adb shell monkey -p $bundleId -c android.intent.category.LAUNCHER 1 | Out-Null
    }
}
