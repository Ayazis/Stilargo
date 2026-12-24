$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    node build.mjs
    if ($LASTEXITCODE) { throw 'Scene export failed' }
    node --test preview.test.mjs match.test.mjs soundfield.test.mjs
    if ($LASTEXITCODE) { throw 'Web tests failed' }
    node offline.mjs
    if ($LASTEXITCODE) { throw 'Browser packaging failed' }
    if (Test-Path '../../Builds/Windows/Stilargo-Three.exe') {
        Copy-Item '../../Builds/Web/*' -Destination '../../Builds/Windows/site' -Force
        Copy-Item 'serve.mjs' -Destination '../../Builds/Windows/serve.mjs' -Force
    }
    Compress-Archive -Path '../../Builds/Web/*' -DestinationPath '../../Builds/Stilargo-Web.zip' -CompressionLevel Fastest -Force
    Write-Host 'Hosting archive ready in Builds/Stilargo-Web.zip'
}
finally { Pop-Location }
