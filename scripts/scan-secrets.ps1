param(
    [switch]$IncludeHistory
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = (& git rev-parse --show-toplevel).Trim()
if (-not $repositoryRoot) {
    throw 'Execute o scanner dentro do repositório Git.'
}
Set-Location -LiteralPath $repositoryRoot

$placeholderPattern = '(?i)(example|placeholder|change[-_ ]?me|replace[-_ ]?me|your[-_ ]|test[-_ ]?only|dummy|sample|<[^>]+>|\$\{|\{[A-Z_][A-Z0-9_.:-]*\}|%[A-Z_]+%)'
$rules = @(
    @{ Name = 'AWS access key'; Pattern = 'AKIA[0-9A-Z]{16}'; Capture = $null },
    @{ Name = 'AWS temporary access key'; Pattern = 'ASIA[0-9A-Z]{16}'; Capture = $null },
    @{ Name = 'GitHub token'; Pattern = '(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{50,})'; Capture = $null },
    @{ Name = 'OpenAI-style secret'; Pattern = 'sk-(?:proj-)?[A-Za-z0-9_-]{20,}'; Capture = $null },
    @{ Name = 'Slack token'; Pattern = 'xox[baprs]-[A-Za-z0-9-]{20,}'; Capture = $null },
    @{ Name = 'Private key'; Pattern = '-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----'; Capture = $null },
    @{ Name = 'Configured API/client key'; Pattern = '(?im)["'']?(?:api[_ -]?key|apikey|client[_ -]?secret)["'']?\s*[:=]\s*["''](?<value>[^"''\r\n]{12,})["'']'; Capture = 'value' },
    @{ Name = 'Configured API key collection'; Pattern = '(?is)["'']?(?:api[_ -]?key|apikey)["'']?\s*:\s*\{.{0,300}?\[\s*["''](?<value>[^"''\r\n]{12,})["'']'; Capture = 'value' },
    @{ Name = 'Connection string password'; Pattern = '(?i)(?:;|["''])(?:password|pwd)\s*=\s*(?<value>[^;\s"'']{8,})(?:;|["''])'; Capture = 'value' }
)

$binaryExtensions = @(
    '.png', '.jpg', '.jpeg', '.gif', '.ico', '.woff', '.woff2', '.ttf', '.zip',
    '.dll', '.exe', '.pdb', '.pdf', '.db', '.sqlite', '.lock'
)
$findings = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)

function Test-SensitivePath([string]$Path, [string]$Location) {
    $normalized = $Path.Replace('\', '/').ToLowerInvariant()
    $isEnvironmentFile = $normalized -match '(^|/)\.env($|\.)' -and $normalized -notmatch '\.env\.example$'
    $isCredentialFile = $normalized -match '\.(pem|key|pfx|p12|snk)$'
    if ($isEnvironmentFile -or $isCredentialFile) {
        [void]$findings.Add("Tracked sensitive file | $Location | $Path")
    }
}

function Test-SecretContent([string]$Content, [string]$Path, [string]$Location) {
    foreach ($rule in $rules) {
        $matches = [regex]::Matches($Content, $rule.Pattern)
        foreach ($match in $matches) {
            if ($rule.Capture) {
                $candidate = $match.Groups[$rule.Capture].Value
                if ($candidate -match $placeholderPattern) {
                    continue
                }
            }
            [void]$findings.Add("$($rule.Name) | $Location | $Path")
        }
    }
}

function Test-FileContent([string]$Path, [string]$Location, [scriptblock]$Reader) {
    if ($binaryExtensions -contains [IO.Path]::GetExtension($Path).ToLowerInvariant()) {
        return
    }

    Test-SensitivePath $Path $Location
    try {
        $content = & $Reader
        if ($null -ne $content) {
            Test-SecretContent ([string]$content) $Path $Location
        }
    }
    catch {
        # Arquivos ilegíveis/binários não devem fazer o scanner revelar conteúdo.
    }
}

$currentFiles = @(& git ls-files --cached --others --exclude-standard)
foreach ($path in $currentFiles) {
    Test-FileContent $path 'working-tree' { Get-Content -LiteralPath $path -Raw }
}

if ($IncludeHistory) {
    $commits = @(& git rev-list --all)
    foreach ($commit in $commits) {
        $shortCommit = $commit.Substring(0, 8)
        $paths = @(& git ls-tree -r --name-only $commit)
        foreach ($path in $paths) {
            Test-FileContent $path $shortCommit { (& git show "${commit}:$path" 2>$null) -join "`n" }
        }
    }
}

if ($findings.Count -gt 0) {
    Write-Host "Possíveis segredos encontrados ($($findings.Count)). Somente regra, local e caminho são exibidos."
    $findings | Sort-Object | ForEach-Object { Write-Host " - $_" }
    exit 1
}

Write-Host "Nenhum segredo de alta confiança encontrado em $($currentFiles.Count) arquivos."
