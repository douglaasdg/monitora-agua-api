# Gera os dois ZIPs da entrega da atividade na pasta entrega/ e confere o conteúdo.
#
#   powershell -ExecutionPolicy Bypass -File scripts/gerar-zips.ps1
#
# 1. EsgAgua-codigo-fonte.zip: o código do ÚLTIMO COMMIT (git archive), então nunca leva bin/, obj/, .vs/ nem .env.
# 2. EsgAgua-postman.zip: a coleção e os ambientes da pasta postman/.

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
Set-Location $raiz

if (git status --porcelain) {
    Write-Warning "Há alterações não commitadas. Elas NÃO entram no ZIP do código (ele usa o último commit). Faça commit e rode de novo."
}

$pasta = Join-Path $raiz 'entrega'
New-Item -ItemType Directory -Force $pasta | Out-Null
$zipCodigo = Join-Path $pasta 'EsgAgua-codigo-fonte.zip'
$zipPostman = Join-Path $pasta 'EsgAgua-postman.zip'
Remove-Item $zipCodigo, $zipPostman -ErrorAction SilentlyContinue

git archive --format=zip --prefix=EsgAgua/ --output=$zipCodigo HEAD
if ($LASTEXITCODE -ne 0) { throw "git archive falhou." }
Compress-Archive -Path (Join-Path $raiz 'postman\*') -DestinationPath $zipPostman

# ---------- Conferência ----------
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-Entradas([string]$zip) {
    $arquivo = [IO.Compression.ZipFile]::OpenRead($zip)
    try { return @($arquivo.Entries | ForEach-Object { $_.FullName }) } finally { $arquivo.Dispose() }
}

$problemas = @()
$codigo = Get-Entradas $zipCodigo
$postman = Get-Entradas $zipPostman

$obrigatorios = @(
    'EsgAgua/Dockerfile',
    'EsgAgua/docker-compose.yml',
    'EsgAgua/.env.example',
    'EsgAgua/EsgAgua.sln',
    'EsgAgua/README.md',
    'EsgAgua/src/EsgAgua.Api/Program.cs'
)
foreach ($item in $obrigatorios) {
    if ($codigo -notcontains $item) { $problemas += "Falta no ZIP do código: $item" }
}

$migrations = @($codigo | Where-Object { $_ -match '^EsgAgua/src/EsgAgua\.Api/Migrations/.+\.cs$' })
if ($migrations.Count -eq 0) { $problemas += 'Falta a pasta Migrations/ no ZIP do código.' }

$proibidos = @($codigo | Where-Object { $_ -match '/(bin|obj|\.vs)/' -or $_ -match '(^|/)\.env$' })
foreach ($item in $proibidos) { $problemas += "Não deveria estar no ZIP do código: $item" }

if (-not ($postman | Where-Object { $_ -like '*.postman_collection.json' })) {
    $problemas += 'Falta a coleção (.postman_collection.json) no ZIP do Postman.'
}

Write-Host ''
Write-Host ("Código:  {0}  ({1} arquivos, {2:N0} KB, {3} arquivos de migration)" -f $zipCodigo, $codigo.Count, ((Get-Item $zipCodigo).Length / 1KB), $migrations.Count)
Write-Host ("Postman: {0}  ({1} arquivos)" -f $zipPostman, $postman.Count)
$postman | ForEach-Object { Write-Host "         - $_" }
Write-Host ''

if ($problemas.Count -gt 0) {
    $problemas | ForEach-Object { Write-Host "ERRO: $_" -ForegroundColor Red }
    exit 1
}
Write-Host 'OK: Dockerfile, docker-compose e Migrations presentes; sem bin/, obj/, .vs/ ou .env.' -ForegroundColor Green
