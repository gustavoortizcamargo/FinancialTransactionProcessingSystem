# Docker Scripts - PagueVeloz

## ?? Conteúdo desta Pasta

### init-db.sql

Script de inicialização do PostgreSQL que é executado automaticamente quando o container é criado pela primeira vez.

**O que faz**:
- Cria extensões úteis (`uuid-ossp` e `pgcrypto`)
- Prepara o banco de dados para uso

**Uso**: Automático via docker-compose

---

## ?? Como os Scripts São Usados

### No docker-compose.yml (Produção)

```yaml
postgres:
  volumes:
    - postgres_data:/var/lib/postgresql/data
    - ./docker/init-db.sql:/docker-entrypoint-initdb.d/init-db.sql
```

### No docker-compose.dev.yml (Desenvolvimento)

```yaml
postgres:
  volumes:
    - postgres_dev_data:/var/lib/postgresql/data
    - ./docker/init-db.sql:/docker-entrypoint-initdb.d/init-db.sql
```

---

## ?? Funcionamento

1. **Docker sobe o PostgreSQL** pela primeira vez
2. **PostgreSQL detecta** scripts em `/docker-entrypoint-initdb.d/`
3. **Executa automaticamente** todos os `.sql` em ordem alfabética
4. **Inicializa o banco** com as extensões necessárias

**Nota**: Este script só é executado na **primeira criação** do container. Se você já tem volumes antigos, precisa removê-los primeiro:

```bash
docker-compose down -v
docker-compose up --build
```

---

## ?? Migrations vs Init Script

### init-db.sql (Esta Pasta)
- ? Cria extensões do PostgreSQL
- ? Executa uma vez na criação do container
- ? Não cria tabelas da aplicação

### Entity Framework Migrations (Aplicação)
- ? Cria tabelas (Users, Transactions, Accounts)
- ? Executa automaticamente ao iniciar a API
- ? Mantém histórico de mudanças no schema

**Ambos trabalham juntos**:
1. Docker cria o container PostgreSQL
2. `init-db.sql` cria as extensões
3. API inicia e aplica as migrations
4. Banco está pronto para uso!

---

## ?? Adicionar Novos Scripts

Para adicionar novos scripts de inicialização:

1. Crie um arquivo `.sql` nesta pasta (ex: `02-create-functions.sql`)
2. Os scripts são executados em ordem alfabética
3. Rebuild do docker: `docker-compose up --build`

**Exemplo** - `02-seed-data.sql`:
```sql
-- Inserir dados de exemplo
INSERT INTO "Users" (id, name, email, password_hash, balance, is_active, created_at)
VALUES (
  gen_random_uuid(),
  'Admin',
  'admin@pagueveloz.com',
  '$2a$11$...',
  1000000,
  true,
  NOW()
);
```

---

## ?? Testar Scripts

### Ver logs do PostgreSQL

```bash
docker logs pagueveloz-postgres
```

### Verificar extensões criadas

```bash
docker exec -it pagueveloz-postgres psql -U pagueveloz -d pagueveloz -c "\dx"
```

**Resultado esperado**:
```
                          List of extensions
    Name    | Version |   Schema   |         Description          
------------+---------+------------+------------------------------
 pgcrypto   | 1.3     | public     | cryptographic functions
 uuid-ossp  | 1.1     | public     | generate universally unique identifiers
```

---

## ?? Debug

### Script não está executando?

```bash
# 1. Verificar se o volume mount está correto
docker inspect pagueveloz-postgres | grep init-db

# 2. Verificar se o arquivo existe no container
docker exec pagueveloz-postgres ls -la /docker-entrypoint-initdb.d/

# 3. Ver logs de inicialização
docker logs pagueveloz-postgres 2>&1 | grep -A 5 -B 5 "init-db"
```

### Forçar re-execução

```bash
# Remover volume e recriar
docker-compose down -v
docker-compose up --build
```

---

## ?? Referências

- [PostgreSQL Docker Official Image](https://hub.docker.com/_/postgres)
- [Initialization Scripts](https://github.com/docker-library/docs/blob/master/postgres/README.md#initialization-scripts)
- [PostgreSQL Extensions](https://www.postgresql.org/docs/current/contrib.html)

---

**Criado em**: 2024-01-07  
**Propósito**: Documentar scripts de inicialização do PostgreSQL
