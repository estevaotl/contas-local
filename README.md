# Contas Local

Aplicação local para acompanhar faturas de cartão e compras parceladas. A interface web consulta uma API ASP.NET Core. A API e um worker em segundo plano sincronizam dados da Pluggy e os armazenam em um SQL Server executado pelo Docker Compose. O projeto também inclui o CloudBeaver para acessar o SQL Server pelo navegador.

O frontend da aplicação foi pensado para uso individual no computador local e não tem autenticação de usuários. O CloudBeaver tem login próprio e fica acessível apenas no computador local.

## O que a aplicação oferece

- Faturas e lançamentos de cartão organizados por mês e instituição.
- Categorias automáticas com ajustes persistentes por estabelecimento.
- Acompanhamento de compras parceladas, com parcelas confirmadas e saldo estimado.
- Sincronização solicitada pela interface e processada em segundo plano.
- Relatórios mensais de lançamentos em PDF, XLS, XLSX e CSV, gerados por fila.
- Armazenamento no SQL Server local, com migrations aplicadas pela API na inicialização.

Quando a Pluggy fornece os dados de uma fatura, o valor é apresentado como oficial. Se a instituição disponibiliza apenas os lançamentos, o total é estimado a partir deles. O agrupamento de compras parceladas usa dados como cartão, descrição, data e número de parcelas. Compras semelhantes podem ser agrupadas e precisam de conferência.

## Arquitetura

```text
frontend/                         React, TypeScript, Vite e TanStack Query
        │ /api e /health
        ▼
backend/src/ContasLocal.Api/      ASP.NET Core, API REST versionada
        │
        ├── SQL Server / EF Core / migrations
        │
        └── backend/src/ContasLocal.Worker/
            fila de sincronização e integração de leitura com a Pluggy

backend/src/ContasLocal.Domain/       Entidades e categorização
backend/src/ContasLocal.Application/  Casos de uso, DTOs e interfaces
backend/src/ContasLocal.Infrastructure/SQL Server e integração Pluggy
backend/tests/ContasLocal.Tests/      Testes automatizados
```

## Requisitos

- Docker Engine com Docker Compose.
- Para executar os testes e builds fora do Docker, .NET SDK 10, Node.js 24 e npm.
- Credenciais de API da Pluggy e conexões ativas somente se quiser sincronizar dados bancários.

## Iniciar com Docker Compose

Na pasta raiz do projeto, copie o arquivo de exemplo:

```bash
cp .env.example .env
```

Edite o `.env` e configure os valores exigidos pelo SQL Server. Leia e aceite os termos de licença do SQL Server Developer antes de definir o aceite como `Y`.

```dotenv
MSSQL_ACCEPT_EULA=Y
MSSQL_SA_PASSWORD=EscolhaUmaSenhaForte_123!
CLOUDBEAVER_ADMIN_PASSWORD=EscolhaOutraSenhaForte
```

As credenciais da Pluggy podem ficar vazias enquanto você não for sincronizar dados. Depois, inicie os serviços:

```bash
docker compose up --build -d
```

Abra [http://127.0.0.1:8081](http://127.0.0.1:8081). O Compose publica a interface e a API somente no próprio computador. A API fica em `http://127.0.0.1:5080`.

Para acessar e administrar o banco pelo navegador, abra [http://127.0.0.1:8978](http://127.0.0.1:8978). Entre com o usuário `contas-admin` e a senha definida em `CLOUDBEAVER_ADMIN_PASSWORD` no `.env`. Depois, crie uma conexão SQL Server com host `finance-sql`, porta `1433`, banco `ContasLocal` e o usuário/senha do SQL Server configurados no `.env`. O endereço fica vinculado a `127.0.0.1`, portanto não é publicado para outros computadores da rede.

Para conferir os serviços e acompanhar os logs:

```bash
docker compose ps
docker compose logs -f api worker
```

## Executar a demonstração

Para abrir o projeto sem conectar uma conta bancária, use dados fictícios. Pare antes a execução padrão, se estiver ativa, porque a demonstração usa as mesmas portas locais. O projeto Compose `contas-local-demo` cria volumes próprios e não compartilha o banco da execução pessoal.

```bash
docker compose -p contas-local-demo -f docker-compose.yml -f docker-compose.demo.yml up --build -d
```

Abra [http://127.0.0.1:8081](http://127.0.0.1:8081). A demonstração inclui três meses de faturas, dois cartões e uma compra parcelada. O modo fica identificado na interface e as credenciais da Pluggy são desativadas nessa execução.

Para parar a demonstração sem apagar os dados:

```bash
docker compose -p contas-local-demo -f docker-compose.yml -f docker-compose.demo.yml down
```

Para remover também o banco de demonstração e os ajustes de categoria feitos nele, acrescente `-v` ao comando `down`.

Para parar os serviços sem apagar os dados:

```bash
docker compose down
```

O banco fica no volume Docker `contas-dotnet-sql-data`, que é mantido por esse comando. `docker compose down -v` também remove o volume e apaga os dados locais.

## Configurar a Pluggy

A aplicação usa credenciais da API Pluggy. Não informe senhas bancárias neste arquivo. Adicione ao `.env` as credenciais e uma lista de conexões já existentes na Pluggy:

```dotenv
PLUGGY_CLIENT_ID=seu-client-id
PLUGGY_CLIENT_SECRET=seu-client-secret
PLUGGY_ITEMS_JSON='[{"bank":"Banco Exemplo","itemId":"id-da-conexao"}]'
PLUGGY_MAX_CONNECTIONS=5
```

Em cada entrada, `bank` é o nome usado para identificar a instituição na interface e `itemId` é o identificador da conexão Pluggy. A aplicação não cria a conexão nem implementa o fluxo do Pluggy Passport. Configure uma conexão por meio dos recursos da Pluggy e informe aqui o respectivo `itemId`.

O limite padrão é cinco conexões. Ajuste `PLUGGY_MAX_CONNECTIONS` somente de acordo com o limite disponível na sua conta Pluggy. Mantenha o `.env` privado e não o adicione ao Git.

Ao solicitar uma sincronização, o backend consulta contas, faturas e lançamentos pela API Pluggy. Não há escrita bancária nem envio de pagamentos. Os dados recebidos são persistidos no SQL Server local.

## API

| Método | Rota | Descrição |
| --- | --- | --- |
| `GET` | `/api/v1/invoices?month=YYYY-MM` | Faturas e lançamentos do mês. Aceita também o filtro opcional `accountId`. |
| `GET` | `/api/v1/institutions` | Instituições e contas armazenadas localmente. |
| `PATCH` | `/api/v1/transactions/{id}/category` | Define uma categoria para o estabelecimento. Envie `{"category":"Mercado"}`; `null` remove a regra personalizada. |
| `GET` | `/api/v1/installment-purchases` | Compras parceladas e estimativas de saldo. |
| `POST` | `/api/v1/reports` | Agenda um relatório mensal. Envie `{"month":"YYYY-MM","format":"pdf|xls|xlsx|csv"}`. |
| `GET` | `/api/v1/reports/{id}` | Consulta o estado da geração de um relatório. |
| `GET` | `/api/v1/reports/{id}/download` | Baixa o arquivo quando a geração terminar. |
| `GET` | `/api/v1/integrations/pluggy/status` | Estado da configuração Pluggy, sem retornar as credenciais. |
| `POST` | `/api/v1/sync-jobs` | Agenda uma sincronização. Envie um cabeçalho `Idempotency-Key` único. |
| `GET` | `/api/v1/sync-jobs/{id}` | Consulta o estado de uma sincronização agendada. |
| `GET` | `/health/live` | Verifica se a API está ativa. |
| `GET` | `/health/ready` | Verifica se a API consegue acessar o banco. |

A documentação OpenAPI é disponibilizada em `/openapi/v1.json` quando a API está no ambiente `Development`. O Compose usa `Production`, então esse endpoint não é exposto na execução padrão com Docker.

## Testes e builds

Com .NET SDK 10 instalado:

```bash
dotnet test backend/ContasLocal.slnx
dotnet build backend/ContasLocal.slnx -c Release
```

Com Node.js 24 e npm:

```bash
cd frontend
npm ci
npm run lint
npm run build
```

`npm run lint` executa o Oxlint no TypeScript e o Stylelint nos arquivos CSS. Para formatar os CSS, use `npm run format:css`; `npm run format:css:check` verifica o padrão do Prettier sem alterar os arquivos.

Os testes E2E usam Playwright e Chromium contra uma instância isolada com dados de demonstração. Para rodar localmente, inicie a stack com portas próprias e credenciais descartáveis:

```bash
export MSSQL_ACCEPT_EULA=Y
export MSSQL_SA_PASSWORD='ContasE2e2026Local'
export CLOUDBEAVER_ADMIN_PASSWORD='ContasE2e2026Local'
export API_PORT=15080
export FRONTEND_PORT=18081
docker compose -p contas-local-e2e -f docker-compose.yml -f docker-compose.demo.yml up --build --wait -d api worker frontend

cd frontend
npx playwright install chromium
npm run test:e2e
```

O CI inicia e remove essa instância automaticamente. Para removê-la depois de executar localmente, volte à raiz e use `docker compose -p contas-local-e2e -f docker-compose.yml -f docker-compose.demo.yml down --volumes`.

O workflow [`ci.yml`](.github/workflows/ci.yml) executa esses checks em cada push e pull request.

## Segurança e limites

O Compose liga as portas da interface e da API somente a `127.0.0.1`. A API não tem autenticação. Não altere essa exposição para disponibilizá-la na rede ou na internet sem antes implementar autenticação e controles de segurança apropriados.

As credenciais da Pluggy e do SQL Server devem ficar apenas no `.env` local. O arquivo `.env.example` contém nomes de variáveis e valores de exemplo, sem credenciais funcionais.
