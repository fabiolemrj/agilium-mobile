# Prompt de implementacao do Agilium Mobile (execucao em outra maquina)

Documento de transferencia (handoff). Contem todos os dados levantados para que o Agilium Mobile (.NET MAUI) seja implementado em outra maquina/agente sem depender desta sessao.
Nenhum codigo MAUI foi criado aqui; este texto e um prompt pronto para copiar e colar na maquina de destino.

Como usar:

1. Na maquina de destino, garantir os repositorios `agilium-mobile`, `agilium-backend` e (opcional) `agilium-frontend` clonados e o ambiente `.NET`/MAUI instalado.
2. Colar o conteudo da secao **"PROMPT"** (bloco unico, a partir de `## PROMPT`) no agente de IA da IDE.
3. O agente deve ler os documentos listados em **Leitura obrigatoria** antes de escrever codigo.
4. Comecar pela fundacao (M0); nenhum recurso de escrita (M-13/M-14/M-21) sem aprovacao explicita.

Antes de usar, confira os itens da secao **"O que a outra maquina precisa ter"**.

## O que a outra maquina precisa ter

| Item | Detalhe | Obrigatorio |
|---|---|---|
| .NET SDK | 9.0 (o backend usa `net9.0`; confirmar versao instalada com `dotnet --list-sdks`) | Sim |
| Workload MAUI | `dotnet workload install maui` (ou `maui-android`) | Sim |
| Android SDK/Emulador | Android 13+ (API 33+) ou aparelho fisico; Windows e macOS; iOS condicionado a Mac (H-06) | Sim (Android) |
| Git | para clonar `https://github.com/fabiolemrj/agilium-mobile.git` (`main`) | Sim |
| Backend local | `C:\Agilium.Backend` com `Agilium.Manager.API` (porta 5179) e `Agilium.PDV.API` (porta 5154) | Sim para testar contra API real |
| Banco MySQL local | O backend le a connection string de `Agilium.Manager.API\appsettings.Development.json` (nao versionado, fora do Git) | Sim para testar login real |
| Segredo JWT | Variavel de ambiente `AGILIUM_JWT_SIGNING_KEY` (>= 32 caracteres) ou `Jwt:SigningKey` no `appsettings.Development.json` | Sim para login real |
| Credenciais de teste | Obter com o responsavel; **nao** copiar senhas em documentos, codigo, issues, logs ou prompts | Sim para homologar |
| Repositorio mobile | `C:\Agilium.Mobile` (ou pasta de trabalho equivalente), remoto `origin` = `https://github.com/fabiolemrj/agilium-mobile.git`, branch `main` | Sim |

Regras de seguranca para a maquina de destino:

- Nunca commitar `appsettings.Development.json`, `.env`, chaves, connection strings, senhas ou tokens reais.
- Nunca registrar credenciais em documentacao; usar placeholders.
- Nunca alterar fontes, banco ou configuracoes Delphi.

## Leitura obrigatoria (nesta ordem)

Documentos no repositorio `agilium-mobile` (pasta `docs/`):

1. `docs/PLANEJAMENTO_MOBILE.md` — posicionamento, matriz `M-01`..`M-24`, fases `M0`..`M4`, requisitos transversais, mapa recurso x endpoint.
2. `docs/MOBILE_INTERACAO_USUARIO.md` — catalogo de interacao `I-01`..`I-42`, prioridade por fase, dependencias de contrato novo, criterios de aceite.
3. `docs/ARQUITETURA_MOBILE.md` — tecnologia e escopo.
4. `docs/PROMPT_IMPLEMENTACAO_MOBILE.md` — este documento.

Documentos na raiz legada (`C:\Agilium\fonte\Agilium Fuel\docs`, nao versionada pelo Git; estao espelhados em `agilium-mobile/docs`):

5. `planejamento-nova-arquitetura/REQUISITOS_ARQUITETURAIS.md` — requisitos `RA-001`..`RA-014` (RA-004 = Mobile MAUI; RA-008 = Delphi continua operacional; RA-010 = preservar controle de acesso legado).
6. `planejamento-nova-arquitetura/VISAO_GERAL.md` — aplicacoes, separacao fisica, fatos e hipoteses.
7. `planejamento-nova-arquitetura/STATUS_PLANEJAMENTO.md` — estado geral; ler a linha **Mobile** e as hipoteses.
8. `engenharia-reversa/STATUS_ANALISE.md` — fatos confirmados do legado (Manager/PDV Delphi).
9. `planejamento-nova-arquitetura/adr/ADR-004-arquitetura-mobile.md` — decisao MAUI.

## PROMPT

### Papel

Voce e o desenvolvedor do **Agilium Mobile** (.NET MAUI) da plataforma Agilium Fuel. Sua tarefa e implementar o aplicativo movel conforme o planejamento existente, sem alterar o legado Delphi, sem criar nada dentro da raiz legada e sem implementar escrita antes dos gates.

### Objetivo da entrega

Construir o aplicativo **Agilium.Mobile** em .NET MAUI, fora da raiz Delphi (repositorio `C:\Agilium.Mobile` ou pasta equivalente na maquina), consumindo as APIs .NET ja publicadas:

- **Agilium Manager API** (`http://localhost:5179` em Development; HTTPS `https://localhost:7287`)
- **Agilium PDV API** (`http://localhost:5154` em Development; HTTPS `https://localhost:7044`)

O app e **camada complementar de supervisao e consulta**: somente leitura por padrao. Escrita apenas em M-13 (contagem de inventario), M-14 (cancelamento de venda) e M-21 (aprovacoes financeiras), e somente depois de gate de coexistencia aprovado.

### Limites (obrigatorios)

- **Nao** criar projeto, arquivo, tela ou codigo de implementacao dentro de `C:\Agilium\fonte\Agilium Fuel` (raiz Delphi). A documentacao de engenharia reversa permanece onde esta.
- **Nao** alterar fontes Delphi, banco de dados, scripts ou configuracoes do legado.
- **Nao** ter o mobile como venda, pagamento, NFC-e, gaveta, balanca ou impressao.
- **Nao** implementar escrita em cadastros (produtos, clientes, fornecedores, empresas, usuarios/perfis).
- **Nao** implementar offline com fila de escrita.
- **Nao** persistir senha; token apenas em `SecureStorage` do MAUI.
- **Nao** commitar segredo/credencial/appsettings de desenvolvimento.
- **Nao** alterar o backend sem pedido explicito; o contrato atual e a fonte de verdade para o app.
- **Nao** recalcular regra de negocio no aparelho (o app exibe o que a API devolve).
- **Nao** prometer recurso cujo endpoint/contrato nao exista (notificacoes, aprovacoes, busca global unificada, ordenacao configuravel, tempo real).

### Ambiente e repositorios

| Item | Valor |
|---|---|
| Raiz do legado (somente leitura) | `C:\Agilium\fonte\Agilium Fuel` (Manager `agilium_manager.dpr`, PDV `PDV\agilium_pdv.dpr`) |
| Mobile (destino do codigo) | `C:\Agilium.Mobile`, remoto `https://github.com/fabiolemrj/agilium-mobile.git`, branch `main` |
| Backend (referencia de contrato) | `C:\Agilium.Backend`, solucao `Agilium.Backend.slnx`, `net9.0` |
| Frontends (referencia de contrato/UX) | `C:\Agilium.Frontend\agilium-manager` (Angular), `C:\Agilium.Frontend\agilium-pdv` (Angular) |
| Documentacao de planejamento | `C:\Agilium\fonte\Agilium Fuel\docs\planejamento-nova-arquitetura` (copias em `C:\Agilium.Mobile\docs`) |

### Fatos confirmados do legado

- Nao existe aplicativo movel no legado. Manager e PDV sao executaveis Delphi VCL para desktop com DBExpress (`TSQLConnection`); nao ha toque, camera, biometria, push ou deep link.
- O controle de acesso legado usa **tags** de permissao por area no banco (`ca_areas`, `ca_permissoes`, `ca_perfis`). As mesmas tags sao preservadas nas APIs .NET.
- O PDV usa turno, caixa, venda, NFC-e, gaveta e balanca; nada disso vai para o mobile.
- JWT atual expira em 15 minutos e nao existe refresh token.

### Contrato das APIs (fonte de verdade)

Base dos endpoints: `/api/v1` (Manager em `http://localhost:5179`, PDV em `http://localhost:5154`).
Em Development, preferir o perfil HTTP (`launchSettings.json`) para evitar certificado de desenvolvimento no emulador Android.
Emulador Android: `localhost` da maquina host e `10.0.2.2` (ex.: `http://10.0.2.2:5179/api/v1`). Windows/desktop/Mac: `http://localhost:5179/api/v1`.

#### Autenticacao (Manager)

- `GET /api/v1/auth/companies` (pre-autenticacao) -> `200` com lista `[{ "companyId": "123", "displayName": "Empresa X" }]`. `companyId` e `Int64` serializado como **texto**; nao converter para `number` no cliente (perda de precisao). `503 { "error": "COMPANY_LIST_UNAVAILABLE" }` se o banco legado estiver indisponivel.
- `POST /api/v1/auth/login` com corpo JSON **exatamente** neste formato (o `companyId` vai como numero JSON, `application` e `"MANAGER"`):
  `{ "application": "MANAGER", "userName": "...", "password": "...", "companyId": 123 }`
- Resposta `200`:
  `{ "succeeded": true, "user": { "id": 1, "userName": "...", "displayName": "...", "companyId": 123, "roles": ["..."], "permissions": ["TAG:1011", "..."] }, "accessToken": "<jwt>", "errorCode": null, "requiresPasswordChange": false }`
- Erros: `401` para credenciais invalidas, usuario inativo, usuario nao autorizado para a empresa, licenca ausente/invalida; `403` com `{ "succeeded": false, "errorCode": "PASSWORD_CHANGE_REQUIRED", "requiresPasswordChange": true }`; `400` para outros casos; `503 { "error": "AUTHENTICATION_DATABASE_UNAVAILABLE" }` ou `{ "error": "JWT_SIGNING_KEY_NOT_CONFIGURED" }`.
- A API do Manager forca `application = "MANAGER"` internamente; a do PDV forca `application = "PDV"`.

#### Autenticacao (PDV)

- `POST /api/v1/auth/login` na PDV API com `application = "PDV"`, mesmo formato de corpo/resposta do Manager.
- `GET /api/v1/auth/companies` tambem existe na PDV API.

#### JWT

- Algoritmo HMAC-SHA256, `ExpiryMinutes` padrao `15` (configuravel em `Jwt:ExpiryMinutes`).
- Issuer/Audience: Manager `Agilium.Manager.API` / `Agilium.Manager`; PDV `Agilium.PDV.API` / `Agilium.PDV`.
- Claims: `sub` (id do usuario), `unique_name` (usuario), `company_id`, `application` (`MANAGER`|`PDV`), `session_id`, `role` (pode repetir), `permission` (pode repetir, valores `TAG:xxxx`).
- O app deve decodificar o payload do JWT (sem validar assinatura) para ler `exp` e `permission` e controlar a UI (expiracao/sessao e tags de exibicao).
- Nao ha refresh token: apos expirar, o app exige novo login.

#### Permissoes e erros

- A leitura de endpoints do Manager usa a politica interina `TAG:1011` (exige claim `permission` = `TAG:1011`).
- Escritas usam tags legadas por operacao (ex.: vendas `TAG:2160` para cancelar; PDV `TAG:2134`..`TAG:2144`).
- A PDV API exige `application=PDV` e tags `2134`..`2139` para status do operador/turno/caixa.
- Tratamento padrao no app: `401` -> re-login (preservando a tela de origem); `403` -> mensagem "sem permissao" indicando area/tag (sem expor dados); `404` -> registro nao encontrado; `409` -> conflito de negocio (mostrar mensagem da API); `503 { "error": "..." }` -> banco legado indisponivel / configuracao ausente; `400` -> erro de validacao.
- Respostas de erro usam JSON `{ "error": "CODIGO" }` ou o corpo de `LoginResult` (ver acima).

#### Endpoints do Manager (leitura, com filtros confirmados no codigo)

| Recurso | Endpoint e filtros |
|---|---|
| Vendas | `GET /api/v1/sales?search&status&from&to&page&pageSize` (`pageSize` default 20, max 100); `GET /api/v1/sales/{saleId}`, `/items`, `/payments`, `/fiscal`, `/receipt` (cupom em texto) |
| Cancelamento (escrita M-14) | `POST /api/v1/sales/{saleId}/cancel`, corpo `{ "reason": "..." }`, exige `TAG:2160` |
| Turnos | `GET /api/v1/shifts`, `GET /api/v1/shifts/open`; `POST /api/v1/shifts/open` e `POST /api/v1/shifts/{shiftId}/close` existem (NAO usar no mobile: escrita de turno e do PDV web) |
| Caixas | `GET /api/v1/cash-registers?search&status&page&pageSize`, `/{cashRegisterId}`, `/sales`, `/movements`, `/coins` |
| Estoque | `GET /api/v1/inventory?search&status&page&pageSize`, `/{stockId}`, `/{stockId}/products`, `/{stockId}/movements`, `/{stockId}/composition` |
| Contagem de inventario (escrita M-13) | `GET/POST/PUT /api/v1/inventory-counts`, `/{countId}`, `/{countId}/items` (GET/POST), `POST /{countId}/items/from-stock`, `PUT/DELETE /{countId}/items/{itemId}`, `POST /{countId}/start`, `POST /{countId}/finish`, `POST /{countId}/cancel`, `POST /{countId}/refresh-stock`, `GET /api/v1/inventory-counts/lookups` |
| Produtos | `GET /api/v1/products?search&status&page&pageSize&groupFilter`, `/{productId}`, `/{productId}/barcodes`, `/{productId}/price-history`, `/{productId}/stock-movements`, `/{productId}/photos`, `GET /api/v1/products/lookups` |
| Clientes | `GET /api/v1/clients?search&status&page&pageSize`, `/{clientId}` |
| Contas a pagar | `GET /api/v1/payables?search&status&dueFrom&dueTo&page&pageSize`, `/{id}`, `GET /api/v1/payables/lookups` |
| Contas a receber | `GET /api/v1/receivables?search&status&dueFrom&dueTo&page&pageSize`, `/{id}`, `GET /api/v1/receivables/lookups` |
| Relatorios | `GET /api/v1/reports/sales/simplified`, `/reports/sales/detailed`, `/reports/cash-difference`, `/reports/stock-position` (`dateFrom`, `dateTo`, `status`, `page`, `pageSize` quando aplicavel) e respectivos `/lookups` |
| Configuracoes | `GET /api/v1/settings` (leitura, `TAG:1015`) |
| Devolucoes | `GET /api/v1/returns`, `/{id}`, `/{id}/voucher` (leitura) |
| Vales | `GET /api/v1/vouchers` (leitura) |
| Compras | `GET /api/v1/purchases`, `/{purchaseId}`, `/items`, `/fiscal` |
| Perdas | `GET /api/v1/losses`, `/lookups`, `/product-options`, `/{lossId}` |

#### Endpoints do PDV (supervisao M-15, exige token `application=PDV`)

| Recurso | Endpoint |
|---|---|
| Status do operador | `GET /api/v1/pdv/operator/status` (turno aberto, caixa do operador, saldo `abertura + vendas + suprimentos - sangrias`; exige `TAG:2134`/`TAG:2137`) |
| Venda | `GET /api/v1/pdv/venda/{saleId}`, `GET /api/v1/pdv/venda/numero/{number}`, `GET /api/v1/pdv/venda/lookups`, `/produtos`, `/clientes`, `/vale` |
| Configuracoes | `GET /api/v1/pdv/configuracoes` (`TAG:1015`) |

Fora do escopo do mobile na PDV API: `POST /api/v1/pdv/venda` (concluir venda), `POST /api/v1/pdv/venda/{id}/cancelar`, `POST /api/v1/pdv/turno/abrir|fechar`, `POST /api/v1/pdv/caixa/abrir|fechar|sangria|suprimento` — sao do PDV web/desktop.

### Decisoes arquiteturais ja tomadas

- .NET MAUI, sem Docker, projeto independente fora da raiz Delphi (RA-004).
- Android e a plataforma prioritaria; iOS condicionado a ambiente com Mac (H-06).
- MVVM com `CommunityToolkit.Mvvm` (ou equivalente), injecao de dependencia no `MauiProgram`, `HttpClient` tipado com `DelegatingHandler` que injeta `Authorization: Bearer <token>`, `SecureStorage` para token, `Preferences` para preferencias locais (tema, ultima empresa, filtros favoritos).
- Tratar `long` como `long` e serializar `companyId` corretamente (nao perder precisao; nos DTOs de lista usar `string` para ids `Int64` que a API serializa como texto).
- Nao usar bibliotecas pesadas de grafico; graficos simples nativos/`GraphicsView` (opcional).
- Nenhuma senha persistida; nenhum token em log.
- Tela de privacidade no app switcher (`OnSleep`/`OnResume` ou `Window` background), mascarar valores sensiveis com opcao no icone.
- Acessibilidade: `SemanticProperties.Description`, alvos >= 44dp, respeito a `Preferences` de tema e "reduzir movimento".

### Fases (implementar em ordem; nao avancar sem criterio de saida)

| Fase | Escopo | Criterio de saida |
|---|---|---|
| **M0 Fundacao** | Projeto MAUI unico, shell/navegacao (abas inferiores), login Manager, selecao de empresa com busca e ultima empresa, `SecureStorage` do token, armazenamento de preferencias, tratamento 401/403/409/503, tela de privacidade, modo somente leitura, acessibilidade base | Login funcional com usuario/empresa homologados (ou JWT sintetico para desenvolvimento) e token expirado tratado com re-login; app compila para Android |
| **M1 Consultas essenciais (somente leitura)** | `M-01`..`M-09`: painel com cards e drill-down, vendas (lista/detalhe/itens/pagamentos/cupom/fiscal), turnos/caixas, posicao de estoque, produtos (detalhe, barcodes, preco, movimentos, fotos), clientes (minimizando dados LGPD), contas a pagar/receber (vencidas/hoje em destaque), configuracoes; busca global agregada; filtros em chips; pull-to-refresh; rolagem infinita; estados carregando/vazio/erro; mascara de valores; tema; compartilhar/copiar cupom | Paridade de consulta com o Manager web nas mesmas tags; nenhum botao de escrita visivel |
| **M2 Supervisao PDV e relatorios** | `M-10`..`M-12`, `M-15`: relatorios gerenciais (simplificado/detalhado/diferenca de caixa/posicao de estoque), devolucoes/vouchers (consulta), compras (consulta), supervisao do PDV com token `application=PDV` e atualizacao manual | Token PDV emitido e status do operador/turno/caixa conferidos; graficos simples |
| **M3 Escritas aprovadas (somente apos gate)** | `M-13` contagem de inventario no aparelho (inclusive leitor de codigo de barras), `M-14` cancelamento de venda com confirmacao e motivo, `M-21` aprovacoes financeiras (consolidar/desconsolidar/parcelar) | Gates de escritas concorrentes com Delphi aprovados; confirmacao explicita com resumo e motivo; nenhuma repeticao automatica de escrita |
| **M4 Extras** | `M-16` aprovacoes/tarefas (contrato novo), `M-17` notificacoes (in-app e push, opt-in), `M-18` offline somente leitura com aviso, `M-19` biometria/PIN, `M-20` camera (consulta), `M-22` cadastros auxiliares, `M-23` perdas, `M-24` preferencias (tela inicial, filtros favoritos, atalhos/widgets) | Contrato de aprovacoes/push aprovado e infraestrutura definida |

### Catalogo de interacao a implementar por fase

Detalhe completo em `docs/MOBILE_INTERACAO_USUARIO.md` (`I-01`..`I-42`). Resumo por fase:

- **M0:** `I-01` empresa com busca e ultima empresa lembrada; `I-02` biometria de desbloqueio (na M0, PIN fica M4); `I-03` tela de privacidade; `I-05` aviso de sessao expirando e re-login sem perder a tela; `I-06` empresa ativa visivel e troca de empresa; `I-07` logout com confirmacao e limpeza de cache; `I-09` barra de abas inferior (max. 5, itens por permissao); `I-15` estados carregando/vazio/erro; `I-20` autopreenchimento de credenciais; `I-27` acessibilidade; `I-31` badge "somente leitura"/"Consulta"; `I-38` erros orientados a acao.
- **M1 (primeiro corte):** `I-04` mascarar valores; `I-11` filtros em chips (Hoje/Ontem/7 dias/Este mes/custom + situacao); `I-13` pull-to-refresh e "atualizado ha X"; `I-14` rolagem infinita; `I-16` swipe actions apenas de navegacao/compartilhar; `I-24` cards com drill-down; `I-26` tema claro/escuro/sistema; `I-28` feedback tatil/snackbar; `I-30` compartilhar/copiar cupom textual; `I-36` badges de excecao.
- **M1 (segundo corte):** `I-10` pesquisa global (agregar `/sales`, `/products`, `/clients` com `search`, com debounce); `I-12` filtros persistentes; `I-17` ordenacao (somente se o endpoint suportar); `I-21` teclados/mascaras; `I-22` autocomplete de cliente/produto.
- **M2:** `I-25` grafico simples com toque; `I-35` supervisao do PDV com pull-to-refresh.
- **M3:** `I-19` leitor de codigo de barras na contagem; `I-29` confirmacao de acao sensivel com motivo.
- **M4:** `I-02` PIN; `I-08` bloqueio por inatividade; `I-18` deep links; `I-23` ditado por voz; `I-32` central de notificacoes in-app; `I-33` push opt-in; `I-34` preferencias de notificacao; `I-37` banner offline/dados desatualizados; `I-39` retry somente leitura; `I-40` tela inicial; `I-41` filtros favoritos; `I-42` atalhos/widgets.

### Estrutura sugerida do projeto MAUI (dentro de `C:\Agilium.Mobile`)

```
Agilium.Mobile.sln
src/
  Agilium.Mobile/                  (projeto MAUI net9.0-android; opcional net9.0-ios)
    App.xaml, AppShell.xaml
    MauiProgram.cs
    Views/                         (LoginPage, CompaniesPage/empresa, DashboardPage, SalesListPage, SaleDetailPage, ...)
    ViewModels/
    Services/                      (IAuthService, IManagerApiClient, IPdvApiClient, ISecureTokenStore, IConnectivityService, IPreferencesStore)
    Models/                        (DTOs)
    Converters/, Controls/, Resources/
tests/
  Agilium.Mobile.Tests/            (xUnit; ViewModels e servicos com HttpClient mockado; sem testes de UI nativa)
docs/                               (documentacao espelhada; nao remover)
```

- Contratos DTO devem refletir o JSON da API (camelCase; configurar `JsonSerializerOptions.PropertyNameCaseInsensitive = true`).
- `HttpClient` base por API (`ManagerApiBaseUrl`, `PdvApiBaseUrl`) configuravel em `Preferences`/`appsettings` de build; em Development usar `http://10.0.2.2:5179/api/v1` (emulador Android) ou `http://localhost:5179/api/v1` (Windows/desktop).
- Interceptor/Hadler de token: adiciona `Authorization: Bearer`; em `401` limpa sessao e navega para login mantendo a rota de retorno.
- Guardar no `SecureStorage`: token e metadados minimos (usuario, empresa). Nunca senha.

### Criterios de aceite de interacao (obrigatorios em toda tela)

- Abrir o detalhe de uma venda a partir do painel em no maximo 3 toques.
- Toda tela tem estados: carregando, vazio, erro com acao, 403 com area/tag.
- Controles interativos com rotulo acessivel e alvo de toque >= 44dp; contraste AA.
- Nenhuma escrita acessivel antes do gate de M3; botoes de escrita ausentes/desabilitados com motivo.
- 401 leva a re-login sem perder a tela de origem; 403/409 exibem mensagem em pt-BR.
- Nenhum dado sensivel (token, senha, CPF completo) em log, cache ou captura de tela.
- Swipe nunca executa acao destrutiva nem escrita.
- Skeleton imediato; lista interativa em meta de 2s em rede movel tipica (meta, nao garantia).

### Validacao (executar antes de concluir cada fase)

1. `dotnet build src/Agilium.Mobile/Agilium.Mobile.csproj -f net9.0-android` sem erros.
2. `dotnet test tests/Agilium.Mobile.Tests/Agilium.Mobile.Tests.csproj` (quando existir) verde.
3. Teste manual no emulador Android com a Manager API local (`http://localhost:5179` / `http://10.0.2.2:5179`) e, para M2, com a PDV API local (`http://localhost:5154` / `http://10.0.2.2:5154`).
4. Sem backend real: usar JWT sintetico/HttpClient mockado nos testes; registrar isso no relatorio.
5. Conferir que nenhum arquivo foi criado/alterado dentro de `C:\Agilium\fonte\Agilium Fuel` (exceto documentacao em `docs/`, se solicitado).

### Entregaveis e como reportar ao final de cada rodada

- Codigo no repositorio `agilium-mobile` (`main`), commits pequenos e descritivos.
- Resumo final contendo:
  - fases/itens concluidos (`M-xx`, `I-xx`);
  - arquivos criados/alterados;
  - comandos de build/teste executados e resultado;
  - pendencias, bloqueios e hipoteses em aberto;
  - o que nao foi feito (fora de escopo ou bloqueado por gate);
  - confirmacao de que nenhum segredo foi commitado e que a raiz Delphi nao foi tocada.

### Hipotese e decisoes pendentes (confirmar com o responsavel; nao decidir sozinho)

| # | Ponto | Situacao |
|---|---|---|
| H-01 | Um token por API (`MANAGER` e `PDV`) ou token unico | PENDENTE — implementar guardando um token por API ate decisao |
| H-02 | Refresh token / sessao longa no mobile | PENDENTE — hoje 15 min sem refresh |
| H-03 | Perfis autorizados a usar o app | PENDENTE |
| H-04 | Indicadores exatos do painel | PENDENTE — usar agregacao dos endpoints existentes e confirmar depois |
| H-05 | Camera/offline na primeira versao | PENDENTE — camera so em M3/M4; offline apenas em M4 |
| H-06 | Plataformas alvo (Android apenas ou Android + iOS) | PENDENTE — comecar por Android |
| H-07 | Provedor de push e evento que notifica | PENDENTE — nao implementar push antes de decisao |
| H-08 | Havera aprovacoes/tarefas no mobile | PENDENTE |
| H-09 | Biometria na M0 ou M4 | PENDENTE — sugestao: desbloqueio na M0, PIN na M4 |
| H-10 | PIN local alem de biometria | PENDENTE |
| H-11 | Esquema de deep link e primeiro caso de uso | PENDENTE |
| H-12 | Notificacao in-app na primeira versao ou somente push | PENDENTE |
| H-13 | Widgets/atalhos de app entram no escopo | PENDENTE |
| H-14 | Mascara de valores sensiveis ativa por padrao | PENDENTE |
| H-15 | Ordenacao configuravel exige mudanca de contrato | PENDENTE |

### Primeira acao esperada do agente

1. Ler os documentos obrigatorios.
2. Inspecionar o repositorio `agilium-mobile` (hoje so tem `README.md`, `.gitignore` e `docs/`).
3. Criar a solucao MAUI e a fundacao M0 (`src/Agilium.Mobile`, `tests/Agilium.Mobile.Tests`, `Agilium.Mobile.sln`), sem escrita e sem push/notificacao.
4. Validar com `dotnet build` para Android e testes basicos de `AuthService`/`TokenStore`.
5. Reportar no formato da secao "Entregaveis e como reportar".

## Documentos de referencia

- [PLANEJAMENTO_MOBILE.md](PLANEJAMENTO_MOBILE.md)
- [MOBILE_INTERACAO_USUARIO.md](MOBILE_INTERACAO_USUARIO.md)
- [ARQUITETURA_MOBILE.md](ARQUITETURA_MOBILE.md)
- [REQUISITOS_ARQUITETURAIS.md](REQUISITOS_ARQUITETURAIS.md)
- [STATUS_PLANEJAMENTO.md](STATUS_PLANEJAMENTO.md)
- [../engenharia-reversa/STATUS_ANALISE.md](../engenharia-reversa/STATUS_ANALISE.md)
