# Script de inicialização rápida do repositório Git

Write-Host "=== Configurando Repositório Git ===" -ForegroundColor Green

# 1. Inicializar repositório (se necessário)
if (-not (Test-Path ".git")) {
    Write-Host "`n1. Inicializando repositório Git..." -ForegroundColor Yellow
    git init
    Write-Host "   Repositório inicializado" -ForegroundColor Green
} else {
    Write-Host "`n1. Repositório Git já existe" -ForegroundColor Green
}

# 2. Configurar identidade do desenvolvedor (anônima para o desafio)
Write-Host "`n2. Configurando identidade do desenvolvedor..." -ForegroundColor Yellow
git config user.name "Developer"
git config user.email "dev@example.com"
Write-Host "   Identidade configurada (anônima)" -ForegroundColor Green

# 3. Adicionar remote (se fornecido)
$repoUrl = "https://github.com/gustavoortizcamargo/FinancialTransactionProcessingSystem.git"
Write-Host "`n3. Configurando remote..." -ForegroundColor Yellow

$remotes = git remote
if ($remotes -notcontains "origin") {
    git remote add origin $repoUrl
    Write-Host "   Remote 'origin' adicionado: $repoUrl" -ForegroundColor Green
} else {
    Write-Host "   Remote 'origin' já existe" -ForegroundColor Cyan
    Write-Host "   URL atual: $(git remote get-url origin)" -ForegroundColor Cyan
}

# 4. Adicionar todos os arquivos
Write-Host "`n4. Adicionando arquivos ao stage..." -ForegroundColor Yellow
git add .
Write-Host "   Arquivos adicionados" -ForegroundColor Green

# 5. Criar commit inicial
Write-Host "`n5. Criando commit inicial..." -ForegroundColor Yellow
$commitMsg = "Initial commit - Financial Transaction Processing System"
git commit -m "$commitMsg"
Write-Host "   Commit criado: $commitMsg" -ForegroundColor Green

# 6. Renomear branch para main (se necessário)
Write-Host "`n6. Verificando nome da branch..." -ForegroundColor Yellow
$currentBranch = git branch --show-current
if ($currentBranch -ne "main") {
    git branch -M main
    Write-Host "   Branch renomeada para 'main'" -ForegroundColor Green
} else {
    Write-Host "   Branch já é 'main'" -ForegroundColor Green
}

# 7. Push para o repositório remoto
Write-Host "`n7. Fazendo push para o GitHub..." -ForegroundColor Yellow
Write-Host "   Executando: git push -u origin main" -ForegroundColor Cyan

try {
    git push -u origin main
    Write-Host "   Push realizado com sucesso!" -ForegroundColor Green
} catch {
    Write-Host "   Erro ao fazer push. Possíveis causas:" -ForegroundColor Red
    Write-Host "   - Repositório remoto não existe ou não está acessível" -ForegroundColor Yellow
    Write-Host "   - Credenciais não configuradas" -ForegroundColor Yellow
    Write-Host "   - Branch já existe no remoto (use 'git push --force')" -ForegroundColor Yellow
    Write-Host "`n   Tente fazer push manualmente:" -ForegroundColor Cyan
    Write-Host "   git push -u origin main" -ForegroundColor White
}

# 8. Verificar status final
Write-Host "`n8. Status final do repositório:" -ForegroundColor Yellow
Write-Host "   Branch atual: $(git branch --show-current)" -ForegroundColor White
Write-Host "   Remote: $(git remote get-url origin)" -ForegroundColor White
Write-Host "   Último commit: $(git log -1 --oneline)" -ForegroundColor White

# 9. Próximos passos
Write-Host "`n=== Repositório Configurado ===" -ForegroundColor Green
Write-Host "`nPróximos passos:" -ForegroundColor Cyan
Write-Host "1. Acesse: https://github.com/gustavoortizcamargo/FinancialTransactionProcessingSystem" -ForegroundColor White
Write-Host "2. Verifique se todos os arquivos estão presentes" -ForegroundColor White
Write-Host "3. Revise o README.md" -ForegroundColor White
Write-Host "4. Execute os testes: dotnet test" -ForegroundColor White
Write-Host "5. Teste a aplicação: docker-compose up" -ForegroundColor White

Write-Host "`nComandos úteis:" -ForegroundColor Cyan
Write-Host "  git status              - Ver status do repositório" -ForegroundColor White
Write-Host "  git log --oneline       - Ver histórico de commits" -ForegroundColor White
Write-Host "  git push                - Enviar mudanças para o GitHub" -ForegroundColor White
Write-Host "  git pull                - Baixar mudanças do GitHub" -ForegroundColor White

Write-Host "`n"
