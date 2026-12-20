# PrivacyCheck

PrivacyCheck e uma ferramenta web informativa/educativa (PT-BR) para analise de privacidade de sites publicos. Ela observa sinais de transparencia e boas praticas (politica de privacidade, cookies, terceiros, dados/seguranca) e apresenta o resultado em linguagem simples. **Nao** e auditoria juridica, nao e certificacao LGPD e nao emite pontuacao/score de risco.

## Principios do produto
- Analise apenas de paginas publicas (sem login, credenciais, CAPTCHA ou envio de formularios).
- Sem cadastro/conta de usuario; acesso ao relatorio por **codigo de acesso unico** (exibido uma unica vez; no banco fica apenas o hash SHA-256).
- Estados por indicador: `Identified`, `PartiallyIdentified`, `NotIdentified`, `NotVerifiable` (sem score global).
- Transparencia: mostra evidencias e limites, deixa claro o que nao foi possivel verificar.
- Retencao: relatorios expiram/saem da consulta apos 30 dias (limpeza automatica).

## Arquitetura (camadas)
Solucao .NET 8 (`PrivacyCheck.sln`) com separacao de responsabilidades:

```
PrivacyCheck.Domain         -> Entidades e enums (modelo de dominio)
PrivacyCheck.Application    -> DTOs, contratos (interfaces) e services de caso de uso
PrivacyCheck.Infrastructure -> EF Core/SQL Server, repositorios, crawler/scan, seguranca, PDF
PrivacyCheck.Api            -> Controllers REST, workers em background, SignalR hub, DI/composicao
PrivacyCheck.Web            -> Frontend Razor Pages (UI) consumindo a API via HTTP
Tests                       -> Testes de dominio (xUnit)
```

### Dependencias
- `Domain`: sem dependencias de projeto.
- `Application` -> `Domain`.
- `Infrastructure` -> `Application` (+ `Domain` transitivo). Implementa persistencia e integracoes tecnicas.
- `Api` -> `Application` + `Infrastructure` (composicao/DI).
- `Web` -> `Application` (DTOs) e consome a API por `HttpClient` (nao acopla ao banco/EF). Mantem separacao entre interface e API.

### Domain (modelo)
- `Analysis` (agregado): URL alvo, dominio normalizado, hash do codigo de acesso, status, tentativas, timestamps, expiracao/cancelamento.
- `AnalysisAttempt` + `AnalysisStep` (Validacao, Coleta, Analise, Consolidacao): controle de execucao por tentativa.
- `AnalyzedPage`: paginas descobertas/analisadas (URL, profundidade, status HTTP, status da analise).
- `Finding` + `Evidence`: indicador + evidencias observadas.
- `ObservedCookie`, `ObservedThirdParty`, `ReportArtifact`.
- Enums: `AnalysisStatus` (Pending/Running/Completed/Failed/Cancelled), `AnalysisStepStatus`, `FindingStatus`, `CookieCategory`.

### Application (casos de uso)
- `AnalysisService`: normaliza/valida URL, gera codigo de acesso (retorno unico) e persiste hash, cria analise+tentativa+etapas, consulta por id/codigo, cancelamento, exclusao por codigo.
- `ReportService`: monta o relatorio (analise, paginas, findings/evidencias, cookies, terceiros).
- Contratos: `IAnalysisRepository`, `IAnalysisService`, `IReportService`, `IPageScanner`, `ICrawlerService`, `IUrlSafetyValidator`, `IReportPdfGenerator`.

### Infrastructure (tecnico)
- `PrivacyCheckDbContext` (EF Core, SQL Server) + configuracoes Fluent API + migrations.
- `AnalysisRepository`: consultas/persistencia (inclui busca por hash do codigo e limpeza de expirados).
- `UrlSafetyValidator`: bloqueio SSRF/enderecos locais ou privados (localhost, IP privado/loopback/link-local, DNS resolvido para faixa privada), apenas http/https.
- `HttpCrawlerService`: descoberta de links em paginas publicas (mesmo host/subdominios), respeita `robots.txt` (Disallow basico), limites de paginas/profundidade.
- `HttpPageScanner`: coleta HTTP (status, content-type, headers, HTML, cookies `Set-Cookie`, scripts/iframes/imagens/link para terceiros) e extrai indicadores/evidencias.
- `QuestPdfReportGenerator`: gera PDF do relatorio sob demanda.
- DI: `AddInfrastructure(IConfiguration)` registra DbContext, repositorio, validador, scanner, crawler e gerador de PDF.

### API
- Controllers:
  - `POST /api/analyses` (cria analise; retorna `accessCode` uma unica vez)
  - `GET /api/analyses/{id}` | `GET /api/analyses/by-code/{accessCode}`
  - `POST /api/analyses/{id}/cancel` | `POST /api/analyses/by-code/{accessCode}/cancel`
  - `POST /api/analyses/{id}/retry` | `DELETE /api/analyses/by-code/{accessCode}`
  - `GET /api/reports/by-code/{accessCode}` | `GET /api/reports/by-id/{id}` | `GET /api/reports/by-code/{accessCode}/pdf`
- `AnalysisWorker` (BackgroundService): consome tentativas pendentes, executa etapas (validacao/coleta/analise/consolidacao), descobre e escaneia paginas, persiste paginas/cookies/terceiros/findings/evidencias, trata cancelamento/falha e notifica via SignalR.
- `RetentionCleanupWorker`: remove analises expiradas (retencao 30 dias).
- `AnalysisHub` (`/hubs/analysis`): notificacao de atualizacao de status (o frontend atual usa polling).
- CORS liberado para consumo pelo frontend local.

### Frontend (PrivacyCheck.Web)
Razor Pages (simples, responsivo, PT-BR) sem TypeScript/framework SPA. Consome a API via `HttpClient` configurado (`ApiBaseUrl`).
- `/` Home (2 caminhos: analisar / consultar)
- `/Analyze` informa URL + aceite dos termos
- `/Lookup` consulta por codigo
- `/Analysis` resultado: status/etapas, resumo em linguagem simples, indicadores com evidencia, cookies, terceiros, paginas analisadas; paginacao (5 por secao); atualizar/cancelar/excluir; baixar PDF; polling automatico a cada 3s enquanto `Pending/Running`.
- `/Education` conteudo educativo (LGPD/privacidade)
- `/Terms` e `/Privacy`

## Fluxo da analise
1. Usuario informa URL e aceita os termos -> `POST /api/analyses`.
2. API valida/normaliza URL (anti-SSRF) e cria `Analysis` + `Attempt` + `Steps` (Pending).
3. `AnalysisWorker` pega a tentativa mais antiga pendente, marca Running, executa:
   - Validacao; Coleta (crawler + fetch das paginas); Analise (extrai indicadores/evidencias/cookies/terceiros); Consolidacao.
4. Resultado fica consultavel por codigo; PDF gerado sob demanda; dados expiram em 30 dias.

## Como executar (local)
Pre-requisitos: .NET 8 SDK e SQL Server local (Windows Auth) na porta 1433.

1. Ajuste a connection string se necessario em `PrivacyCheck.Api/appsettings.json`:
   `Server=localhost,1433;Database=PrivacyCheck;Trusted_Connection=True;TrustServerCertificate=True;`
2. Aplicar migrations:
   ```powershell
   dotnet ef database update --project .\PrivacyCheck.Infrastructure --startup-project .\PrivacyCheck.Api
   ```
3. Subir a API (terminal 1):
   ```powershell
   dotnet run --project .\PrivacyCheck.Api
   ```
4. Subir o frontend (terminal 2) e abrir https://localhost:7129:
   ```powershell
   dotnet run --project .\PrivacyCheck.Web
   ```
   Confira `ApiBaseUrl` em `PrivacyCheck.Web/appsettings*.json` (padrao `https://localhost:7214`).

## Testes
```powershell
dotnet test .\Tests\Tests.csproj -v minimal
```
Cobertura atual: testes de dominio (entidades/enums/invariantes). Nao ha testes de integracao/E2E da API/worker neste momento.

## Configuracao
- `PrivacyCheck.Api/appsettings.json`: `ConnectionStrings:DefaultConnection`, `AllowedOrigins`.
- `PrivacyCheck.Web/appsettings.json`: `ApiBaseUrl`.
- URLs de desenvolvimento: API `https://localhost:7214` (ver `PrivacyCheck.Api/Properties/launchSettings.json`), Web `https://localhost:7129`.

## Limitacoes conhecidas (MVP)
- Crawler/scan HTTP estatico (sem renderizacao JS/Playwright/headless).
- Limites atuais de coleta: 20 paginas / profundidade 2 (ajustaveis no worker).
- Sem autenticacao/rate limiting; aceite de termos registrado apenas na UI.
- PDF gerado sob demanda (nao persistido como artefato).
- Notificacao em tempo real via SignalR disponivel na API, mas o frontend usa polling.
- Resultado informativo; ausencia de sinal nao comprova inexistencia da pratica.

## Licenca
Definir conforme necessidade do repositorio.
