$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (Test-Path 'artifacts/Portable/App/App_Data') {
    throw 'Existing user data detected. Choose a new output directory.'
}
dotnet publish HeatExchange.Web -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.16 -o artifacts/Portable/App
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
'Windows x64' | Set-Content artifacts/Portable/App/portable.flag
Copy-Item packaging/Start.cmd,packaging/Readme.txt artifacts/Portable/
