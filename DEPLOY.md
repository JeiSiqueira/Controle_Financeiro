# Deploy — Controle Financeiro

Guia para rodar a API com Docker localmente e publicar o sistema completo (API + frontend + MySQL)
na VPS da Hostinger, junto com o portfólio e o Sistema de Agendamento.

| Endereço | O que é |
|---|---|
| https://controlefinanceiro.jeimilimendes.com.br | Frontend (React) |
| https://api-controlefinanceiro.jeimilimendes.com.br/api | API (.NET 10) |
| https://api-controlefinanceiro.jeimilimendes.com.br/api/health | Health check |

---

## 1. Visão geral da produção

```text
                         Internet  (80 / 443)
                              │
            ┌─────────────────▼──────────────────┐
            │  Caddy  (~/portfolio)               │  HTTPS automático (Let's Encrypt)
            │  jeimilimendes.com.br               │  para TODOS os sites da VPS
            │  agendamento.* / api-agendamento.*  │
            │  controlefinanceiro.*               │
            │  api-controlefinanceiro.*           │
            └───────┬──────────────────┬─────────┘
                    │  rede Docker externa "edge"
   controlefinanceiro-web:8080   controlefinanceiro-api:8080
            ┌───────▼──────┐   ┌───────▼──────┐
            │  web (nginx) │   │  api (.NET)  │   ~/controlefinanceiro
            └──────────────┘   └───────┬──────┘
                                       │ rede "internal" (sem internet)
                               ┌───────▼──────┐
                               │  db MySQL 8.4│   volume db_data
                               └──────────────┘
```

- **Nenhuma porta é publicada** por este projeto: só o Caddy do portfólio usa 80/443.
- O Caddy alcança os containers pelos aliases `controlefinanceiro-web` e `controlefinanceiro-api`
  na rede `edge` (a mesma usada pelo agendamento).
- O MySQL fica numa rede interna, inacessível de fora.
- As **migrations** do EF Core são aplicadas pela própria API ao iniciar
  (`Database__ApplyMigrationsOnStartup=true`).

| Arquivo | Repositório | Função |
|---|---|---|
| `Dockerfile` | Controle_Financeiro | Imagem da API (target `final`) e bundle de migrations (target `migrations`, uso local) |
| `deploy/docker-compose.prod.yml` | Controle_Financeiro | Compose de produção: `db`, `api` e `web` |
| `.github/workflows/deploy.yml` | Controle_Financeiro | Build da imagem da API + deploy na VPS a cada push na `main` |
| `docker-compose.yml` | Controle_Financeiro | Ambiente **local** da API (MySQL + migrations + API) |
| `Dockerfile` / `docker/nginx.conf` | Controle_Financeiro-Frontend | Imagem do frontend (Nginx sem root, porta 8080) |
| `.github/workflows/deploy.yml` | Controle_Financeiro-Frontend | Build da imagem do frontend + deploy a cada push na `master` |
| `deploy/Caddyfile` | Portifolio | Blocos `controlefinanceiro.*` e `api-controlefinanceiro.*` |

### Configuração da API por variáveis de ambiente

O ASP.NET Core lê `__` como separador de seção, então nenhum segredo fica no `appsettings.json`:

| Variável | Equivale a |
|---|---|
| `ConnectionStrings__DefaultConnection` | `ConnectionStrings:DefaultConnection` |
| `Jwt__Key` | `Jwt:Key` (mínimo 32 caracteres) |
| `Jwt__Issuer` / `Jwt__Audience` | `Jwt:Issuer` / `Jwt:Audience` |
| `Database__ServerVersion` | Versão do MySQL (ex.: `8.4.0-mysql`). Se vazia, a API detecta conectando no banco. |
| `Database__ApplyMigrationsOnStartup` | `true` aplica as migrations pendentes ao iniciar |
| `Cors__Origins` | Origens permitidas, separadas por vírgula. Vazio = qualquer origem (desenvolvimento). |
| `ASPNETCORE_ENVIRONMENT` | `Development` habilita o Swagger; `Production` desabilita |
| `Email__SmtpHost` / `Email__SmtpPort` | Servidor SMTP da recuperação de senha (produção: `smtp-relay.brevo.com` / `587`). Vazio = e-mail não é enviado. |
| `Email__SmtpUser` / `Email__SmtpPassword` | Caixa de e-mail que envia (também é o remetente) |
| `Email__Remetente` / `Email__RemetenteNome` | Opcionais: outro endereço/nome de remetente (padrão: `SmtpUser` / "Controle Financeiro") |
| `Email__FrontendUrl` | Endereço do site, usado no link do e-mail |

---

## 2. Rodando localmente

Pré-requisito: Docker Desktop.

```bash
docker compose up -d --build
```

1. `mysql` sobe e aguarda ficar saudável.
2. `migrate` aplica todas as migrations e encerra com código 0.
3. `api` sobe em `Development`.

| Serviço | Endereço |
|---|---|
| Swagger | http://localhost:5015/swagger |
| Health check | http://localhost:5015/api/health |
| MySQL | `localhost:3307` — usuário `app` / senha `app`, banco `controle_financeiro` |
| Mailpit (e-mails enviados) | http://localhost:8025 — captura o e-mail de "Esqueci minha senha", nada sai para a internet |

```bash
docker compose logs -f api          # logs da API
docker compose logs migrate         # resultado das migrations
docker compose up -d --build api    # rebuild só da API após alterar código
docker compose down                 # para tudo (mantém os dados)
docker compose down -v              # para tudo e APAGA o banco local
```

Portas diferentes, se 5015 ou 3307 já estiverem em uso:

```bash
API_HOST_PORT=8081 MYSQL_HOST_PORT=3308 docker compose up -d
```

> Para subir **API + frontend** juntos, use o `docker-compose.yml` do repositório do frontend
> (veja o `DEPLOY.md` de lá).

> **Nova migration?** `dotnet ef migrations add Nome --project Controle_Financeiro.Infrastructure --startup-project Controle_Financeiro.API`.
> Em produção ela é aplicada sozinha no próximo deploy.

---

## 3. Primeiro deploy em produção (uma vez só)

A VPS já está preparada pelo portfólio (Docker instalado, usuário `deploy`, firewall 22/80/443,
Caddy rodando, rede `edge`). Falta apenas:

### 3.1 DNS (Registro.br)

| Tipo | Nome | Valor |
|---|---|---|
| A | `controlefinanceiro` | `187.53.96.201` |
| A | `api-controlefinanceiro` | `187.53.96.201` |

Confira a propagação: `nslookup controlefinanceiro.jeimilimendes.com.br 8.8.8.8`.
O Caddy só consegue emitir o certificado depois que o DNS aponta para a VPS.

### 3.2 Caddyfile do portfólio

No repositório **Portifolio**, `deploy/Caddyfile` deve conter:

```caddy
api-controlefinanceiro.{$DOMAIN} {
	encode zstd gzip
	reverse_proxy controlefinanceiro-api:8080
}

controlefinanceiro.{$DOMAIN} {
	encode zstd gzip
	reverse_proxy controlefinanceiro-web:8080
}
```

O `git push` no Portifolio copia o Caddyfile para a VPS e faz o `caddy reload` sem derrubar os outros sites.

### 3.3 Secrets no GitHub

Em **Settings → Secrets and variables → Actions** de **cada** repositório:

| Secret | Controle_Financeiro (API) | Controle_Financeiro-Frontend |
|---|:---:|:---:|
| `VPS_HOST` — `187.53.96.201` | ✔ | ✔ |
| `VPS_USER` — `deploy` | ✔ | ✔ |
| `VPS_SSH_KEY` — mesma chave privada do portfólio | ✔ | ✔ |
| `VPS_PORT`, `VPS_FINGERPRINT` (opcionais) | ✔ | ✔ |
| `MYSQL_PASSWORD` | ✔ | |
| `MYSQL_ROOT_PASSWORD` | ✔ | |
| `JWT_KEY` | ✔ | |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM` — SMTP da Brevo (seção 3.6) | ✔ | |

Gere as senhas **só com letras e números** (elas entram na connection string, onde `;` quebraria a configuração):

```bash
openssl rand -hex 24   # MYSQL_PASSWORD
openssl rand -hex 24   # MYSQL_ROOT_PASSWORD
openssl rand -hex 48   # JWT_KEY
```

Pelo GitHub CLI, sem a senha aparecer na tela:

```bash
openssl rand -hex 24 | gh secret set MYSQL_PASSWORD      -R JeiSiqueira/Controle_Financeiro
openssl rand -hex 24 | gh secret set MYSQL_ROOT_PASSWORD -R JeiSiqueira/Controle_Financeiro
openssl rand -hex 48 | gh secret set JWT_KEY             -R JeiSiqueira/Controle_Financeiro
```

> ⚠️ O MySQL grava as senhas **na primeira subida** (volume `db_data`). Trocar `MYSQL_PASSWORD`
> depois disso exige alterar a senha dentro do MySQL também (seção 6).

### 3.4 Ordem do primeiro deploy

1. **API primeiro** — `git push` na `main` do Controle_Financeiro (ou Actions → Deploy API → Run workflow).
   Cria `~/controlefinanceiro`, os arquivos `.env*`, sobe o MySQL e a API e aplica as migrations.
2. **Frontend** — `git push` na `master` do Controle_Financeiro-Frontend.
3. **Caddy** — `git push` no Portifolio com o Caddyfile atualizado.

Depois de cada push, acompanhe na aba **Actions** do repositório.

> **Imagens privadas no GHCR:** o deploy faz `docker login` com o token do próprio workflow,
> então funciona mesmo com os pacotes privados.

### 3.5 Validar

```bash
curl https://api-controlefinanceiro.jeimilimendes.com.br/api/health
# API funcionando!

curl -I https://controlefinanceiro.jeimilimendes.com.br
# HTTP/2 200
```

Abra https://controlefinanceiro.jeimilimendes.com.br, crie uma conta e faça login.

### 3.6 E-mail da recuperação de senha (Brevo)

O "Esqueci minha senha" envia um link por e-mail pelo SMTP da **Brevo**, com remetente do domínio
(ex.: `nao-responda@jeimilimendes.com.br`). É a mesma conta usada pelo Agendamento.

1. **Brevo → Remetentes e domínios:** domínio `jeimilimendes.com.br` autenticado (registros `brevo-code`,
   DKIM `brevo1/brevo2._domainkey` e DMARC no Registro.br) e o remetente cadastrado.
2. **Brevo → SMTP e API → SMTP:** anote o **login SMTP** (ex.: `xxxx@smtp-brevo.com`) e gere uma **chave SMTP**.
3. **Secrets no GitHub** (repositório da API), mesmos nomes do `minhaapi-agendamentos`:

   | Secret | Valor |
   |---|---|
   | `SMTP_HOST` | `smtp-relay.brevo.com` |
   | `SMTP_PORT` | `587` (opcional, é o padrão) |
   | `SMTP_USER` | login SMTP da Brevo |
   | `SMTP_PASS` | chave SMTP da Brevo |
   | `SMTP_FROM` | remetente validado na Brevo |

4. **Deploy da API** (push na `main` ou Actions → Deploy API → Run workflow). O workflow grava o SMTP no `.env.api`.

Sem `SMTP_HOST` o deploy continua funcionando: o site responde normalmente, mas o e-mail não é enviado
e o log da API mostra `SMTP não configurado`.

Como funciona:

- O link vale **30 minutos** e só pode ser usado uma vez; pedir um novo invalida o anterior.
- O banco guarda só o **hash SHA-256** do token, nunca o link.
- A resposta é sempre a mesma, exista o e-mail ou não, e o envio acontece em segundo plano.
- Limites por IP: 5 pedidos de link e 10 trocas de senha a cada 15 minutos. Por usuário: 1 e-mail a cada 2 minutos.

Testar: `dcf logs -f api | grep -i e-mail` mostra `E-mail de redefinição de senha enviado.` ou o erro do SMTP.

---

## 4. Dia a dia

### Atualizar

Basta `git push`: cada repositório faz o build, publica a imagem e troca só o seu container.

### Rollback

Actions → **Deploy API** (ou **Deploy Frontend**) → **Run workflow**, informando no campo `tag`
o SHA de um commit anterior. Pula o build e só troca a imagem.

> Migrations não são revertidas automaticamente. Todo deploy da API faz um backup do banco antes de trocar o container (seção 5). Se uma migration der errado, restaure o backup.

### Comandos na VPS

```bash
ssh deploy@187.53.96.201
cd ~/controlefinanceiro
alias dcf='docker compose -f docker-compose.prod.yml'

dcf ps                     # status (api e web devem estar "healthy")
dcf logs -f api            # logs da API (inclui as migrations)
dcf logs -f web            # logs do Nginx
dcf restart api
docker stats               # CPU/memória de todos os projetos da VPS
```

Arquivos gerados pelo deploy em `~/controlefinanceiro` (não editar à mão, são reescritos a cada deploy):

| Arquivo | Conteúdo |
|---|---|
| `docker-compose.prod.yml` | Cópia do `deploy/docker-compose.prod.yml` |
| `backup.sh` | Cópia do `deploy/backup.sh` (rodado pelo cron às 03:15) |
| `.env` | `API_IMAGE` e `WEB_IMAGE` em uso |
| `.env.db` | Credenciais do MySQL (permissão 600) |
| `.env.api` | Connection string e `Jwt__Key` (permissão 600) |

---

## 5. Backup e restauração do MySQL

O backup é **automático** e configurado pelo workflow **Deploy API**, sem passo manual:

- o script [`deploy/backup.sh`](deploy/backup.sh) é copiado para `~/controlefinanceiro/backup.sh`;
- o cron do usuário `deploy` roda o script **todo dia às 03:15** (horário do servidor; o fuso aparece no log do deploy);
- **cada deploy da API faz um backup antes** de trocar o container, porque as migrations rodam ao iniciar;
- os arquivos ficam em `~/backups/controlefinanceiro/controlefinanceiro_AAAA-MM-DD_HHMMSS.sql.gz` (pasta com permissão 700). Os que têm mais de **14 dias** são apagados;
- o script confere se o gzip está íntegro e se o dump chegou ao fim (`Dump completed`). Se algo falhar, o arquivo é descartado.

```bash
ssh deploy@187.53.96.201

crontab -l                                         # deve mostrar a linha do backup.sh
ls -lh ~/backups/controlefinanceiro/               # backups existentes
tail -n 20 ~/backups/controlefinanceiro/backup.log # resultado das execuções do cron
~/controlefinanceiro/backup.sh                     # backup manual, na hora
KEEP_DAYS=30 ~/controlefinanceiro/backup.sh        # outra retenção (só nesta execução)
```

### Restauração

O dump é gerado com `--databases`, então já contém o `CREATE DATABASE`/`USE` e não é preciso informar o banco:

```bash
cd ~/controlefinanceiro
alias dcf='docker compose -f docker-compose.prod.yml'

dcf stop api        # evita escritas durante a restauração
gunzip -c ~/backups/controlefinanceiro/controlefinanceiro_2026-12-02_031500.sql.gz \
  | dcf exec -T db sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -uroot'
dcf start api
```

### Cópia fora da VPS

Se a VPS for perdida, os backups vão junto. Copie-os de vez em quando para outro lugar. Do seu PC:

```bash
scp -r deploy@187.53.96.201:backups/controlefinanceiro ./backups-controlefinanceiro
```

Para automatizar, use `rclone` no cron (Google Drive, S3, Backblaze B2…). A Hostinger também oferece snapshots semanais da VPS no hPanel.

---

## 6. Solução de problemas

| Sintoma | Causa provável / solução |
|---|---|
| Deploy da API falha com `secret do GitHub ausente` | Falta `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD` ou `JWT_KEY` no repositório (seção 3.3). |
| Deploy do frontend: `docker-compose.prod.yml não existe` | Rode antes o deploy da API (seção 3.4). |
| API `unhealthy` | `dcf logs api`. Erro de migration ou de conexão com o MySQL. |
| `Access denied for user` após trocar `MYSQL_PASSWORD` | O MySQL mantém a senha antiga no volume. Altere dentro dele: `dcf exec db mysql -uroot -p` → `ALTER USER 'controlefinanceiro'@'%' IDENTIFIED BY 'nova';` |
| Site responde **502** | O Caddy não alcança o container: confira `dcf ps` e se `api`/`web` estão na rede `edge` (`docker network inspect edge`). |
| Certificado não é emitido | DNS ainda não propagou. Veja `docker compose -f ~/portfolio/docker-compose.prod.yml logs caddy`. |
| Erro de **CORS** no navegador | O frontend precisa estar em uma origem listada em `Cors__Origins` (padrão: `https://controlefinanceiro.jeimilimendes.com.br`). |
| Login falha com 500 | `JWT_KEY` com menos de 32 caracteres. |
| "Esqueci minha senha" não chega | `dcf logs api \| grep -i e-mail`. `SMTP não configurado` = faltam os secrets `SMTP_*` (seção 3.6); `Authentication failed` = `SMTP_USER`/`SMTP_PASS` errados; `Sender not valid` = `SMTP_FROM` não cadastrado na Brevo; e-mail no spam = domínio não autenticado na Brevo. |

---

## 7. Checklist de segurança

- [x] MySQL sem porta exposta e em rede interna sem internet.
- [x] API e Nginx sem root, filesystem somente leitura, sem capabilities do Linux.
- [x] Segredos só nos GitHub Secrets e nos `.env.*` da VPS (permissão 600), nunca no Git.
- [x] CORS restrito ao domínio do frontend em produção.
- [x] Swagger desabilitado em produção.
- [x] Backup diário automático do MySQL, com retenção de 14 dias (seção 5).
- [ ] Cópia dos backups para fora da VPS (seção 5).
- [ ] Considerar não retornar `ex.Message` no `ExceptionMiddleware` em produção (pode expor detalhes internos).
