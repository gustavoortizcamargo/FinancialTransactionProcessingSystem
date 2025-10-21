#!/bin/bash

# Script para reset completo do Docker e recriação do banco de dados

echo "?? PagueVeloz - Reset Completo do Docker"
echo "========================================"
echo ""

# Função para perguntar ao usuário
confirm() {
    read -p "$1 (s/n): " -n 1 -r
    echo
    [[ $REPLY =~ ^[Ss]$ ]]
}

# Verificar qual ambiente
if [ "$1" == "dev" ]; then
    COMPOSE_FILE="docker-compose.dev.yml"
    VOLUME_NAME="desafio-pague-veloz_postgres_dev_data"
    CONTAINER_API="pagueveloz-api-dev"
    CONTAINER_DB="pagueveloz-postgres-dev"
    PORT="5001"
    echo "?? Modo: DESENVOLVIMENTO"
else
    COMPOSE_FILE="docker-compose.yml"
    VOLUME_NAME="desafio-pague-veloz_postgres_data"
    CONTAINER_API="pagueveloz-api"
    CONTAINER_DB="pagueveloz-postgres"
    PORT="5000"
    echo "?? Modo: PRODUÇÃO"
fi

echo ""

# Confirmar ação
if ! confirm "??  Isso vai apagar TODOS os dados do banco. Continuar?"; then
    echo "Operação cancelada."
    exit 0
fi

echo ""
echo "?? Passo 1: Parando containers..."
docker-compose -f $COMPOSE_FILE down

echo ""
echo "???  Passo 2: Removendo volumes antigos..."
docker volume rm $VOLUME_NAME 2>/dev/null || echo "Volume não encontrado (ok se for primeira execução)"

echo ""
echo "???  Passo 3: Construindo imagens..."
docker-compose -f $COMPOSE_FILE build --no-cache

echo ""
echo "?? Passo 4: Iniciando containers..."
docker-compose -f $COMPOSE_FILE up -d

echo ""
echo "? Passo 5: Aguardando serviços ficarem prontos..."
echo "   Isso pode levar até 60 segundos..."

# Aguardar PostgreSQL
echo -n "   - PostgreSQL: "
for i in {1..30}; do
    if docker exec $CONTAINER_DB pg_isready -U pagueveloz >/dev/null 2>&1 || \
       docker exec $CONTAINER_DB pg_isready -U dev >/dev/null 2>&1; then
        echo "? Pronto"
        break
    fi
    echo -n "."
    sleep 2
done

# Aguardar API
echo -n "   - API: "
for i in {1..30}; do
    if curl -s http://localhost:$PORT/health >/dev/null 2>&1; then
        echo "? Pronto"
        break
    fi
    echo -n "."
    sleep 2
done

echo ""
echo "?? Passo 6: Verificando logs da aplicação..."
echo ""
docker logs $CONTAINER_API --tail 20

echo ""
echo "?? Passo 7: Verificando banco de dados..."
echo ""

if [ "$1" == "dev" ]; then
    docker exec $CONTAINER_DB psql -U dev -d pagueveloz_dev -c "\dt" 2>/dev/null
else
    docker exec $CONTAINER_DB psql -U pagueveloz -d pagueveloz -c "\dt" 2>/dev/null
fi

echo ""
echo "? Processo concluído!"
echo ""
echo "?? Próximos passos:"
echo "   1. Verifique se há tabelas listadas acima"
echo "   2. Acesse: http://localhost:$PORT/swagger"
echo "   3. Teste o health check: curl http://localhost:$PORT/health"
echo ""
echo "?? Ver logs em tempo real:"
echo "   docker logs $CONTAINER_API -f"
echo ""
echo "?? Comandos úteis:"
echo "   - Parar: docker-compose -f $COMPOSE_FILE down"
echo "   - Logs API: docker logs $CONTAINER_API -f"
echo "   - Logs DB: docker logs $CONTAINER_DB -f"
echo "   - Conectar DB: docker exec -it $CONTAINER_DB psql -U pagueveloz -d pagueveloz"
echo ""
