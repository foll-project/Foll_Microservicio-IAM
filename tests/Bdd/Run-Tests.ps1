# Runs BDD and existing checks sequentially to avoid shared-project build locks.
# Uses isolated TestServer fixtures; no live services or database credentials required.
$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$resultsDirectory = Join-Path $PSScriptRoot 'TestResults'

dotnet test (Join-Path $PSScriptRoot 'Foll.IAM.Bdd.csproj') --logger 'trx;LogFileName=bdd.trx' --results-directory $resultsDirectory
if ($LASTEXITCODE -ne 0) { throw 'La suite BDD fallo.' }

dotnet run --project (Join-Path $repositoryRoot 'tests/Iam.V1.Checks/Iam.V1.Checks.csproj')
if ($LASTEXITCODE -ne 0) { throw 'Las verificaciones existentes fallaron.' }

