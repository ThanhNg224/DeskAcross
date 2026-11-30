$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet restore DeskAcross.slnx --locked-mode
    if ($LASTEXITCODE) { throw 'Locked restore failed.' }
    dotnet build DeskAcross.slnx --no-restore -c Release --warnaserror
    if ($LASTEXITCODE) { throw 'Build failed.' }
    dotnet test DeskAcross.slnx --no-build --no-restore -c Release --logger 'trx;LogFilePrefix=windows' --results-directory TestResults
    if ($LASTEXITCODE) { throw 'Tests failed.' }
} finally { Pop-Location }
