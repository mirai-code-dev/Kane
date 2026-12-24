# Atalhos da pilha do demo público (compose.full.yaml, projeto kane-demo). Uso: ./demo.ps1 [rebuild|up|down|logs|status]
param([ValidateSet('rebuild', 'up', 'down', 'logs', 'status')][string]$Acao = 'rebuild')

$compose = @('compose', '-f', 'compose.full.yaml', '--profile', 'tunnel')
Push-Location $PSScriptRoot
try {
    switch ($Acao) {
        # migrate entra na lista porque o `up --build api worker` não reconstrói a imagem da migração
        'rebuild' { podman @compose up -d --build migrate api worker tunnel }
        'up' { podman @compose up -d sqlserver migrate api worker tunnel }
        'down' { podman @compose down }
        'logs' { podman @compose logs -f --tail 50 api worker }
        'status' { podman @compose ps }
    }
}
finally { Pop-Location }
