# MeuFinanceiro

Aplicação de finanças pessoais com API .NET e aplicativo mobile em React Native com Expo.

## Pré-requisitos

- .NET SDK 10
- PostgreSQL acessível localmente
- Node.js 22.13 ou superior, para o aplicativo mobile

## Configuração da conexão

A connection string fica em `src/MeuFinanceiro.API/appsettings.Development.json`, sem senha:

```text
Host=localhost;Port=5432;Database=meufinanceiro;Username=postgres
```

A senha não entra no código-fonte.

No desenvolvimento, grave a senha nos user secrets do projeto da API:

```powershell
dotnet user-secrets set "Database:Password" "sua-senha" --project src/MeuFinanceiro.API
```

Em outros ambientes, defina uma destas variáveis:

- `ConnectionStrings__DefaultConnection` com a connection string completa
- `Database__Password`, quando a connection string já estiver configurada sem senha

`Database:SeedDemoData` só é ligado em Development. Localmente, as migrations não rodam sozinhas na subida da API. No Render, `Database__ApplyMigrationsOnStartup=true` aplica as migrations a cada deploy.

## Migrations

Na raiz da solution:

```powershell
dotnet tool restore
dotnet ef migrations add NomeDaMigration --project src/MeuFinanceiro.Infrastructure --startup-project src/MeuFinanceiro.API --output-dir Persistence/Migrations
dotnet ef database update --project src/MeuFinanceiro.Infrastructure --startup-project src/MeuFinanceiro.API
```

`database update` cria o banco `meufinanceiro` se ele ainda não existir e aplica as migrations pendentes.

## Executar a API

```powershell
dotnet run --project src/MeuFinanceiro.API --launch-profile http
```

- API: `http://localhost:5080`
- Swagger: `http://localhost:5080/swagger`
- HTTPS, quando usar o perfil `https`: `https://localhost:7080/swagger`

No Development, a inicialização garante um usuário de demonstração, se o banco já estiver migrado:

- E-mail: `demo@meufinanceiro.local`
- Senha: `Demo#2026!`

O banco é compartilhado. Cada conta cadastrada é um cliente isolado: contas, categorias e movimentações ficam vinculadas ao usuário autenticado. Os endpoints financeiros exigem o token JWT retornado por `POST /api/auth/register` ou `POST /api/auth/login`. Datas sem fuso são gravadas como UTC. Enums trafegam como texto, por exemplo `Wallet`, `Income` e `Completed`.

## Aplicativo mobile

O app fica em `mobile`. A primeira tela é o login, com opção de cadastro. A API precisa estar no ar antes do app.

```powershell
nvm use 22.22.0
cd mobile
npm run web
```

- Web: `http://localhost:8081`
- No emulador Android, crie `mobile/.env` com `EXPO_PUBLIC_API_URL=http://10.0.2.2:5080`
- No celular físico, use o IP da máquina na mesma rede

O endereço padrão da API é `http://localhost:5080`. O modelo está em `mobile/.env.example`.

## Publicar no Render

O repositório já inclui `Dockerfile` e `render.yaml` (Blueprint).

1. Envie o código para o Git (sem `.env`, sem senhas).
2. No [Render](https://render.com), **New → Blueprint** e aponte para o repositório (ou crie manualmente um **Web Service** com runtime **Docker** e um **PostgreSQL**).
3. Antes do primeiro deploy, defina no serviço web a variável secreta **`Auth__SigningKey`** com pelo menos **32 caracteres** aleatórios (`sync: false` no blueprint).
4. Após o deploy, teste `https://SUA-API.onrender.com/api/health` (status saudável e banco conectado).
5. No mobile, copie `mobile/.env.example` para `mobile/.env` e use `EXPO_PUBLIC_API_URL=https://SUA-API.onrender.com`. Reinicie o Metro e recarregue o Expo Go.

Variáveis importantes no Render:

| Variável | Uso |
|----------|-----|
| `ConnectionStrings__DefaultConnection` ou `DATABASE_URL` | Postgres (o blueprint liga ao banco criado) |
| `Auth__SigningKey` | Assinatura do JWT (obrigatória, mín. 32 caracteres) |
| `Database__ApplyMigrationsOnStartup` | `true` no blueprint para criar/atualizar tabelas |
| `ASPNETCORE_URLS` | `http://0.0.0.0:$PORT` (porta dinâmica do Render) |
| `Cors__AllowedOrigins__0` | Para testar o **Expo Web** (`npm run web`) contra a API na nuvem: `http://localhost:8081` (e `127.0.0.1:8081` se necessário) |

O aplicativo mobile não é publicado no Render; apenas a API e o banco ficam lá. O **Expo Go** no celular não usa CORS; o erro de CORS só aparece no navegador (`localhost:8081`).

## Testes

Os testes de integração usam o banco `meufinanceiro_tests`. Eles nunca apontam para `meufinanceiro`.

```powershell
$env:MEUFINANCEIRO_TEST_PASSWORD = "sua-senha"
dotnet test
```

Se o user secret `Database:Password` já estiver configurado, a variável de ambiente é opcional. O host, a porta e o usuário padrão são `localhost`, `5432` e `postgres`.

## Estrutura

```text
MeuFinanceiro.sln
src/
  MeuFinanceiro.API/              HTTP, Swagger, CORS e tratamento de erros
  MeuFinanceiro.Application/      Casos de uso, DTOs e validações
  MeuFinanceiro.Domain/           Entidades, enums e regras
  MeuFinanceiro.Infrastructure/   EF Core, PostgreSQL e migrations
tests/
  MeuFinanceiro.UnitTests/
  MeuFinanceiro.IntegrationTests/
mobile/                       React Native, Expo e TypeScript
```

As pastas `Features/Users` e `Features/Dashboard` reservam os próximos casos de uso. O usuário já é persistido porque contas, categorias e movimentações dependem dele.
