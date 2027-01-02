# C5CNet documentation drift guard.
# Checks single-owner rules across active docs and source.
# Usage: pwsh -File tools/check-docs.ps1

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$failed = $false

function Fail($msg) {
    Write-Host "[FAIL] $msg" -ForegroundColor Red
    $script:failed = $true
}

function Pass($msg) {
    Write-Host "[PASS] $msg" -ForegroundColor Green
}

# 1. SDK SHA lives only in third_party/starcitizen-sdk/PIN.md
$pinPath = Join-Path $root 'third_party\starcitizen-sdk\PIN.md'
$pinText = Get-Content $pinPath -Raw
if ($pinText -match '([0-9a-f]{40})') {
    $sha = $Matches[1]
    $shortSha = $sha.Substring(0, 7)
    $scanFiles = Get-ChildItem -Path $root -Recurse -File -Include *.md,*.cs,*.js,*.html |
        Where-Object {
            $_.FullName -ne $pinPath -and
            $_.FullName -notmatch '\\(bin|obj|third_party)\\' -and
            $_.Name -ne 'SESSION-LEDGER.md'
        }
    $hits = Select-String -Path $scanFiles.FullName -Pattern $shortSha -ErrorAction SilentlyContinue
    if ($hits) {
        $locs = ($hits | ForEach-Object { "$($_.Path.Replace($root + '\','')):$($_.LineNumber)" }) -join ', '
        Fail "SDK SHA '$shortSha' copied outside PIN.md: $locs"
    } else {
        Pass "SDK SHA lives only in PIN.md"
    }
} else {
    Fail "Could not find 40-char SHA in PIN.md"
}

# 2. Task cards carry no '- **Status:**' lines (status lives only in TASK-INDEX.md)
$taskCards = Get-ChildItem -Path (Join-Path $root 'docs\03-dev-specs\tasks') -Filter *.md -File -ErrorAction SilentlyContinue
$statusHits = if ($taskCards) { Select-String -Path $taskCards.FullName -Pattern '^- \*\*Status:\*\*' -ErrorAction SilentlyContinue } else { $null }
if ($statusHits) {
    $locs = ($statusHits | ForEach-Object { "$($_.Path.Replace($root + '\','')):$($_.LineNumber)" }) -join ', '
    Fail "Duplicate Status lines found in task cards (keep status in TASK-INDEX.md only): $locs"
} else {
    Pass "No duplicate Status lines in task cards"
}

# 3. No ConnectedMock / MOCK badge / Demo Simulator regressions in src/ or active specs
$srcAndSpecs = @(
    Get-ChildItem -Path (Join-Path $root 'src') -Recurse -File -Include *.cs,*.js,*.html -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
    Get-ChildItem -Path (Join-Path $root 'docs\03-dev-specs\specs') -Filter *.md -File -ErrorAction SilentlyContinue
)
$banned = 'ConnectedMock|DemoSimulator|Demo Simulator'
$regHits = if ($srcAndSpecs) { Select-String -Path $srcAndSpecs.FullName -Pattern $banned -ErrorAction SilentlyContinue | Where-Object { $_.Line -notmatch 'DRP-SIM-01|zero `ConnectedMock`|Do \*\*NOT\*\*' } } else { $null }
if ($regHits) {
    $locs = ($regHits | ForEach-Object { "$($_.Path.Replace($root + '\','')):$($_.LineNumber): $($_.Line.Trim())" }) -join '; '
    Fail "Banned state/demo regression found: $locs"
} else {
    Pass "No ConnectedMock / Demo Simulator regressions in src/ or specs/"
}

# 4. .agent/skills/sc-telemetry-compliance and .claude/skills/sc-telemetry-compliance stay mirrored
$agentSkillRoot = Join-Path $root '.agent\skills\sc-telemetry-compliance'
$claudeSkillRoot = Join-Path $root '.claude\skills\sc-telemetry-compliance'
if ((Test-Path -LiteralPath $agentSkillRoot) -and (Test-Path -LiteralPath $claudeSkillRoot)) {
    $agentFiles = Get-ChildItem -LiteralPath $agentSkillRoot -Recurse -File -Force |
        Sort-Object FullName |
        ForEach-Object { "$($_.FullName.Substring($agentSkillRoot.Length + 1)):$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash)" }
    $claudeFiles = Get-ChildItem -LiteralPath $claudeSkillRoot -Recurse -File -Force |
        Sort-Object FullName |
        ForEach-Object { "$($_.FullName.Substring($claudeSkillRoot.Length + 1)):$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash)" }
    $skillDiff = Compare-Object -ReferenceObject $agentFiles -DifferenceObject $claudeFiles
    if ($skillDiff) {
        Fail "Skill mirror drift between .agent/skills/sc-telemetry-compliance and .claude/skills/sc-telemetry-compliance"
    } else {
        Pass "CIG compliance skill mirror (.agent <-> .claude) is in sync"
    }
} else {
    Fail "Missing .agent or .claude sc-telemetry-compliance skill directory"
}

if ($failed) { exit 1 } else { exit 0 }
