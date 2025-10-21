#!/bin/bash

# PagueVeloz Setup Script
# Este script automatiza o setup inicial do projeto
# Execute com: chmod +x setup.sh && ./setup.sh

echo "====================================="
echo "  PagueVeloz - Setup Automático"
echo "====================================="
echo ""

# Cores
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Verificar se .NET 10 está instalado
echo -e "${YELLOW}?? Verificando .NET 10 SDK...${NC}"
if command -v dotnet &> /dev/null; then
    DOTNET_VERSION=$(dotnet --version)
    if [[ $DOTNET_VERSION == 10.* ]]; then
        echo -e "${GREEN}? .NET $DOTNET_VERSION encontrado${NC}"
    else
        echo -e "${RED}? .NET 10 não encontrado. Versão atual: $DOTNET_VERSION${NC}"
        echo -e "${YELLOW}   Download: https://dotnet.microsoft.com/download/dotnet/10.0${NC}"
        exit 1
    fi
else
    echo -e "${RED}? .NET SDK não encontrado. Instale o .NET 10 SDK${NC}"
    exit 1
fi

echo ""

# Verificar Entity Framework Tools
echo -e "${YELLOW}?? Verificando EF Core Tools...${NC}"
if dotnet tool list -g | grep -q "dotnet-ef"; then
    echo -e "${GREEN}? dotnet-ef já instalado${NC}"
else
    echo -e "${YELLOW}??  Instalando dotnet-ef...${NC}"
    dotnet tool install --global dotnet-ef
    echo -e "${GREEN}? dotnet-ef instalado${NC}"
fi

echo ""

# Perguntar tipo de setup
echo -e "${CYAN}Escolha o tipo de setup:${NC}"
echo "1. SQL Server com Docker (Recomendado para Linux/macOS)"
echo "2. SQL Server Remoto (custom connection string)"
read -p "Digite o número da opção: " SETUP_CHOICE

echo ""

CONNECTION_STRING=""

case $SETUP_CHOICE in
    1)
        echo -e "${YELLOW}?? Configurando SQL Server com Docker...${NC}"
        
        # Verificar se Docker está instalado
        if command -v docker &> /dev/null; then
            echo -e "${GREEN}? Docker encontrado${NC}"
        else
            echo -e "${RED}? Docker não encontrado. Instale Docker Desktop.${NC}"
            exit 1
        fi
        
        CONTAINER_NAME="pageveloz-sqlserver"
        SA_PASSWORD="PagueVeloz@2025"
        
        # Verificar se container já existe
        if docker ps -a --filter "name=$CONTAINER_NAME" --format "{{.Names}}" | grep -q "$CONTAINER_NAME"; then
            echo -e "${YELLOW}??  Container $CONTAINER_NAME já existe${NC}"
            read -p "Deseja reiniciar? (s/n): " RESTART
            if [ "$RESTART" = "s" ]; then
                docker start $CONTAINER_NAME
                echo -e "${GREEN}? Container reiniciado${NC}"
            fi
        else
            echo -e "${YELLOW}?? Criando container SQL Server...${NC}"
            docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=$SA_PASSWORD" \
                -p 1433:1433 --name $CONTAINER_NAME \
                -d mcr.microsoft.com/mssql/server:2022-latest
            
            echo -e "${YELLOW}? Aguardando SQL Server iniciar (30 segundos)...${NC}"
            sleep 30
            echo -e "${GREEN}? Container criado e iniciado${NC}"
        fi
        
        CONNECTION_STRING="Server=localhost,1433;Database=PagueVelozDb;User Id=sa;Password=$SA_PASSWORD;TrustServerCertificate=True;"
        ;;
    2)
        echo -e "${YELLOW}?? Configurando SQL Server Remoto...${NC}"
        read -p "Digite a connection string completa: " CONNECTION_STRING
        ;;
    *)
        echo -e "${RED}? Opção inválida${NC}"
        exit 1
        ;;
esac

echo ""
echo -e "${GREEN}?? Connection String configurada:${NC}"
echo -e "${CYAN}$CONNECTION_STRING${NC}"
echo ""

# Atualizar appsettings.json
echo -e "${YELLOW}??  Atualizando appsettings.json...${NC}"

APP_SETTINGS_PATH="src/PagueVeloz.WebApi/appsettings.json"

if [ -f "$APP_SETTINGS_PATH" ]; then
    # Criar backup
    cp "$APP_SETTINGS_PATH" "$APP_SETTINGS_PATH.bak"
    
    # Atualizar connection string usando jq (se disponível) ou sed
    if command -v jq &> /dev/null; then
        jq --arg cs "$CONNECTION_STRING" '.ConnectionStrings.DefaultConnection = $cs' "$APP_SETTINGS_PATH" > "$APP_SETTINGS_PATH.tmp"
        mv "$APP_SETTINGS_PATH.tmp" "$APP_SETTINGS_PATH"
    else
        # Método alternativo sem jq
        sed -i.bak "s|\"DefaultConnection\": \".*\"|\"DefaultConnection\": \"$CONNECTION_STRING\"|" "$APP_SETTINGS_PATH"
    fi
    
    echo -e "${GREEN}? appsettings.json atualizado${NC}"
else
    echo -e "${RED}? Arquivo appsettings.json não encontrado${NC}"
    exit 1
fi

echo ""

# Build do projeto
echo -e "${YELLOW}?? Compilando projeto...${NC}"
dotnet build --nologo --verbosity quiet
if [ $? -eq 0 ]; then
    echo -e "${GREEN}? Projeto compilado com sucesso${NC}"
else
    echo -e "${RED}? Erro ao compilar projeto${NC}"
    exit 1
fi

echo ""

# Criar migração
echo -e "${YELLOW}?? Criando migração...${NC}"
cd src/PagueVeloz.WebApi

MIGRATION_NAME="AddAccountEntity"

# Verificar se migração já existe
if dotnet ef migrations list --project ../PagueVeloz.Infrastructure --no-build 2>&1 | grep -q "$MIGRATION_NAME"; then
    echo -e "${YELLOW}??  Migração já existe${NC}"
else
    dotnet ef migrations add $MIGRATION_NAME --project ../PagueVeloz.Infrastructure --no-build
    if [ $? -eq 0 ]; then
        echo -e "${GREEN}? Migração criada${NC}"
    else
        echo -e "${RED}? Erro ao criar migração${NC}"
        cd ../..
        exit 1
    fi
fi

echo ""

# Aplicar migração
echo -e "${YELLOW}???  Aplicando migração ao banco de dados...${NC}"
dotnet ef database update --project ../PagueVeloz.Infrastructure --no-build

if [ $? -eq 0 ]; then
    echo -e "${GREEN}? Banco de dados atualizado${NC}"
else
    echo -e "${RED}? Erro ao atualizar banco de dados${NC}"
    cd ../..
    exit 1
fi

cd ../..

echo ""

# Executar testes
echo -e "${YELLOW}?? Executando testes...${NC}"
dotnet test --nologo --verbosity quiet

if [ $? -eq 0 ]; then
    echo -e "${GREEN}? Todos os testes passaram${NC}"
else
    echo -e "${YELLOW}??  Alguns testes falharam (isso é esperado se não houver testes implementados ainda)${NC}"
fi

echo ""
echo "====================================="
echo -e "${GREEN}  ? Setup Concluído!${NC}"
echo "====================================="
echo ""
echo -e "${CYAN}?? Próximos passos:${NC}"
echo "1. Execute a aplicação:"
echo -e "   ${CYAN}dotnet run --project src/PagueVeloz.WebApi${NC}"
echo ""
echo "2. Acesse a API em:"
echo -e "   ${CYAN}https://localhost:7001${NC}"
echo -e "   ${CYAN}http://localhost:5000${NC}"
echo ""
echo "3. Consulte a documentação:"
echo "   - QUICK_START.md (guia rápido)"
echo "   - ACCOUNT_API_README.md (API completa)"
echo "   - IMPLEMENTATION_SUMMARY.md (detalhes técnicos)"
echo ""
echo "4. Testar com curl (exemplos no QUICK_START.md)"
echo ""

read -p "Deseja executar a aplicação agora? (s/n): " RUN_NOW
if [ "$RUN_NOW" = "s" ]; then
    echo ""
    echo -e "${GREEN}?? Iniciando aplicação...${NC}"
    echo -e "${YELLOW}   Pressione Ctrl+C para parar${NC}"
    echo ""
    cd src/PagueVeloz.WebApi
    dotnet run
else
    echo ""
    echo -e "${CYAN}? Setup concluído! Execute 'dotnet run --project src/PagueVeloz.WebApi' quando estiver pronto.${NC}"
fi
