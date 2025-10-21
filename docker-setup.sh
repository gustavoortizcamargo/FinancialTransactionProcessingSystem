#!/bin/bash

echo "?? PagueVeloz Docker Setup"
echo "=========================="
echo ""

check_docker() {
    if ! command -v docker &> /dev/null; then
        echo "? Docker não encontrado!"
        echo "   Instale: https://docs.docker.com/get-docker/"
        exit 1
    fi
    
    if ! command -v docker-compose &> /dev/null; then
        echo "? Docker Compose não encontrado!"
        echo "   Instale: https://docs.docker.com/compose/install/"
        exit 1
    fi
    
    echo "? Docker e Docker Compose encontrados"
}

select_environment() {
    echo ""
    echo "Selecione o ambiente:"
    echo "1) Produção (porta 5000)"
    echo "2) Desenvolvimento (porta 5001 + PgAdmin)"
    echo ""
    read -p "Opção [1-2]: " env_choice
    
    case $env_choice in
        1)
            COMPOSE_FILE="docker-compose.yml"
            ENV_NAME="Produção"
            ;;
        2)
            COMPOSE_FILE="docker-compose.dev.yml"
            ENV_NAME="Desenvolvimento"
            ;;
        *)
            echo "? Opção inválida"
            exit 1
            ;;
    esac
}

build_and_start() {
    echo ""
    echo "?? Building imagens Docker..."
    docker-compose -f $COMPOSE_FILE build
    
    echo ""
    echo "?? Iniciando serviços..."
    docker-compose -f $COMPOSE_FILE up -d
    
    echo ""
    echo "? Aguardando serviços ficarem prontos..."
    sleep 10
    
    echo ""
    echo "?? Status dos serviços:"
    docker-compose -f $COMPOSE_FILE ps
}

show_urls() {
    echo ""
    echo "? Ambiente $ENV_NAME iniciado com sucesso!"
    echo ""
    echo "?? URLs de Acesso:"
    
    if [ "$COMPOSE_FILE" = "docker-compose.yml" ]; then
        echo "   API: http://localhost:5000"
        echo "   Swagger: http://localhost:5000/swagger"
        echo "   Health: http://localhost:5000/health"
        echo ""
        echo "?? PostgreSQL:"
        echo "   Host: localhost"
        echo "   Port: 5432"
        echo "   Database: pagueveloz"
        echo "   User: pagueveloz"
        echo "   Password: pagueveloz123"
    else
        echo "   API: http://localhost:5001"
        echo "   Swagger: http://localhost:5001/swagger"
        echo "   Health: http://localhost:5001/health"
        echo "   PgAdmin: http://localhost:5050"
        echo "     Email: admin@pagueveloz.com"
        echo "     Password: admin123"
        echo ""
        echo "?? PostgreSQL:"
        echo "   Host: localhost"
        echo "   Port: 5433"
        echo "   Database: pagueveloz_dev"
        echo "   User: dev"
        echo "   Password: dev123"
    fi
    
    echo ""
    echo "?? Comandos úteis:"
    echo "   Ver logs: docker-compose -f $COMPOSE_FILE logs -f"
    echo "   Parar: docker-compose -f $COMPOSE_FILE down"
    echo "   Restart: docker-compose -f $COMPOSE_FILE restart"
}

check_docker
select_environment
build_and_start
show_urls

echo ""
echo "? Setup concluído!"
