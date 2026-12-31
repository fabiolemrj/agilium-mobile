# Recursos de interacao do usuario — Agilium Mobile (MAUI)

Documento de sugestao/planejamento. Nenhum codigo, tela ou projeto MAUI foi criado nesta etapa.
Complementa [PLANEJAMENTO_MOBILE.md](PLANEJAMENTO_MOBILE.md) e [ARQUITETURA_MOBILE.md](ARQUITETURA_MOBILE.md).

## 1. Base e limites

| Tipo | Conteudo |
|---|---|
| FATO DO LEGADO | Nao existe aplicativo movel no legado. Manager (`agilium_manager.dpr`) e PDV (`agilium_pdv.dpr`) sao executaveis Delphi VCL para desktop; nao ha interacao por toque, camera, biometria, push ou deep link na engenharia reversa. |
| REQUISITO NOVO | RA-004 (`REQUISITOS_ARQUITETURAIS.md`): Mobile MAUI independente em `C:\Agilium.Mobile`, sem Docker, consumindo `Agilium Manager API` e `Agilium PDV API`. |
| DECISAO ARQUITETURAL | Mobile e camada **complementar de supervisao e consulta**; nao e replica integral do Manager nem substituto do PDV. Escrita somente em M-13 (contagem de inventario), M-14 (cancelamento de venda) e M-21 (aprovacoes financeiras), depois dos gates de coexistencia. |
| FATOS DAS APIs | As listagens ja existentes aceitam filtros e paginacao (por exemplo `GET /api/v1/sales` com `search`, `status`, `from`, `to`, `page`, `pageSize`; `/products`, `/clients` e `/payables|/receivables` com busca, situacao, periodo e paginacao). JWT HMAC-SHA256 com expiry padrao de 15 min e sem refresh token. Nao existe endpoint de notificacao, aprovacao, dashboard dedicado, busca global nem evento em tempo real. |
| RESTRICAO | Nenhuma sugestao aqui pode prometer escrita fora de M-13/M-14/M-21, nem venda, pagamento, NFC-e, gaveta, balanca ou impressao no celular. |

## 2. Principios de interacao

1. **Poucos toques para o que importa:** os indicadores do painel devem abrir a lista ja filtrada em no maximo 2 toques.
2. **Leitura rapida:** cards, badges e cores sempre acompanhados de texto (nunca cor como unico sinal).
3. **Erro caro exige confirmacao:** toda escrita (M-13/M-14/M-21) tem resumo, confirmacao explicita e motivo quando o contrato aceitar.
4. **Permissao visivel:** recurso sem tag aparece desabilitado ou ausente com explicacao da area/tag (tratamento de 403), como no Manager/PDV web.
5. **Seguro por padrao:** tela de privacidade no app switcher, mascara de valores, sem senha persistida, limpeza de cache no logout.
6. **Acessivel por padrao:** leitor de tela, fontes dinamicas, alvos de toque >= 44dp, contraste AA, respeito a "reduzir movimento".
7. **Nao depender de rede perfeita:** atualizacao manual (pull-to-refresh), estados de carregando/vazio/erro e retry somente para leitura; offline nao e premissa.
8. **Consistencia com web:** mesmos rotulos, filtros e semantica do Manager/PDV web para o mesmo dado.

## 3. Catalogo de recursos de interacao (sugestao)

Legenda de fase: **M0** fundacao, **M1** consultas essenciais, **M2** supervisao PDV e relatorios, **M3** escritas aprovadas, **M4** extras.
Coluna "API/infra": "existe" = contrato atual; "novo" = exige contrato ou infraestrutura nova.

### 3.1 Acesso, sessao e seguranca

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-01 | Selecao de empresa com busca e ultima empresa lembrada | lista de empresas autorizadas com campo de busca; ultima empresa pre-selecionada | M-01 | `GET /api/v1/auth/companies` (existe) | M0 | `companyId` e `Int64` serializado como texto; nao guardar senha |
| I-02 | Desbloqueio por biometria (digital/Face ID) | ao abrir ou retomar o app, biometria com fallback para senha | M-19 | biometria do SO + `SecureStorage` (local) | M0 (desbloqueio) / M4 (PIN) | nao substitui o JWT; depende de H-02/H-05 |
| I-03 | Tela de privacidade ao alternar apps | conteudo desfocado/oculto no app switcher e na captura de tela | transversal | nativo Android/iOS | M0 | evita expor vendas, contas e dados pessoais |
| I-04 | Mascarar valores e dados sensiveis ("olho") | toque no icone oculta/exibe valores da tela; preferencia lembrada | M-03, M-07, M-08 | local | M1 | LGPD: minimizar campos exibidos (M-07) |
| I-05 | Aviso de sessao expirando e re-login sem perder contexto | banner "sessao expira em X"; apos expirar, reautentica e volta a mesma tela | M-01 | hoje sem refresh token (H-02) | M0 | sem refresh a experiencia fica limitada; decisao pendente |
| I-06 | Empresa ativa visivel e troca de empresa | nome da empresa no topo; menu com "Trocar empresa" | M-01 | novo login com outro `companyId` | M0/M1 | troca exige novo JWT; limpar cache da empresa anterior |
| I-07 | Sair com confirmacao e limpeza de sessao | "Sair" no menu do usuario; confirma e limpa token/cache | M-01 | local | M0 | nao manter dados de outra empresa em cache |
| I-08 | Bloqueio por inatividade configuravel | bloqueia apos X minutos em segundo plano | M-19/M-24 | local | M4 | preferencia local; complementa I-02 |

### 3.2 Navegacao, busca e filtros

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-09 | Barra de abas inferior fixa | abas Painel, Vendas, Caixa, Financeiro e Mais; itens ocultos por permissao | M-02..M-09 | local | M0/M1 | no maximo 5 abas; "Mais" agrupa relatorios, produtos, clientes e configuracoes |
| I-10 | Pesquisa global | lupa no topo; uma busca com debounce retorna produtos, vendas e clientes agrupados | M-03, M-06, M-07 | agregacao no app de `GET /sales?search`, `/products?search`, `/clients?search` (existentes) | M1 | sem endpoint unificado; limitar chamadas e caracteres |
| I-11 | Filtros rapidos em chips | chips Hoje, Ontem, 7 dias, Este mes e periodo custom, mais situacao | M-03, M-08, M-10 | filtros existentes (`from`/`to`/`status`/`search` em `/sales`; situacao e vencimento em `/payables` e `/receivables`) | M1 | usar os mesmos rotulos do web |
| I-12 | Filtros persistentes por tela | reabrir a tela mantem o ultimo filtro e periodo | transversal | local | M1 | limpar no logout e na troca de empresa |
| I-13 | Pull-to-refresh, atualizacao ao retomar e "atualizado ha X" | arrastar para baixo; ao voltar do segundo plano atualiza | transversal | endpoints existentes | M1 | sem polling agressivo; mostrar horario da ultima carga |
| I-14 | Rolagem infinita com contador | lista carrega mais paginas ao rolar; mostra total quando a API informa | M-03, M-06, M-07, M-08 | `page`/`pageSize` existentes (maximo 100) | M1 | preservar posicao da rolagem ao voltar do detalhe |
| I-15 | Estados de carregando, vazio e erro com acao | skeleton, estado vazio com proximo passo e erro com "Tentar novamente" | transversal | padrao 401/403/409/503 atual | M1 | em 403 mostrar area/tag sem expor dados |
| I-16 | Swipe actions seguras | deslizar item para acao de navegacao (abrir detalhe, copiar numero, compartilhar) | M-03..M-08 | local | M1 | nunca usar swipe para acao destrutiva ou escrita |
| I-17 | Ordenacao rapida | ordenar por data, valor ou situacao quando o contrato suportar | M-03, M-08 | depende do endpoint (nao ha ordenacao configuravel hoje) | M1 | nao prometer ordenacao inexistente; validar contrato |
| I-18 | Deep links / app links | toque em notificacao ou link abre a venda/conta correspondente | M-17, transversal | esquema de URI + payload do push (novo) | M4 | exige validacao de permissao ao abrir |

### 3.3 Entrada e produtividade

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-19 | Leitor de codigo de barras/QR pela camera | icone de scan no campo de busca/produto; aponta a camera e retorna o produto | M-06, M-13, M-20 | `CameraView` (MAUI) + `GET /products?search=<codigo>` e `/products/{id}/barcodes` | M3 (contagem) / M4 (consulta) | permissao de camera (H-05); nao usar para venda |
| I-20 | Autopreenchimento de credenciais | gerenciador de senhas do aparelho preenche usuario e senha | M-01 | nativo (tipo de conteudo de senha) | M0 | nunca armazenar senha no app |
| I-21 | Teclados e mascaras adequadas | teclado numerico/decimal, moeda BRL e data `dd/MM/yyyy` nos campos de escrita | M-08, M-13, M-14, M-21 | local | M1 (formularios) / M3 (escrita) | formularios de escrita so entram em M3 |
| I-22 | Autocomplete de cliente e produto | digitar a partir de 2 letras e escolher na lista | M-03, M-13 | `GET /clients?search`, `GET /products?search` | M1/M3 | debounce e limite de resultados |
| I-23 | Ditado por voz na busca (opcional) | microfone no campo de busca | transversal | recurso do SO | M4 | conveniencia; nao essencial |

### 3.4 Visualizacao, feedback e compartilhamento

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-24 | Painel com cards e drill-down | tocar no card abre a lista ja filtrada (vendas de hoje, contas vencidas, caixa) | M-02 | agregacao de `/reports/sales/simplified`, `/reports/cash-difference`, `/shifts/open`, `/payables`, `/receivables` | M1 | indicadores exatos pendentes (H-04) |
| I-25 | Grafico simples com toque para detalhe | vendas por dia no periodo; tocar na barra filtra o dia | M-02, M-10 | `/reports/sales/simplified` | M2 | sem biblioteca pesada; respeitar H-04 |
| I-26 | Tema claro/escuro/sistema e alto contraste | seletor em preferencias do app | M-24 | local | M1 | sem alterar a identidade visual |
| I-27 | Acessibilidade de interacao | leitor de tela, fontes dinamicas, alvos >= 44dp, contraste, reduzir movimento | transversal | nativo | M0/M1 | criterio de aceite em toda tela |
| I-28 | Feedback tatil e microanimacoes | retorno tatil leve em acoes confirmadas; snackbar com acao "Ver" | transversal | local | M1 | nao depender so de cor ou som |
| I-29 | Confirmacao de acoes sensiveis | dialogo com resumo dos dados, confirmacao explicita e motivo em texto | M-13, M-14, M-21 | `POST /api/v1/sales/{saleId}/cancel` (campo `Reason`), `POST /inventory-counts/{countId}/cancel` | M3 | escrita bloqueada por gate |
| I-30 | Compartilhar e copiar | share sheet do SO para cupom textual (monospace) e copiar numero/chave | M-03, M-11 | `/sales/{saleId}/receipt` (texto) | M1 | sem PDF na primeira versao; evitar dado pessoal |
| I-31 | Modo somente leitura explicito | badge "Consulta" no topo e ausencia de botoes de escrita ate o gate | transversal | local | M0 | evita expectativa de venda no celular |

### 3.5 Notificacoes e supervisao

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-32 | Central de notificacoes in-app | sino com contador; lista lidos/nao lidos; toque abre o item | M-17 | **novo** (endpoint de notificacoes) | M4 | sem equivalente no legado |
| I-33 | Notificacoes push (opt-in) | consentimento por tipo; toque abre a tela (deep link) | M-17, I-18 | Firebase/APNs + servico de envio (**novo**) | M4 | H-07; consentimento e LGPD |
| I-34 | Preferencias de notificacao e horario silencioso | escolher tipos e janela de silencio | M-17, M-24 | local + backend (**novo**) | M4 | depende de I-33 |
| I-35 | Supervisao do PDV com atualizacao continua | status do operador, turno e caixa com "atualizado ha X" e pull-to-refresh | M-15 | `GET /api/v1/pdv/operator/status`, `/pdv/venda/{id}` (PDV API, `application=PDV`) | M2 | H-01 (token); tempo real exigiria SignalR (novo) |
| I-36 | Alertas de excecao no painel | badges nos cards (vencidas hoje, estoque negativo) que abrem a lista filtrada | M-02, M-05, M-08 | endpoints existentes | M1 | nao recalcular regra de negocio no app; usar o que a API retorna |

### 3.6 Conectividade e confiabilidade da interacao

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-37 | Banner de conexao e dados desatualizados | banner "sem conexao" e "dados de X min" quando exibe cache | M-18 | local | M4 | offline nao e premissa; cache somente leitura |
| I-38 | Erro orientado a acao | 401 re-login, 403 tag/area, 409 conflito de negocio, 503 banco indisponivel | transversal | contrato de erro atual | M0/M1 | mensagens em pt-BR |
| I-39 | Retry seguro somente em leitura | nova tentativa automatica com backoff para `GET`; escrita nunca repete sozinha | transversal | local | M1 | idempotencia de escrita continua fora do escopo |

### 3.7 Personalizacao

| ID | Recurso de interacao | Como o usuario interage | Vinculo | API/infra | Fase | Observacao / risco |
|---|---|---|---|---|---|---|
| I-40 | Tela inicial preferida | escolher Painel, Vendas ou Caixa como aba inicial | M-24 | local | M4 | preferencia local |
| I-41 | Filtros e visoes favoritas | salvar filtro com nome para reutilizar | M-24 | local | M4 | sem backend |
| I-42 | Atalhos do app e widgets (opcional) | toque longo no icone: Vendas de hoje, Contas a vencer, Caixa aberto; widget na tela inicial | M-24 | nativo; widget exige fonte de dados (**novo** se agregado no servidor) | M4 | avaliar esforco por plataforma (H-06) |

## 4. Prioridade recomendada (primeiro corte)

Ordem sugerida para validacao com o usuario:

1. **M0:** I-01, I-02 (biometria como desbloqueio), I-03, I-05, I-06, I-07, I-09, I-15, I-20, I-27, I-31, I-38.
2. **M1 (ganhos rapidos de consulta):** I-04, I-11, I-13, I-14, I-16, I-24, I-26, I-28, I-30, I-36.
3. **M1 (segunda onda):** I-10, I-12, I-17 (condicionado ao contrato), I-21, I-22.
4. **M2:** I-25, I-35.
5. **M3:** I-19 (somente contagem), I-29.
6. **M4:** I-02 (PIN), I-08, I-18, I-23, I-32, I-33, I-34, I-37, I-39, I-40, I-41, I-42.

## 5. Dependencias de contrato novo ou infraestrutura

| Interacao | Dependencia | Situacao |
|---|---|---|
| I-32, I-33, I-34 (notificacoes) | servico de notificacoes no backend + provedor push + consentimento | PENDENTE (H-07) |
| I-18 (deep links) | esquema de URI e payload com id/tipo; validacao de permissao | PENDENTE |
| I-10 (busca global) | sem bloqueio: agregacao no app; endpoint unificado e opcional | NAO BLOQUEIA M1 |
| I-35 (tempo real PDV) | polling manual no M2; SignalR/SSE somente se aprovado | PENDENTE |
| I-02, I-05 (sessao longa) | refresh token ou sessao configuravel | PENDENTE (H-02) |
| I-42 (widget) | fonte de dados agregada ou calculo local | PENDENTE |
| M-16 (aprovacoes/tarefas) | contrato de workflow/alcadas | PENDENTE (H-08) |

## 6. Criterios de aceite de interacao (propostos)

- Abrir o detalhe de uma venda a partir do painel em no maximo 3 toques.
- Toda tela tem estados documentados: carregando, vazio, erro com acao, 403 com area/tag.
- Todos os controles interativos tem rotulo acessivel e alvo de toque >= 44dp; contraste AA.
- Nenhuma escrita acessivel antes do gate de M3; botoes de escrita ausentes/desabilitados com motivo.
- 401 leva a re-login sem perder a tela de origem; 403 e 409 exibem mensagem em pt-BR.
- Nenhum dado sensivel (token, senha, CPF completo) em log, cache ou captura de tela.
- Swipe nunca executa acao destrutiva nem escrita.
- Tempo de resposta percebido: skeleton imediato e lista interativa em ate 2s em rede movel tipica (meta, nao garantia).

## 7. Fora de escopo

- Venda, pagamento, NFC-e, gaveta, balanca e impressao no celular.
- Escrita em cadastros (produtos, clientes, fornecedores, empresas, usuarios/perfis).
- Offline com fila de escrita.
- Recalculo de regras de negocio no aparelho (o app exibe o que a API devolve).
- Notificacoes ou aprovacoes antes de contrato/infraestrutura aprovados.

## 8. Hipotese e decisoes pendentes

| # | Ponto | Situacao |
|---|---|---|
| H-09 | Biometria na M0 ou somente na M4 | PENDENTE |
| H-10 | PIN local alem de biometria | PENDENTE |
| H-11 | Esquema de deep link e primeiro caso de uso (push x link compartilhado) | PENDENTE |
| H-12 | Notificacao in-app na primeira versao ou somente push | PENDENTE |
| H-13 | Widget/atalhos de app entram no escopo | PENDENTE |
| H-14 | Mascara de valores sensiveis ativa por padrao | PENDENTE |
| H-15 | Ordenacao configuravel nas listas exige mudanca de contrato | PENDENTE |

## 9. Documentos relacionados

- [PLANEJAMENTO_MOBILE.md](PLANEJAMENTO_MOBILE.md) — matriz M-01..M-24, fases M0-M4, requisitos transversais.
- [ARQUITETURA_MOBILE.md](ARQUITETURA_MOBILE.md) — tecnologia e escopo.
- [REQUISITOS_ARQUITETURAIS.md](REQUISITOS_ARQUITETURAIS.md) — RA-004.
- [../engenharia-reversa/STATUS_ANALISE.md](../engenharia-reversa/STATUS_ANALISE.md) — fatos do legado.
