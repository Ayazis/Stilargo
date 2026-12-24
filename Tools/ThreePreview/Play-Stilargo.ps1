$ErrorActionPreference = 'Stop'

function Find-NodeWithNpm {
    foreach ($candidate in Get-Command node.exe -CommandType Application -All -ErrorAction SilentlyContinue) {
        $major = & $candidate.Source -p 'process.versions.node.split(".")[0]'
        if ($LASTEXITCODE -ne 0 -or $major -notmatch '^\d+$' -or [int]$major -lt 24) {
            continue
        }

        $npm = Join-Path (Split-Path -Parent $candidate.Source) 'npm.cmd'
        if (Test-Path -LiteralPath $npm -PathType Leaf) {
            return $candidate.Source
        }
    }
}

$originalPath = $env:Path
Push-Location $PSScriptRoot
try {
    $node = Find-NodeWithNpm
    if (!$node) {
        $winget = Get-Command winget.exe -CommandType Application -ErrorAction SilentlyContinue
        if (!$winget) {
            throw 'WinGet is unavailable. Install Node.js 24 or newer from https://nodejs.org/download, then rerun this script.'
        }

        Write-Host 'Installing Node.js LTS...'
        & $winget.Source install --id OpenJS.NodeJS.LTS --exact --source winget
        if ($LASTEXITCODE -ne 0) {
            throw "WinGet could not install Node.js (exit code $LASTEXITCODE)."
        }

        $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
        $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
        $env:Path = "$machinePath;$userPath;$originalPath"
        $node = Find-NodeWithNpm
        if (!$node) {
            throw 'Node.js 24 or newer with npm could not be found after installation. Open a new PowerShell window and rerun this script.'
        }
    }

    $nodeDirectory = Split-Path -Parent $node
    $env:Path = "$nodeDirectory;$env:Path"
    & (Join-Path $nodeDirectory 'npm.cmd') ci --ignore-scripts
    if ($LASTEXITCODE -ne 0) {
        throw "npm could not install the preview dependencies (exit code $LASTEXITCODE)."
    }

    & .\build.ps1
    $playPage = (Resolve-Path -LiteralPath '../../Builds/Offline/Play.html').Path
    Start-Process -FilePath $playPage
}
finally {
    Pop-Location
    $env:Path = $originalPath
}
