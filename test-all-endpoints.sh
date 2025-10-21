#!/bin/bash

# ?? Script de Teste Completo - PagueVeloz API

echo "?? PagueVeloz API - Teste Completo de Todos os Endpoints"
echo "======================================================================"

BASE_URL="http://localhost:5189"
TESTS_PASSED=0
TESTS_FAILED=0

# Cores
GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
MAGENTA='\033[0;35m'
NC='\033[0m' # No Color

test_endpoint() {
    local name="$1"
    local method="$2"
    local endpoint="$3"
    local expected_status="$4"
    local body="$5"
    local headers="$6"
    
    echo -e "\n${YELLOW}?? Testando: $name${NC}"
    echo "   $method $endpoint"
    
    if [ -n "$body" ]; then
        if [ -n "$headers" ]; then
            response=$(curl -s -w "\n%{http_code}" -X "$method" "$BASE_URL$endpoint" \
                -H "Content-Type: application/json" \
                -H "$headers" \
                -d "$body")
        else
            response=$(curl -s -w "\n%{http_code}" -X "$method" "$BASE_URL$endpoint" \
                -H "Content-Type: application/json" \
                -d "$body")
        fi
    else
        if [ -n "$headers" ]; then
            response=$(curl -s -w "\n%{http_code}" -X "$method" "$BASE_URL$endpoint" \
                -H "$headers")
        else
            response=$(curl -s -w "\n%{http_code}" -X "$method" "$BASE_URL$endpoint")
        fi
    fi
    
    status_code=$(echo "$response" | tail -n1)
    body_response=$(echo "$response" | sed '$d')
    
    if [ "$status_code" == "$expected_status" ]; then
        echo -e "   ${GREEN}? PASSED - Status: $status_code${NC}"
        ((TESTS_PASSED++))
        echo "$body_response"
    else
        echo -e "   ${RED}? FAILED - Expected: $expected_status, Got: $status_code${NC}"
        ((TESTS_FAILED++))
    fi
}

echo -e "\n${MAGENTA}?? 1. Health Check${NC}"
echo "----------------------------------------------------------------------"

test_endpoint "Health Check" "GET" "/health" "200"

echo -e "\n${MAGENTA}?? 2. Autenticação${NC}"
echo "----------------------------------------------------------------------"

# Gerar email único
TIMESTAMP=$(date +%Y%m%d%H%M%S)
TEST_EMAIL="teste.${TIMESTAMP}@example.com"

# Registrar usuário
REGISTER_BODY='{
  "name": "Teste Completo '"$TIMESTAMP"'",
  "email": "'"$TEST_EMAIL"'",
  "password": "Senha@123",
  "initialBalance": 1000000
}'

REGISTER_RESPONSE=$(curl -s -X POST "$BASE_URL/api/auth/register" \
    -H "Content-Type: application/json" \
    -d "$REGISTER_BODY")

TOKEN=$(echo "$REGISTER_RESPONSE" | jq -r '.token')
USER_ID=$(echo "$REGISTER_RESPONSE" | jq -r '.user.id')

if [ "$TOKEN" != "null" ] && [ -n "$TOKEN" ]; then
    echo -e "${GREEN}? Usuário Registrado${NC}"
    echo "   ?? Token: ${TOKEN:0:30}..."
    echo "   ?? User ID: $USER_ID"
    ((TESTS_PASSED++))
    
    AUTH_HEADER="Authorization: Bearer $TOKEN"
    
    # Login
    LOGIN_BODY='{
      "email": "'"$TEST_EMAIL"'",
      "password": "Senha@123"
    }'
    
    test_endpoint "Login" "POST" "/api/auth/login" "200" "$LOGIN_BODY"
    
    # Ver perfil público
    test_endpoint "Ver Perfil Público" "GET" "/api/auth/profile/$USER_ID" "200"
    
    echo -e "\n${MAGENTA}?? 3. Gerenciamento de Usuários${NC}"
    echo "----------------------------------------------------------------------"
    
    # Ver próprio perfil
    test_endpoint "Ver Próprio Perfil" "GET" "/api/users/profile" "200" "" "$AUTH_HEADER"
    
    # Atualizar perfil
    UPDATE_BODY='{
      "id": "'"$USER_ID"'",
      "name": "Teste Atualizado '"$TIMESTAMP"'"
    }'
    
    test_endpoint "Atualizar Perfil" "PUT" "/api/users/profile" "200" "$UPDATE_BODY" "$AUTH_HEADER"
    
    # Ver saldo
    test_endpoint "Ver Saldo" "GET" "/api/users/balance" "200" "" "$AUTH_HEADER"
    
    echo -e "\n${MAGENTA}?? 4. Gerenciamento de Contas${NC}"
    echo "----------------------------------------------------------------------"
    
    # Criar conta
    ACCOUNT_ID="ACC-TEST-$TIMESTAMP"
    CREATE_ACCOUNT_BODY='{
      "accountId": "'"$ACCOUNT_ID"'",
      "customerId": "'"$USER_ID"'",
      "creditLimit": 50000,
      "currency": "BRL"
    }'
    
    ACCOUNT_RESPONSE=$(curl -s -X POST "$BASE_URL/api/accounts" \
        -H "Content-Type: application/json" \
        -H "$AUTH_HEADER" \
        -d "$CREATE_ACCOUNT_BODY")
    
    CREATED_ACCOUNT_ID=$(echo "$ACCOUNT_RESPONSE" | jq -r '.accountId')
    
    if [ "$CREATED_ACCOUNT_ID" != "null" ] && [ -n "$CREATED_ACCOUNT_ID" ]; then
        echo -e "${GREEN}? Conta Criada${NC}"
        echo "   ?? Account ID: $CREATED_ACCOUNT_ID"
        ((TESTS_PASSED++))
        
        # Buscar conta
        test_endpoint "Buscar Conta" "GET" "/api/accounts/$CREATED_ACCOUNT_ID" "200" "" "$AUTH_HEADER"
        
        echo -e "\n${MAGENTA}?? 5. Operações Financeiras${NC}"
        echo "----------------------------------------------------------------------"
        
        # Operação de Crédito
        CREDIT_BODY='{
          "operation": "credit",
          "account_id": "'"$CREATED_ACCOUNT_ID"'",
          "amount": 500000,
          "currency": "BRL",
          "reference_id": "CREDIT-'"$TIMESTAMP"'",
          "metadata": {
            "description": "Depósito de teste"
          }
        }'
        
        test_endpoint "Operação de Crédito" "POST" "/api/accounts/operations" "200" "$CREDIT_BODY" "$AUTH_HEADER"
        
        # Teste de Idempotência
        test_endpoint "Idempotência" "POST" "/api/accounts/operations" "200" "$CREDIT_BODY" "$AUTH_HEADER"
        
        # Operação de Débito
        DEBIT_BODY='{
          "operation": "debit",
          "account_id": "'"$CREATED_ACCOUNT_ID"'",
          "amount": 100000,
          "currency": "BRL",
          "reference_id": "DEBIT-'"$TIMESTAMP"'",
          "metadata": {
            "description": "Pagamento de teste"
          }
        }'
        
        test_endpoint "Operação de Débito" "POST" "/api/accounts/operations" "200" "$DEBIT_BODY" "$AUTH_HEADER"
        
        # Operação de Reserva
        RESERVE_BODY='{
          "operation": "reserve",
          "account_id": "'"$CREATED_ACCOUNT_ID"'",
          "amount": 50000,
          "currency": "BRL",
          "reference_id": "RESERVE-'"$TIMESTAMP"'",
          "metadata": {
            "description": "Reserva para hotel"
          }
        }'
        
        test_endpoint "Operação de Reserva" "POST" "/api/accounts/operations" "200" "$RESERVE_BODY" "$AUTH_HEADER"
    fi
    
    echo -e "\n${MAGENTA}?? 6. Transações${NC}"
    echo "----------------------------------------------------------------------"
    
    # Listar transações
    test_endpoint "Listar Transações" "GET" "/api/transactions?pageNumber=1&pageSize=10" "200" "" "$AUTH_HEADER"
    
    echo -e "\n${MAGENTA}? 7. Testes de Erro${NC}"
    echo "----------------------------------------------------------------------"
    
    # Sem autenticação
    test_endpoint "Sem Token" "GET" "/api/users/profile" "401"
    
    # Token inválido
    test_endpoint "Token Inválido" "GET" "/api/users/profile" "401" "" "Authorization: Bearer token-invalido"
    
    # Conta inexistente
    test_endpoint "Conta Inexistente" "GET" "/api/accounts/CONTA-NAO-EXISTE" "404" "" "$AUTH_HEADER"
else
    echo -e "${RED}? Falha ao registrar usuário${NC}"
    ((TESTS_FAILED++))
fi

echo -e "\n======================================================================"
echo -e "${CYAN}?? RESUMO DOS TESTES${NC}"
echo "======================================================================"

TOTAL_TESTS=$((TESTS_PASSED + TESTS_FAILED))
echo -e "\n${GREEN}? Testes Passaram: $TESTS_PASSED${NC}"
echo -e "${RED}? Testes Falharam: $TESTS_FAILED${NC}"
echo -e "${YELLOW}?? Total de Testes: $TOTAL_TESTS${NC}"

if [ $TOTAL_TESTS -gt 0 ]; then
    SUCCESS_RATE=$(echo "scale=2; $TESTS_PASSED * 100 / $TOTAL_TESTS" | bc)
    echo -e "\n?? Taxa de Sucesso: ${SUCCESS_RATE}%"
fi

if [ $TESTS_FAILED -eq 0 ]; then
    echo -e "\n${GREEN}?? TODOS OS TESTES PASSARAM! ??${NC}"
else
    echo -e "\n${YELLOW}??  Alguns testes falharam. Revise os logs acima.${NC}"
fi

echo -e "\n======================================================================"
