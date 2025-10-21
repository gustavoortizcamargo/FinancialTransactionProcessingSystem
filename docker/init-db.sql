-- Script de inicialização do banco de dados PostgreSQL
-- Este script é executado automaticamente quando o container é criado pela primeira vez

-- Criar extensões úteis
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Garantir que o banco de dados existe
SELECT 'Database initialized' AS status;
