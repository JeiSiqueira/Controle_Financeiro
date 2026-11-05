# Controle Financeiro

Aplicação web para gerenciamento de receitas, despesas e categorias.

Projeto desenvolvido como parte do meu portfólio, para aplicar na prática conhecimentos de desenvolvimento back-end e front-end, APIs REST, autenticação, banco de dados e integração entre aplicações.

> **Front-end:** [Controle_Financeiro-Frontend](https://github.com/JeiSiqueira/Controle_Financeiro-Frontend) (React + TypeScript + Vite)

<!-- Adicione aqui capturas de tela do dashboard e dos relatórios:
![Dashboard](docs/dashboard.png)
-->

## Sobre o projeto

O Controle Financeiro permite que usuários gerenciem suas movimentações financeiras: cadastrar receitas e despesas, organizar transações por categorias, acompanhar um resumo no dashboard e gerar relatórios por período com exportação para Excel.

A aplicação possui autenticação com JWT e integração entre uma API em C#/.NET e um front-end em React + TypeScript. Cada usuário enxerga apenas as próprias transações.

## Funcionalidades

**Autenticação**
- Cadastro de usuário
- Login com geração de token JWT
- Senhas armazenadas como hash (BCrypt)
- Proteção das rotas autenticadas

**Transações**
- Cadastro de receitas e despesas
- Listagem, consulta por id, edição e exclusão
- Associação a categorias
- Isolamento por usuário: cada um acessa apenas os próprios lançamentos

**Categorias**
- Cadastro, listagem, edição e exclusão
- Prevenção de categorias duplicadas
- Criação de categoria durante o cadastro de uma transação

**Relatórios**
- Geração por período (data inicial e final)
- Total de receitas, total de despesas e saldo
- Resumo mensal com resultado e situação financeira (lucro, déficit ou equilíbrio)
- Detalhamento das transações do período
- Exportação para Excel (`.xlsx`) com a biblioteca ClosedXML

**Outros**
- Tratamento global de exceções via middleware
- Documentação interativa com Swagger

## Tecnologias

### Back-end

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core (com Migrations)
- MySQL
- JWT (JSON Web Token)
- BCrypt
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

### Ferramentas

- Visual Studio e VS Code
- Git e GitHub
- Swagger

## Arquitetura

O back-end foi organizado em camadas, separando as responsabilidades da aplicação:

```text
Controle_Financeiro.API              # Controllers, Middleware e serviços da API
├── Controllers
├── Middleware
└── Services

Controle_Financeiro.Application      # Regras de negócio
├── Dtos
├── Interfaces
├── Services
└── Exceptions

Controle_Financeiro.Domain           # Entidades do domínio
└── Entities

Controle_Financeiro.Infrastructure   # Acesso a dados
├── Data
├── Repositories
└── Migrations

Controle_Financeiro.Shared           # Respostas padronizadas
└── Responses
```

Essa organização permite separar API, regras de aplicação, domínio e acesso aos dados.

## Endpoints

### Autenticação

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | `/api/Auth/register` | Cadastra um usuário |
| POST | `/api/Auth/login` | Autentica e devolve o token JWT |
| GET | `/api/Auth/me` | Retorna os dados do usuário autenticado |

### Transações

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/Transacoes` | Lista as transações do usuário |
| GET | `/api/Transacoes/{id}` | Busca uma transação por id |
| POST | `/api/Transacoes` | Cadastra uma transação |
| PUT | `/api/Transacoes/{id}` | Atualiza uma transação |
| DELETE | `/api/Transacoes/{id}` | Remove uma transação |

### Categorias

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/categorias` | Lista as categorias |
| GET | `/api/categorias/{id}` | Busca uma categoria por id |
| POST | `/api/categorias` | Cadastra uma categoria |
| PUT | `/api/categorias/{id}` | Atualiza uma categoria |
| DELETE | `/api/categorias/{id}` | Remove uma categoria |

### Relatórios

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/Relatorios` | Gera o relatório do período |
| GET | `/api/Relatorios/exportar` | Exporta o relatório em `.xlsx` |

Os endpoints de relatório recebem uma data inicial e uma data final para definir o período da consulta.

## Banco de dados

O projeto utiliza **MySQL** e **Entity Framework Core** como ORM. As alterações da estrutura do banco são gerenciadas com EF Core Migrations.

## Como executar

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MySQL
- Git
- Node.js (apenas para o front-end)

### 1. Clone o repositório

```bash
git clone https://github.com/JeiSiqueira/Controle_Financeiro.git
cd Controle_Financeiro
```

### 2. Configure a conexão e a chave JWT

Os dados sensíveis não ficam no repositório. Use o gerenciador de segredos do .NET, na pasta `Controle_Financeiro.API`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=controle_financeiro;User=root;Password=sua_senha;"
dotnet user-secrets set "Jwt:Key" "uma-chave-secreta-longa-de-pelo-menos-32-caracteres"
```

O `Issuer` e o `Audience` já estão no `appsettings.json`. A aplicação não sobe sem a `Jwt:Key`.

### 3. Execute as migrations

```bash
dotnet ef database update
```

### 4. Execute a API

```bash
dotnet run
```

### 5. Documentação da API

Em ambiente de desenvolvimento, acesse o Swagger em `https://localhost:{porta}/swagger`. A porta aparece na saída do `dotnet run`.

Para testar os endpoints protegidos, faça login, copie o token retornado e informe `Bearer {token}` no botão **Authorize** do Swagger.

## Front-end

O front-end foi desenvolvido com React, TypeScript e Vite.

Repositório: [Controle_Financeiro-Frontend](https://github.com/JeiSiqueira/Controle_Financeiro-Frontend)

## Melhorias futuras

- Testes unitários da regra de cálculo dos relatórios (xUnit)
- Deploy da aplicação
- Filtros e paginação na listagem de transações

## Desenvolvido por

**Jeimili Siqueira Mendes**
[GitHub](https://github.com/JeiSiqueira) | [LinkedIn](https://www.linkedin.com/in/jeimili-siqueira)

Projeto desenvolvido para estudo, prática e construção de portfólio profissional, com foco em APIs REST com C# e .NET, integração com banco de dados relacional, autenticação e geração de relatórios financeiros.
