# Financial Transaction Processing System

Sistema de processamento de transações financeiras desenvolvido em .NET 9 com arquitetura em camadas, implementando operações de crédito, débito, reserva, captura e transferência entre contas.

## Visão Geral

API RESTful para gerenciamento de contas financeiras e processamento de operações monetárias com suporte a:
- Operações de crédito e débito
- Sistema de reserva e captura (two-phase commit)
- Transferências entre contas
- Limite de crédito configurável
- Idempotência de operações
- Processamento em lote

## Arquitetura e Decisões Técnicas

### Padrões Arquiteturais

**Clean Architecture**: Separação clara em camadas com dependências unidirecionais:
- Domain: Entidades, value objects e regras de negócio
- Application: Use cases, DTOs e validações
- Infrastructure: Implementações de persistência e serviços externos
- WebApi: Controllers e configurações HTTP

**CQRS com MediatR**: Segregação de comandos (write) e consultas (read), reduzindo acoplamento entre componentes e facilitando testes e manutenção.

**Domain-Driven Design**: 
- Entidades ricas com encapsulamento de lógica de negócio
- Value objects para conceitos como Money e Email
- Domain events para comunicação entre agregados
- Repository pattern para abstração de persistência

### Estrutura de Camadas

```
src/
├── PagueVeloz.Domain/              # Camada de domínio
│   ├── Entities/                   # Entidades de domínio
│   ├── ValueObjects/               # Objetos de valor
│   ├── Events/                     # Eventos de domínio
│   ├── Exceptions/                 # Exceções de negócio
│   └── Repositories/               # Interfaces de repositórios
│
├── PagueVeloz.Application/         # Camada de aplicação
│   ├── Commands/                   # Comandos (write)
│   ├── Queries/                    # Consultas (read)
│   ├── Handlers/                   # Handlers MediatR
│   ├── DTOs/                       # Data Transfer Objects
│   ├── Validators/                 # FluentValidation
│   └── Services/                   # Interfaces de serviços
│
├── PagueVeloz.Infrastructure/      # Camada de infraestrutura
│   ├── Data/                       # EF Core context e configurations
│   ├── Repositories/               # Implementações de repositórios
│   ├── Services/                   # Implementações de serviços
│   └── Resilience/                 # Políticas de resiliência
│
└── PagueVeloz.WebApi/              # Camada de apresentação
    ├── Controllers/                # Endpoints REST
    ├── Middleware/                 # Middlewares customizados
    └── Extensions/                 # Service registrations

tests/
├── PagueVeloz.Tests.Unit/         # Testes unitários
└── PagueVeloz.Tests.Integration/  # Testes de integração
```

## Tecnologias e Frameworks

### Core
- **.NET 9.0**: Framework principal com suporte LTS
- **ASP.NET Core**: API REST com controllers
- **Entity Framework Core 9.0**: ORM para acesso a dados

### Persistência
- **PostgreSQL 16**: Banco de dados principal em produção
- **EF Core InMemory**: Provider para testes de integração

### Padrões e Bibliotecas
- **MediatR 12.x**: Implementação do padrão Mediator
- **FluentValidation 11.x**: Validações declarativas
- **Serilog**: Logging estruturado

### Testes
- **xUnit**: Framework de testes
- **Moq**: Biblioteca de mocking
- **FluentAssertions**: Assertions expressivas
- **WebApplicationFactory**: Testes de integração

### Segurança
- **JWT Bearer**: Autenticação stateless
- **BCrypt.Net**: Hashing de senhas

### DevOps
- **Docker**: Containerização
- **Docker Compose**: Orquestração local

## Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [PostgreSQL 16+](https://www.postgresql.org/download/) (para execução local)
- [Docker Desktop](https://www.docker.com/products/docker-desktop) (opcional)
- Git

## Instalação e Configuração

### 1. Clonar o Repositório

```bash
git clone <repository-url>
cd financial-transaction-system
```

### 2. Configurar Banco de Dados

#### Opção A: PostgreSQL Local

```bash
# Instalar PostgreSQL
# Windows: Use o instalador oficial
# Linux: sudo apt-get install postgresql-16
# Mac: brew install postgresql@16

# Criar banco de dados
psql -U postgres
CREATE DATABASE pagueveloz;
CREATE USER pagueveloz WITH PASSWORD 'pagueveloz123';
GRANT ALL PRIVILEGES ON DATABASE pagueveloz TO pagueveloz;
\q
```

#### Opção B: Docker (Recomendado)

```bash
# Apenas o banco de dados
docker-compose up -d postgres

# API + Banco de dados
docker-compose up --build
```

### 3. Configurar Variáveis de Ambiente

Edite `src/PagueVeloz.WebApi/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=pagueveloz;Username=pagueveloz;Password=pagueveloz123"
  },
  "Jwt": {
    "SecretKey": "sua-chave-secreta-com-minimo-32-caracteres-para-seguranca",
    "Issuer": "PagueVeloz",
    "Audience": "PagueVelozApi",
    "ExpirationInHours": 24
  }
}
```

### 4. Aplicar Migrations

```bash
cd src/PagueVeloz.WebApi
dotnet ef database update
```

## Executar a Aplicação

### Desenvolvimento Local

```bash
# Restaurar dependências
dotnet restore

# Compilar
dotnet build

# Executar
dotnet run --project src/PagueVeloz.WebApi
```

A API estará disponível em:
- HTTP: http://localhost:5189
- Swagger: http://localhost:5189/swagger

### Docker

```bash
# Subir todos os serviços
docker-compose up --build

# Apenas build
docker-compose build

# Parar serviços
docker-compose down
```

A API estará disponível em:
- HTTP: http://localhost:5000
- Swagger: http://localhost:5000/swagger

## Executar Testes

```bash
# Todos os testes
dotnet test

# Apenas testes unitários
dotnet test tests/PagueVeloz.Tests.Unit

# Apenas testes de integração
dotnet test tests/PagueVeloz.Tests.Integration

# Com cobertura de código
dotnet test --collect:"XPlat Code Coverage"

# Filtrar por nome
dotnet test --filter "FullyQualifiedName~AccountsControllerTests"

# Verbosity detalhada
dotnet test --logger "console;verbosity=detailed"
```

## Documentação da API

### Swagger/OpenAPI

Acesse a documentação interativa em:
- Local: http://localhost:5189/swagger
- Docker: http://localhost:5000/swagger

### Endpoints Principais

#### Autenticação
```
POST   /api/auth/register        # Registrar novo usuário
POST   /api/auth/login           # Autenticar e obter token
GET    /api/auth/profile/{id}    # Obter perfil do usuário
```

#### Contas (requer autenticação)
```
POST   /api/accounts                    # Criar nova conta
GET    /api/accounts/{accountId}        # Consultar conta
POST   /api/accounts/operations         # Processar operação
POST   /api/accounts/operations/batch   # Processar operações em lote
```

#### Transações (requer autenticação)
```
POST   /api/transactions           # Criar transação
GET    /api/transactions           # Listar transações
GET    /api/transactions/{id}      # Consultar transação
PUT    /api/transactions/{id}      # Atualizar transação
DELETE /api/transactions/{id}      # Remover transação
```

#### Usuários (requer autenticação)
```
GET    /api/users                  # Listar usuários
GET    /api/users/profile          # Perfil do usuário autenticado
GET    /api/users/balance          # Saldo do usuário
PUT    /api/users/{id}             # Atualizar usuário
DELETE /api/users/{id}             # Remover usuário
```

#### Health Check
```
GET    /health                     # Status da aplicação
```

## Exemplos de Uso

### 1. Registrar e Autenticar

```bash
# Registrar novo usuário
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "name": "João Silva",
    "email": "joao@example.com",
    "password": "Senha@123"
  }'

# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao@example.com",
    "password": "Senha@123"
  }'

# Salvar token e userId retornados
export TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
export USER_ID="3fa85f64-5717-4562-b3fc-2c963f66afa6"
```

### 2. Criar e Gerenciar Conta

```bash
# Criar conta
curl -X POST http://localhost:5000/api/accounts \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "accountId": "ACC-001",
    "customerId": "'$USER_ID'",
    "creditLimit": 50000,
    "currency": "BRL"
  }'

# Consultar conta
curl -X GET http://localhost:5000/api/accounts/ACC-001 \
  -H "Authorization: Bearer $TOKEN"
```

### 3. Operações Financeiras

#### Crédito
```bash
curl -X POST http://localhost:5000/api/accounts/operations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "credit",
    "accountId": "ACC-001",
    "amount": 100000,
    "currency": "BRL",
    "referenceId": "TXN-001",
    "metadata": {"description": "Depósito inicial"}
  }'
```

#### Débito
```bash
curl -X POST http://localhost:5000/api/accounts/operations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "debit",
    "accountId": "ACC-001",
    "amount": 20000,
    "currency": "BRL",
    "referenceId": "TXN-002"
  }'
```

#### Reserva e Captura
```bash
# Reservar valor
curl -X POST http://localhost:5000/api/accounts/operations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "reserve",
    "accountId": "ACC-001",
    "amount": 30000,
    "currency": "BRL",
    "referenceId": "TXN-RES-001"
  }'

# Capturar reserva
curl -X POST http://localhost:5000/api/accounts/operations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "capture",
    "accountId": "ACC-001",
    "amount": 30000,
    "currency": "BRL",
    "referenceId": "TXN-CAP-001"
  }'
```

#### Transferência
```bash
curl -X POST http://localhost:5000/api/accounts/operations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "operation": "transfer",
    "accountId": "ACC-001",
    "targetAccountId": "ACC-002",
    "amount": 50000,
    "currency": "BRL",
    "referenceId": "TXN-TRANSFER-001"
  }'
```

#### Operações em Lote
```bash
curl -X POST http://localhost:5000/api/accounts/operations/batch \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '[
    {
      "operation": "credit",
      "accountId": "ACC-001",
      "amount": 100000,
      "currency": "BRL",
      "referenceId": "BATCH-1"
    },
    {
      "operation": "debit",
      "accountId": "ACC-001",
      "amount": 20000,
      "currency": "BRL",
      "referenceId": "BATCH-2"
    }
  ]'
```

## Operações Suportadas

| Operação | Descrição | Efeito |
|----------|-----------|--------|
| `credit` | Adiciona valor ao saldo | Balance += amount |
| `debit` | Remove valor do saldo | Balance -= amount |
| `reserve` | Reserva valor para uso futuro | ReservedBalance += amount |
| `capture` | Confirma e efetiva reserva | Balance -= amount, ReservedBalance -= amount |
| `reversal` | Estorna operação anterior | Balance += amount |
| `transfer` | Transfere entre contas | OriginBalance -= amount, TargetBalance += amount |

### Formato Monetário

Valores são expressos em centavos (inteiros):
- 100000 = R$ 1.000,00
- 50000 = R$ 500,00
- 1250 = R$ 12,50

### Idempotência

Todas as operações financeiras são idempotentes via `referenceId`. Múltiplas chamadas com o mesmo `referenceId` retornam o mesmo resultado da primeira execução.

## Configuração Avançada

### Variáveis de Ambiente

```bash
# Banco de dados
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=pagueveloz;Username=pagueveloz;Password=senha"

# JWT
Jwt__SecretKey="chave-secreta-minimo-32-caracteres"
Jwt__Issuer="PagueVeloz"
Jwt__Audience="PagueVelozApi"
Jwt__ExpirationInHours="24"

# Logging
Serilog__MinimumLevel="Information"

# Environment
ASPNETCORE_ENVIRONMENT="Production"
ASPNETCORE_URLS="http://+:8080"
```

### Logs

Os logs são salvos em:
- Console (stdout) - formato estruturado
- Arquivo: `logs/pague-veloz-YYYYMMDD.txt`

Exemplo de log:
```
[2024-01-16 10:30:15 INF] Processando operação credit para conta ACC-001
[2024-01-16 10:30:15 INF] Operação processada com sucesso. TransactionId: abc-123
```

### Health Check

Verificar saúde da aplicação:
```bash
curl http://localhost:5000/health
```

Resposta esperada:
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0123456"
}
```

## Tratamento de Erros

A API retorna erros estruturados:

```json
{
  "error": {
    "message": "Saldo insuficiente",
    "type": "InsufficientBalanceException",
    "detail": "Saldo disponível: R$ 100,00. Solicitado: R$ 500,00",
    "timestamp": "2024-01-16T10:30:00Z",
    "traceId": "0HN1234567890"
  }
}
```


## Performance e Escalabilidade

### Otimizações Implementadas

- **Eager/Lazy Loading**: Otimizado por caso de uso
- **Connection Pooling**: Configurado no EF Core
- **Transações otimistas**: Para operações concorrentes
- **Índices de banco**: Configurados para queries frequentes
- **Logging assíncrono**: Serilog com buffers

## Segurança

### Implementações

- JWT com expiração configurável
- Senhas hasheadas com BCrypt (salt automático)
- HTTPS enforced em produção
- Validação de entrada com FluentValidation
- SQL parametrizado (proteção contra SQL injection)
- CORS configurável

**Desenvolvido com .NET 9 e boas práticas de Clean Architecture**