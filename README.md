# Controle Financeiro

Aplicação web para gerenciamento de receitas, despesas e categorias.

Projeto desenvolvido como parte do meu portfólio, para aplicar na prática conhecimentos de desenvolvimento back-end e front-end, APIs REST, autenticação, banco de dados, integração entre aplicações, containers e deploy contínuo.

> **Front-end:** [Controle_Financeiro-Frontend](https://github.com/JeiSiqueira/Controle_Financeiro-Frontend) (React + TypeScript + Vite)

## Acesse online

| Endereço | O que é |
|---|---|
| https://controlefinanceiro.jeimilimendes.com.br | Aplicação (front-end React) |
| https://api-controlefinanceiro.jeimilimendes.com.br/api | API (.NET 10) |
| https://api-controlefinanceiro.jeimilimendes.com.br/api/health | Health check |

<!-- Adicione aqui capturas de tela do dashboard e dos relatórios:
![Dashboard](docs/dashboard.png)
-->

## Sobre o projeto

O Controle Financeiro permite que usuários gerenciem suas movimentações financeiras: cadastrar receitas e despesas, organizar transações por categorias, acompanhar um resumo no dashboard e gerar relatórios por período com exportação para Excel.

A aplicação possui autenticação com JWT, recuperação de senha por e-mail e integração entre uma API em C#/.NET e um front-end em React + TypeScript. Cada usuário enxerga apenas as próprias transações.

Está em produção em uma VPS, rodando em containers Docker atrás de um proxy reverso com HTTPS automático, com deploy automatizado pelo GitHub Actions e backup diário do banco de dados.

## Funcionalidades

**Autenticação**
- Cadastro de usuário (e-mail único)
- Login com geração de token JWT (validade de 2 horas)
- Senhas armazenadas como hash (BCrypt)
- Proteção das rotas autenticadas
- Endpoint `me` com os dados do usuário logado

**Recuperação de senha**
- "Esqueci minha senha": envio de um link de redefinição por e-mail
- Token aleatório de 32 bytes, de **uso único** e válido por **30 minutos**
- Apenas o **hash SHA-256** do token é gravado no banco, nunca o link
- Pedir um novo link invalida os anteriores; redefinir a senha invalida todos os links pendentes
- Resposta sempre igual, exista o e-mail ou não (não revela quais e-mails estão cadastrados)
- Envio em **segundo plano** (fila em memória + `BackgroundService`): o tempo de resposta não denuncia o e-mail e uma falha no SMTP não derruba a requisição
- Limites de uso: 5 pedidos de link e 10 trocas de senha a cada 15 minutos por IP (HTTP 429); no máximo 1 e-mail a cada 2 minutos por usuário
- E-mail em HTML e texto puro, enviado via SMTP com MailKit (Brevo em produção, Mailpit no ambiente local)
- Senha nova com no mínimo 6 caracteres

**Transações**
- Cadastro de receitas e despesas
- Listagem, consulta por id, edição e exclusão
- Associação a categorias
- Isolamento por usuário: cada um acessa apenas os próprios lançamentos

**Categorias**
- Cadastro, listagem, edição e exclusão
- Prevenção de categorias duplicadas (índice único no nome)
- Criação de categoria durante o cadastro de uma transação

**Relatórios**
- Geração por período (data inicial e final), com validação do intervalo
- Total de receitas, total de despesas e saldo
- Resumo mensal com resultado e situação financeira (lucro, déficit ou equilíbrio)
- Detalhamento das transações do período
- Exportação para Excel (`.xlsx`) com a biblioteca ClosedXML
- Nomes dos meses em português (cultura `pt-BR` também no container)

**Outros**
- Tratamento global de exceções via middleware (400 para regras de negócio, 403 para acesso negado, 500 para erros inesperados)
- Respostas padronizadas (`success`, `message`, `data`)
- Health check em `/api/health`
- CORS configurável por ambiente
- Documentação interativa com Swagger (apenas em desenvolvimento)
- Migrations aplicadas automaticamente ao iniciar (configurável)

## Tecnologias

### Back-end

- C#
- .NET 10 / ASP.NET Core Web API
- Entity Framework Core (com Migrations) + Pomelo MySQL
- MySQL 8.4
- JWT (JSON Web Token)
- BCrypt
- MailKit / MimeKit (envio de e-mail via SMTP)
- Rate Limiting nativo do ASP.NET Core
- ClosedXML
- Swagger / OpenAPI
- Repository Pattern e DTOs

### Front-end

- React
- TypeScript
- Vite
- Axios
- React Router
- CSS

### Infraestrutura e DevOps

- Docker (imagem multi-stage, usuário não-root) e Docker Compose
- GitHub Actions (build, publicação da imagem e deploy automático)
- GitHub Container Registry (GHCR)
- VPS Linux (Hostinger)
- Caddy (proxy reverso com HTTPS automático via Let's Encrypt)
- Nginx (servindo o front-end)
- Brevo (SMTP transacional, com domínio autenticado por DKIM/DMARC)
- Mailpit (caixa de e-mail falsa para desenvolvimento)
- Cron + `mysqldump` (backup diário)

### Ferramentas

- Visual Studio e VS Code
- Git e GitHub
- Swagger

## Arquitetura

O back-end foi organizado em camadas, separando as responsabilidades da aplicação:

```text
Controle_Financeiro.API              # Controllers, Middleware e serviços da API
├── Controllers                      # Auth, Transacoes, categorias, Relatorios, Health
├── Middleware                       # Tratamento global de exceções
└── Services                         # JWT, usuário atual, Excel e e-mail (fila + envio SMTP)

Controle_Financeiro.Application      # Regras de negócio
├── Dtos
├── Interfaces
├── Services
└── Exceptions

Controle_Financeiro.Domain           # Entidades do domínio
└── Entities                         # Usuario, Transacao, Categoria, TokenRedefinicaoSenha

Controle_Financeiro.Infrastructure   # Acesso a dados
├── Data
├── Repositories
└── Migrations

Controle_Financeiro.Shared           # Respostas padronizadas
└── Responses
```

Essa organização permite separar API, regras de aplicação, domínio e acesso aos dados.

### Produção

```text
                 Internet (80/443)
                        │
         ┌──────────────▼──────────────┐
         │  Caddy (HTTPS automático)   │
         └──────┬───────────────┬──────┘
                │  rede "edge"  │
       ┌────────▼─────┐  ┌──────▼───────┐
       │ web (Nginx)  │  │  api (.NET)  │
       └──────────────┘  └──────┬───────┘
                                │ rede "internal" (sem internet)
                         ┌──────▼───────┐
                         │  MySQL 8.4   │  volume persistente
                         └──────────────┘
```

- Nenhuma porta do projeto é publicada: só o Caddy atende 80/443.
- O MySQL fica em uma rede interna, inacessível de fora.
- API e Nginx rodam sem root, com filesystem somente leitura, sem capabilities do Linux e com limites de CPU/memória.

## Endpoints

### Autenticação

| Método | Rota | Descrição | Autenticado |
|--------|------|-----------|:-----------:|
| POST | `/api/Auth/register` | Cadastra um usuário | |
| POST | `/api/Auth/login` | Autentica e devolve o token JWT | |
| POST | `/api/Auth/esqueci-senha` | Envia o link de redefinição de senha por e-mail | |
| POST | `/api/Auth/redefinir-senha` | Define a nova senha a partir do token do link | |
| GET | `/api/Auth/me` | Retorna os dados do usuário autenticado | ✔ |

### Transações

| Método | Rota | Descrição | Autenticado |
|--------|------|-----------|:-----------:|
| GET | `/api/Transacoes` | Lista as transações do usuário | ✔ |
| GET | `/api/Transacoes/{id}` | Busca uma transação por id | ✔ |
| POST | `/api/Transacoes` | Cadastra uma transação | ✔ |
| PUT | `/api/Transacoes/{id}` | Atualiza uma transação | ✔ |
| DELETE | `/api/Transacoes/{id}` | Remove uma transação | ✔ |

### Categorias

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/categorias` | Lista as categorias |
| GET | `/api/categorias/{id}` | Busca uma categoria por id |
| POST | `/api/categorias` | Cadastra uma categoria |
| PUT | `/api/categorias/{id}` | Atualiza uma categoria |
| DELETE | `/api/categorias/{id}` | Remove uma categoria |

### Relatórios

| Método | Rota | Descrição | Autenticado |
|--------|------|-----------|:-----------:|
| GET | `/api/Relatorios?dataInicial=...&dataFinal=...` | Gera o relatório do período | ✔ |
| GET | `/api/Relatorios/exportar?dataInicial=...&dataFinal=...` | Exporta o relatório em `.xlsx` | ✔ |

### Health

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/health` | Verifica se a API está no ar (usado pelo healthcheck do Docker) |

## Banco de dados

O projeto utiliza **MySQL 8.4** e **Entity Framework Core** como ORM. As alterações da estrutura do banco são gerenciadas com EF Core Migrations.

| Tabela | Descrição |
|---|---|
| `Usuarios` | Nome, e-mail, hash da senha e data de cadastro |
| `Transacoes` | Descrição, valor, data, tipo (receita/despesa), categoria e usuário |
| `Categorias` | Nome (único) |
| `TokensRedefinicaoSenha` | Hash do token, criação, expiração e uso (relacionado ao usuário) |

Histórico de migrations:

| Migration | Alteração |
|---|---|
| `InitialCreate` | Estrutura inicial |
| `AddCategoriaRelacionamento` | Relacionamento transação → categoria |
| `AddRelacionamentoUsuario` | Relacionamento transação → usuário |
| `TornarUsuarioOpcional` | Usuário opcional na transação |
| `AdicionarUniqueCategoria` | Índice único no nome da categoria |
| `AdicionarTokensRedefinicaoSenha` | Tabela de tokens da recuperação de senha |

## Configuração

Nenhum segredo fica no repositório. A API lê a configuração do `appsettings.json`, do `user-secrets` (desenvolvimento) ou de variáveis de ambiente (Docker/produção, com `__` como separador de seção):

| Variável | Descrição |
|---|---|
| `ConnectionStrings__DefaultConnection` | Conexão com o MySQL |
| `Jwt__Key` | Chave de assinatura do JWT (mínimo 32 caracteres; obrigatória) |
| `Jwt__Issuer` / `Jwt__Audience` | Já definidos no `appsettings.json` |
| `Database__ServerVersion` | Versão do MySQL (ex.: `8.4.0-mysql`). Vazia = detecta conectando no banco |
| `Database__ApplyMigrationsOnStartup` | `true` aplica as migrations pendentes ao iniciar |
| `Cors__Origins` | Origens permitidas, separadas por vírgula. Vazio = qualquer origem |
| `Email__SmtpHost` / `Email__SmtpPort` | Servidor SMTP (465 = SSL, 587 = STARTTLS, 1025 = Mailpit). Vazio = e-mail não é enviado (em desenvolvimento o link aparece no log) |
| `Email__SmtpUser` / `Email__SmtpPassword` | Credenciais do SMTP |
| `Email__Remetente` / `Email__RemetenteNome` | Remetente (padrão: `SmtpUser` / "Controle Financeiro") |
| `Email__FrontendUrl` | Endereço do front-end, usado no link do e-mail |
| `ASPNETCORE_ENVIRONMENT` | `Development` habilita o Swagger |

## Como executar

### Opção 1: com Docker (recomendado)

Pré-requisito: [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/JeiSiqueira/Controle_Financeiro.git
cd Controle_Financeiro
docker compose up -d --build
```

O compose sobe o MySQL, aplica as migrations, inicia a API e um Mailpit para capturar os e-mails:

| Serviço | Endereço |
|---|---|
| Swagger | http://localhost:5015/swagger |
| Health check | http://localhost:5015/api/health |
| MySQL | `localhost:3307` (usuário `app` / senha `app`, banco `controle_financeiro`) |
| Mailpit | http://localhost:8025 (e-mails de "Esqueci minha senha"; nada sai para a internet) |

```bash
docker compose logs -f api          # logs da API
docker compose up -d --build api    # rebuild só da API
docker compose down                 # para tudo (mantém os dados)
docker compose down -v              # para tudo e apaga o banco local
```

Se as portas 5015 ou 3307 estiverem em uso: `API_HOST_PORT=8081 MYSQL_HOST_PORT=3308 docker compose up -d`.

### Opção 2: com o .NET instalado

Pré-requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download), MySQL e Git.

**1. Configure a conexão e a chave JWT** na pasta `Controle_Financeiro.API`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=controle_financeiro;User=root;Password=sua_senha;"
dotnet user-secrets set "Jwt:Key" "uma-chave-secreta-longa-de-pelo-menos-32-caracteres"
```

A aplicação não sobe sem a `Jwt:Key`. Sem SMTP configurado, o link de redefinição de senha é exibido no log.

**2. Execute as migrations**

```bash
dotnet ef database update --project Controle_Financeiro.Infrastructure --startup-project Controle_Financeiro.API
```

**3. Execute a API**

```bash
dotnet run --project Controle_Financeiro.API
```

### Documentação da API

Em desenvolvimento, acesse o Swagger em `/swagger` (a porta aparece na saída do `dotnet run`, ou `5015` no Docker).

Para testar os endpoints protegidos, faça login, copie o token retornado e informe-o no botão **Authorize** do Swagger.

### Nova migration

```bash
dotnet ef migrations add NomeDaMigration --project Controle_Financeiro.Infrastructure --startup-project Controle_Financeiro.API
```

Em produção ela é aplicada automaticamente no próximo deploy.

## Deploy e CI/CD

O deploy é feito pelo workflow [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml):

- **Pull request na `main`**: compila a imagem para validar o build.
- **Push na `main`**:
  1. gera a imagem de produção e publica no GHCR (tags `latest` e SHA do commit);
  2. copia o compose de produção e o script de backup para a VPS;
  3. grava as credenciais a partir dos GitHub Secrets (arquivos `.env.*` com permissão 600);
  4. faz um **backup do banco antes** de trocar o container (as migrations rodam ao iniciar);
  5. atualiza apenas o container da API e aguarda o healthcheck ficar `healthy`.
- **Rollback**: Actions → Deploy API → Run workflow, informando o SHA de um commit anterior (pula o build e só troca a imagem).

O front-end tem seu próprio workflow no repositório dele e o HTTPS é feito pelo Caddy, compartilhado com os outros projetos da VPS.

O passo a passo completo (DNS, secrets, SMTP da Brevo, comandos na VPS e solução de problemas) está no [DEPLOY.md](DEPLOY.md).

## Backup

- Script [`deploy/backup.sh`](deploy/backup.sh), instalado e agendado automaticamente pelo workflow de deploy.
- Roda **todo dia às 03:15** pelo cron e também **antes de cada deploy** da API.
- Gera dumps compactados (`.sql.gz`) com `mysqldump --single-transaction`, valida a integridade do gzip e se o dump chegou ao fim; arquivos incompletos são descartados.
- Retenção de **14 dias** (configurável por `KEEP_DAYS`).
- Restauração documentada no [DEPLOY.md](DEPLOY.md#5-backup-e-restauração-do-mysql).

## Segurança

- Senhas com BCrypt e tokens de redefinição armazenados apenas como hash SHA-256
- Rate limiting nas rotas de recuperação de senha, com IP real lido do `X-Forwarded-For` (atrás do proxy)
- Resposta da recuperação de senha que não revela se o e-mail existe
- Segredos apenas nos GitHub Secrets e em arquivos `.env.*` da VPS, nunca no Git
- CORS restrito ao domínio do front-end em produção
- Swagger desabilitado em produção
- MySQL sem porta exposta, em rede interna sem acesso à internet
- Containers sem root, somente leitura e sem capabilities
- HTTPS automático com Let's Encrypt
- Backup diário automático do banco

## Front-end

O front-end foi desenvolvido com React, TypeScript e Vite, e é servido por Nginx em container.

Repositório: [Controle_Financeiro-Frontend](https://github.com/JeiSiqueira/Controle_Financeiro-Frontend)

## Melhorias futuras

- Testes unitários da regra de cálculo dos relatórios e da recuperação de senha (xUnit)
- Filtros e paginação na listagem de transações
- Categorias por usuário
- Cópia automática dos backups para fora da VPS (ex.: rclone)
- Não expor `ex.Message` no `ExceptionMiddleware` em produção

## Desenvolvido por

**Jeimili Siqueira Mendes**
[GitHub](https://github.com/JeiSiqueira) | [LinkedIn](https://www.linkedin.com/in/jeimili-siqueira)

Projeto desenvolvido para estudo, prática e construção de portfólio profissional, com foco em APIs REST com C# e .NET, integração com banco de dados relacional, autenticação, segurança, containers e deploy contínuo.
