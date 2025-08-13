param(
  [switch]$Fresh # use -Fresh on a clean deploy (drops Migrations and re-adds)
)

$ErrorActionPreference = 'Stop'

# --- Config ---
$containerName = 'webshop-db'
$dbName  = 'webshop'
$dbUser  = 'webshop'
$dbPass  = 'webshop'
$dbPort  = 5432
$pgImage = 'postgres:15'
# --------------

Write-Host "▶️  Ensuring Postgres container '$containerName' is running..."

# Stop old container if present
$existing = docker ps -aq -f "name=^${containerName}$"
if ($existing) {
  docker stop $containerName | Out-Null
}

# Run postgres with a healthcheck so we can wait properly
docker run -d --rm `
  --name $containerName `
  -e POSTGRES_DB=$dbName `
  -e POSTGRES_USER=$dbUser `
  -e POSTGRES_PASSWORD=$dbPass `
  -p "${dbPort}:5432" `
  --health-cmd="pg_isready -U $dbUser -d $dbName" `
  --health-interval=2s `
  --health-timeout=3s `
  --health-retries=60 `
  $pgImage | Out-Null

# Wait for healthy
Write-Host "⏳ Waiting for Postgres to be healthy..."
$deadline = (Get-Date).AddMinutes(3)
$state = ""
do {
  Start-Sleep -Seconds 2
  try {
    $state = (docker inspect --format='{{json .State.Health.Status}}' $containerName 2>$null) -replace '"',''
  } catch { $state = "" }
  Write-Host "   - health: $state"
} while ($state -ne 'healthy' -and (Get-Date) -lt $deadline)

if ($state -ne 'healthy') {
  throw "Postgres did not become healthy in time."
}

# Fresh deploy: nuke migrations and re-add initial migration
if ($Fresh) {
  $migrationsPath = Join-Path $PSScriptRoot 'Migrations'
  if (Test-Path $migrationsPath) {
    Write-Host "🧹 Removing Migrations folder (fresh deploy)..."
    Remove-Item -Path $migrationsPath -Recurse -Force -Confirm:$false

    # Pre-create EF Core migrations history table to avoid the initial SELECT error log
    $sb = [System.Text.StringBuilder]::new()

    [void]$sb.AppendLine('CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (')
    [void]$sb.AppendLine('  "MigrationId" varchar(150) NOT NULL,')
    [void]$sb.AppendLine('  "ProductVersion" varchar(32) NOT NULL,')
    [void]$sb.AppendLine('  CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")')
    [void]$sb.AppendLine(');')

    $createHistorySql = $sb.ToString()

    # Pass to docker exec
    $createHistorySql | docker exec -i $containerName psql -U $dbUser -d $dbName -v ON_ERROR_STOP=1 -q
  }

  Write-Host "🧱 Adding initial migration..."
  dotnet ef migrations add initDb
} else {
  # If no migrations exist (e.g. repo clean), create one automatically
  $hasMigrations = Test-Path (Join-Path $PSScriptRoot 'Migrations')
  if (-not $hasMigrations) {
    Write-Host "ℹ️  No Migrations folder found; creating initial migration..."
    dotnet ef migrations add initDb
  }
}

# Apply migrations with simple retry (handles tiny race windows)
$maxTries = 5
for ($i=1; $i -le $maxTries; $i++) {
  try {
    Write-Host "🚀 Updating database (attempt $i/$maxTries)..."
    dotnet ef database update
    break
  } catch {
    if ($i -eq $maxTries) { throw }
    Start-Sleep -Seconds (2 * $i)
  }
}

# Reduce EF Core log noise from the app (hide that 20102 line even if it happens internally)
$env:Logging__LogLevel__Microsoft__EntityFrameworkCore__Database__Command = 'Warning'
$env:Logging__LogLevel__Microsoft__EntityFrameworkCore__Query = 'Warning'

# Run the API
Write-Host "🌐 Starting Web API..."
dotnet run
