param([switch]$Publish)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build 01_Yovchev_208.sln -c Release -warnaserror
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }

    dotnet run --project tests -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }

    if ($Publish) {
        dotnet publish 01_Yovchev_208 -c Release --no-build --self-contained false
        if ($LASTEXITCODE -ne 0) { throw 'Local publish failed.' }
    }
}
finally {
    Pop-Location
}
