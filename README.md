# Contas Local · arquitetura moderna

O projeto agora usa a versão moderna como aplicação principal. A implementação anterior foi arquivada fora da pasta do projeto, e o diretório histórico do PostgreSQL foi preservado no arquivo local.

## Arquitetura

```text
frontend/             React 19 + TypeScript + Vite + TanStack Query
        │ HTTP /api/v1
        ▼
backend/src/ContasLocal.Api/              ASP.NET Core 10, contratos REST versionados
        │                                 Problem Details, OpenAPI e health checks
        ├───────────── SQL Server 2022 / EF Core 10 / migrations
        │
        └───────────── backend/src/ContasLocal.Worker/
                         fila SQL durável, retry com backoff e lease
                         integração somente leitura com Pluggy
```

- `Domain` concentra entidades e regra de categorização sem dependência de banco ou HTTP.
- `Application` contém casos de uso, DTOs e contratos de repositório.
- `Infrastructure` implementa EF Core/SQL Server, persistência idempotente e cliente Pluggy tipado.
- `Api` expõe `/api/v1`, documentação OpenAPI no ambiente de desenvolvimento, respostas de erro previsíveis e endpoints de prontidão.
- `Worker` processa solicitações fora do ciclo HTTP. A chave de idempotência evita enfileirar o mesmo pedido duas vezes.
- `tests/ContasLocal.Tests` verifica categorias, política de retry/idempotência e mapeamento do modelo SQL.

## Executar

O projeto usa o Compose principal e um volume SQL Server próprio.

1. Copie as variáveis de exemplo se ainda não houver `.env`.

   ```bash
   cp .env.example .env
   ```

2. Leia e aceite a licença de desenvolvimento do contêiner Microsoft SQL Server. Depois registre o aceite e uma senha forte no `.env` local. O compose não inicia o SQL Server enquanto esses valores estiverem vazios.

   ```dotenv
   MSSQL_ACCEPT_EULA=Y
   MSSQL_SA_PASSWORD=EscolhaUmaSenhaForte_2026!
   ```

3. Inicie a stack moderna.

   ```bash
   docker compose up --build -d
   ```

4. Abra [http://127.0.0.1:8081](http://127.0.0.1:8081). A API, disponível apenas em localhost, usa `http://127.0.0.1:5080`.

Para acompanhar os serviços:

```bash
docker compose ps
docker compose logs -f api worker
```

Para parar sem remover os dados:

```bash
docker compose down
```

O comando acima não remove o volume `contas-dotnet-sql-data`. O diretório histórico do PostgreSQL foi preservado no arquivo local `../contas-banco-archive/backend-legacy/`. Não execute `down -v` sem querer remover o banco SQL Server de desenvolvimento.

## Conexão Pluggy

A configuração usa as variáveis já presentes no `.env` local:

```dotenv
PLUGGY_CLIENT_ID=...
PLUGGY_CLIENT_SECRET=...
PLUGGY_ITEMS_JSON='[{"bank":"Nubank","itemId":"id-da-conexao"}]'
PLUGGY_MAX_CONNECTIONS=5
```

Mantenha os valores privados e nunca os versione. A aplicação não pede credenciais bancárias. O consentimento e a seleção das conexões acontecem no Pluggy Passport. Por padrão, a configuração aceita cinco `itemId`s, limite pessoal informado pelo Passport. Só aumente `PLUGGY_MAX_CONNECTIONS` se seu plano Pluggy permitir mais conexões. Assim você pode declarar as seis instituições quando sua conta e plano liberarem. A interface mostra o número de conexões configuradas e permite pedir atualização. O worker registra o estado do processamento e não escreve tokens, descrições financeiras ou mensagens remotas nos logs.

Para as instituições que você mencionou, o campo `bank` pode identificar Inter, Mercado Pago, Nubank, Banco do Brasil, InfinitePay e next. Cada `itemId` precisa corresponder a uma conexão ativa no seu Passport.

As faturas são classificadas como oficiais quando a Pluggy informa uma fatura. Quando só há lançamentos, o total é marcado como estimativa. O valor e os lançamentos exibidos dependem do que cada instituição compartilha.

## Endpoints principais

| Método | Rota | Uso |
| --- | --- | --- |
| `GET` | `/api/v1/invoices?month=2026-12` | Faturas e lançamentos do mês |
| `GET` | `/api/v1/integrations/pluggy/status` | Estado não sensível da configuração |
| `POST` | `/api/v1/sync-jobs` | Agenda sincronização com `Idempotency-Key` |
| `GET` | `/api/v1/sync-jobs/{id}` | Consulta o processamento em segundo plano |
| `GET` | `/health/live` | Verifica processo da API |
| `GET` | `/health/ready` | Verifica prontidão e conexão ao banco |

No desenvolvimento local, o OpenAPI fica disponível em `/openapi/v1.json`.

## Testes e build

Com o SDK .NET 10 instalado:

```bash
dotnet test backend/ContasLocal.slnx
dotnet build backend/ContasLocal.slnx -c Release
```

Com Node.js 24 e npm:

```bash
cd frontend
npm ci
npm run build
```

Ou execute a validação no Docker SDK:

```bash
docker run --rm -v "$PWD/backend:/src" -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test ContasLocal.slnx
docker run --rm -v "$PWD/frontend:/app" -w /app node:24-alpine sh -lc 'npm ci && npm run build'
```

## Limites da migração

A aplicação usa um banco SQL Server novo e isolado. Os dados do PostgreSQL foram preservados no arquivo local indicado acima, sem conversão automática para o novo esquema.

A autenticação de usuários, publicação pública, suporte a múltiplas pessoas, fluxos de pagamento e escrita bancária não fazem parte deste projeto local. Não exponha a API ou o SQL Server na rede sem adicionar autenticação e controles de segurança.
