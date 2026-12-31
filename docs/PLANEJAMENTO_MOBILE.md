# Planejamento de recursos do Agilium Mobile (MAUI)

Documento de planejamento. Nenhum codigo, tela ou projeto MAUI foi criado nesta etapa.
Complementa [ARQUITETURA_MOBILE.md](ARQUITETURA_MOBILE.md) e [VISAO_GERAL.md](VISAO_GERAL.md).

## 1. Posicionamento

| Tipo | Conteudo |
|---|---|
| FATO DO LEGADO | Nao existe aplicativo movel no legado: Manager (`agilium_manager.dpr`) e PDV (`agilium_pdv.dpr`) sao executaveis Delphi para desktop com DBExpress. Nenhuma tela, tabela ou endpoint de mobile foi localizado na engenharia reversa. |
| REQUISITO NOVO | RA-004 (`REQUISITOS_ARQUITETURAIS.md`): Mobile MAUI independente, em `C:\Agilium.Mobile`, fora da raiz Delphi, sem Docker, consumindo as APIs publicadas (`Agilium Manager API` e `Agilium PDV API`). |
| DECISAO ARQUITETURAL | Mobile e camada **complementar de supervisao e consulta**; nao e replica integral do Manager nem substituto do PDV. Escrita apenas em recursos explicitamente aprovados e depois dos gates de coexistencia. |

## 2. Principios

1. **Somente leitura por padrao.** Todo recurso nasce em consulta; escrita (cancelar venda, aprovar, contabilizar) so entra depois de gate e aprovacao.
2. **Nao duplicar o PDV.** Venda, pagamento, NFC-e, gaveta, balanca e impressao continuam no PDV desktop/web.
3. **Autenticacao e permissoes herdadas.** O app usa o JWT emitido pelo login por `application` (`MANAGER` ou `PDV`) e respeita as mesmas tags (`permission`) por perfil usadas no Manager/PDV web.
4. **Multiempresa visivel.** Toda chamada carrega `company_id` do JWT; o app mostra a empresa ativa e permite troca apenas entre as empresas autorizadas do usuario.
5. **Sem segredos no aparelho.** Token em armazenamento seguro do sistema; nunca senha persistida.
6. **Offline nao e premissa.** Leitura em cache somente como opcional futuro.

## 3. Perfis de usuario (hipotese a confirmar)

| Perfil | Objetivo no mobile | Recursos tipicos |
|---|---|---|
| Gestor / dono | Acompanhar operacao fora da loja | Painel, vendas, caixa, estoque, contas a pagar/receber |
| Supervisor | Conferir turno, caixa e vendas do dia | Painel, vendas, turnos/caixa, cancelamentos, PDV |
| Financeiro | Ver vencimentos e situacao | Contas a pagar/receber, relatorios de caixa |
| Administrador | Suporte e aprovacoes | Usuarios/perfis (leitura), configuracoes, aprovacoes |

## 4. Matriz de recursos por prioridade

Prioridade: **ESSENCIAL** (primeira entrega), **RECOMENDADO** (depois), **OPCIONAL** (avaliar).
Estado da API = contrato existente hoje nas APIs .NET (sem alterar codigo nesta etapa).

### 4.1 ESSENCIAL

| ID | Recurso | API disponivel hoje | Escrita | Estado | Pendencias / riscos |
|---|---|---|---|---|---|
| M-01 | Login, selecao de empresa e sessao | `GET /api/v1/auth/companies`, `POST /api/v1/auth/login` (Manager); `POST /api/v1/auth/login` (PDV) | nao | API existente | JWT expira em `Jwt:ExpiryMinutes` (padrao 15 min) e nao ha refresh token — prever re-login/biometria; emissao real ainda bloqueada ate homologacao |
| M-02 | Painel (dashboard) | agregacao de `GET /api/v1/reports/sales/simplified`, `GET /api/v1/reports/cash-difference`, `GET /api/v1/shifts/open`, `GET /api/v1/payables`, `GET /api/v1/receivables` | nao | API existente (agregacao no app) | definir indicadores exatos do painel; sem endpoint dedicado de dashboard |
| M-03 | Vendas (lista e detalhe) | `GET /api/v1/sales`, `/sales/{saleId}`, `/items`, `/payments`, `/receipt`, `/fiscal` | nao | API existente | o cupom (`/receipt`) e texto do legado; exibir como texto/monospace |
| M-04 | Turnos e caixas (leitura) | `GET /api/v1/shifts`, `/shifts/open`, `/api/v1/cash-registers`, `/{id}`, `/movements`, `/coins`, `/sales` | nao | API existente | confirmar visao por operador vs por empresa |
| M-05 | Posicao de estoque | `GET /api/v1/reports/stock-position` e `GET /api/v1/inventory`, `/{stockId}/products`, `movements`, `composition` | nao | API existente | produtos com saldo minimo/negativo dependem de regra de negocio |
| M-06 | Produtos (consulta) | `GET /api/v1/products`, `/products/{productId}`, `/barcodes`, `/price-history`, `/stock-movements`, `/photos` | nao | API existente | imagens (`/photos`) exigem cuidado com cache e trafego |
| M-07 | Clientes (consulta) | `GET /api/v1/clients`, `/clients/{clientId}` | nao | API existente | dado pessoal (LGPD): minimizar campos exibidos |
| M-08 | Contas a pagar / receber (consulta) | `GET /api/v1/payables`, `/receivables` (resumo, filtros de situacao e vencimento) | nao | API existente | exibir vencidas/hoje como destaque |
| M-09 | Configuracoes (consulta) | `GET /api/v1/settings` (`TAG:1015`) | nao | API existente | somente leitura, como no Manager web |

### 4.2 RECOMENDADO

| ID | Recurso | API disponivel hoje | Escrita | Estado | Pendencias / riscos |
|---|---|---|---|---|---|
| M-10 | Relatorios gerenciais | `GET /api/v1/reports/sales/simplified`, `/sales/detailed`, `/cash-difference`, `/stock-position` | nao | API existente | exportacao/PDF fora do escopo inicial |
| M-11 | Devolucoes e vouchers (consulta) | `GET /api/v1/returns`, `/vouchers`, `/{id}/coupon` | nao | API existente | — |
| M-12 | Compras (consulta) | `GET /api/v1/purchases`, `/{purchaseId}`, `/items`, `/fiscal` | nao | API existente | — |
| M-13 | Contagem de inventario no aparelho | `GET/POST/PUT /api/v1/inventory-counts`, `/{countId}/items`, `/start`, `/finish`, `/cancel`, `/refresh-stock`, `/lookups` | **sim** | API existente | escrita exige gate de coexistencia e definicao de proprietario de escrita em `inventario`/`inventario_item`; avaliar uso com leitor de codigo de barras |
| M-14 | Cancelamento de venda | `POST /api/v1/sales/{saleId}/cancel` | **sim** | API existente | depende de `TAG` de cancelamento e do gate de escrita concorrente com o Delphi; exigir confirmacao e motivo |
| M-15 | Supervisao do PDV | `GET /api/v1/pdv/operator/status`, `GET /api/v1/pdv/venda/{saleId}`, `/venda/numero/{number}`, `/venda/lookups` (PDV API) | nao | API existente | exige token com `application=PDV` e tags 2134–2139; decisao pendente: um login por aplicacao ou token unico |
| M-16 | Aprovacoes e tarefas | **nao existe** endpoint no Manager nem no PDV | sim | hipotese | exige contrato novo (dominio de workflow/alcadas); nao ha area equivalente no legado |
| M-17 | Notificacoes (push) | **nao existe** infraestrutura | nao | hipotese | exige Firebase/APNs ou equivalente e servico de envio no backend; decidir provedor e consentimento |

### 4.3 OPCIONAL

| ID | Recurso | Comentario |
|---|---|---|
| M-18 | Modo offline (cache somente leitura) | cache local com expiracao; nunca fila de escrita; requer politica de dados sensiveis |
| M-19 | Biometria / PIN de desbloqueio | apoia o JWT de 15 min; requer armazenamento seguro |
| M-20 | Leitor de codigo de barras | atende M-06 e M-13; camera (MAUI `CameraView`) |
| M-21 | Aprovacoes financeiras (consolidar/desconsolidar/parcelar) | `POST /api/v1/payables/{id}/consolidate` e equivalentes em `receivables` (`reopen`, `installments`); escrita sensivel |
| M-22 | Cadastros auxiliares (funcionarios, moedas, unidades, perfis, usuarios) | leitura existente; manter fora da primeira versao |
| M-23 | Perdas | `GET /api/v1/losses`; leitura existente |
| M-24 | Preferencias do app (tema, empresa ativa) | local, sem backend |

## 5. Fases propostas

```mermaid
flowchart LR
    M0["M0 Fundacao:<br/>shell MAUI, login, empresa,\narmazenamento seguro, navegacao"] --> M1["M1 Consultas essenciais:\nM-02..M-09"]
    M1 --> M2["M2 Supervisao PDV e relatorios:\nM-10..M-12, M-15"]
    M2 --> M3["M3 Escritas aprovadas:\nM-13, M-14, M-21"]
    M3 --> M4["M4 Extras:\nM-16, M-17, M-18..M-24"]
```

| Fase | Entrega | Criterio de saida |
|---|---|---|
| M0 | Projeto MAUI, shell/navegacao, login Manager, selecao de empresa, armazenamento seguro do token, tratamento de 401/403 | login com usuario real homologado e token expirado trata re-login |
| M1 | M-01..M-09 (todos somente leitura) | paridade de consulta com Manager web nas mesmas tags |
| M2 | M-10..M-12 e M-15 (supervisao do PDV) | token PDV emitido e status do operador/turno/encaixe conferidos |
| M3 | M-13, M-14, M-21 | gates de escrita concorrente com o Delphi aprovados |
| M4 | M-16..M-24 | contrato de aprovacoes/push aprovado e infraestrutura definida |

## 6. Requisitos transversais

- **Autenticacao:** `POST /api/v1/auth/login` com `application`, `userName`, `password`, `companyId`; JWT HMAC-SHA256 com expiry configuravel (padrao 15 min). Claims usadas: `sub`, `company_id`, `application`, `permission`.
- **PDV X Manager:** o PDV API exige `application=PDV`; o Manager exige `application=MANAGER` (implied). Definir se o app guarda dois tokens (um por API) ou se havera emissao cruzada.
- **Armazenamento seguro:** usar `SecureStorage` do MAUI para o token; nunca guardar senha.
- **Comunicacao:** sempre HTTPS em producao; `GET /api/v1/auth/companies` e pre-autenticacao e expoe IDs/nomes (restringir a HTTPS).
- **Tratamento de erro:** padronizar 401 (re-login), 403 (sem permissao — mostrar tag/area), 503 (banco legado indisponivel), 409 (conflito de negocio).
- **Empresa:** ID e `Int64` serializado como texto na listagem; nao perder precisao no cliente MAUI.
- **Distribuicao:** sem Docker (RA-004); build MAUI por plataforma (Android prioritario; iOS condicionado a ambiente).
- **Observabilidade:** registrar falhas sem dados sensiveis (sem CPF, sem token, sem senha).

## 7. Fora de escopo

- Venda, pagamento, NFC-e, cancelamento de NFC-e, gaveta, balanca e impressao termica no celular (permanecem no PDV).
- Manutencao completa de cadastros (produtos, clientes, fornecedores, empresas) como no Manager web.
- Administracao de usuarios/perfis/permissoes com escrita.
- Criptografia/assinatura fiscal e qualquer integracao local de perifericos (RA-012 continua pendente e e do PDV web, nao do mobile).

## 8. Dependencias e bloqueios

1. Emissao real de JWT homologada com usuario/empresa/licenca (hoje bloqueada por decisao de seguranca).
2. Politica definitiva de tags (a leitura usa `TAG:1011` interina; escrita usa tags legadas).
3. Conta de banco tecnica de privilegio minimo antes de qualquer leitura em producao.
4. Gates de escrita concorrente com o Delphi para M-13, M-14 e M-21.
5. Contrato novo de aprovacoes/tarefas (M-16) e infraestrutura de push (M-17).
6. Confirmacao de que o mobile nao sera usado como PDV.

## 9. Hipotese e decisoes pendentes

| # | Ponto | Situacao |
|---|---|---|
| H-01 | Um token por API (`MANAGER` e `PDV`) ou token unico | PENDENTE |
| H-02 | Refresh token / sessao longa no mobile | PENDENTE (hoje: 15 min, sem refresh) |
| H-03 | Perfis autorizados a usar o app | PENDENTE |
| H-04 | Indicadores exatos do painel | PENDENTE |
| H-05 | Uso de camera/offline na primeira versao | PENDENTE |
| H-06 | Plataformas alvo (Android apenas ou Android + iOS) | PENDENTE |
| H-07 | Provedor de push e evento que notifica | PENDENTE |
| H-08 | Havera aprovacoes no mobile (M-16) | PENDENTE |

## 10. Mapa rapido recurso x API

| Recurso | Endpoint principal | API | Requer |
|---|---|---|---|
| Login Manager | `POST /api/v1/auth/login` | Manager | — |
| Empresas | `GET /api/v1/auth/companies` | Manager | — |
| Vendas | `GET /api/v1/sales` | Manager | `TAG` de visualizacao de vendas |
| Detalhe/cupom | `GET /api/v1/sales/{id}`, `/receipt`, `/fiscal` | Manager | idem |
| Turnos | `GET /api/v1/shifts`, `/shifts/open` | Manager | `TAG` de caixa/turno |
| Caixas | `GET /api/v1/cash-registers` | Manager | `TAG` de caixa |
| Estoque | `GET /api/v1/reports/stock-position`, `/inventory` | Manager | `TAG` de estoque |
| Produtos | `GET /api/v1/products` | Manager | `TAG` de produtos |
| Clientes | `GET /api/v1/clients` | Manager | `TAG` de clientes |
| Financeiro | `GET /api/v1/payables`, `/receivables` | Manager | `TAG` de financeiro |
| Configuracoes | `GET /api/v1/settings` | Manager | `TAG:1015` |
| PDV operador | `GET /api/v1/pdv/operator/status` | PDV | `application=PDV` + 2134–2139 |
| Venda PDV | `GET /api/v1/pdv/venda/{id}` | PDV | `application=PDV` + tags de venda |

## 11. Interacao do usuario

Catalogo de recursos de interacao (`I-01`..`I-42`), prioridade por fase e dependencias em [MOBILE_INTERACAO_USUARIO.md](MOBILE_INTERACAO_USUARIO.md). Prompt de implementacao para outra maquina em [PROMPT_IMPLEMENTACAO_MOBILE.md](PROMPT_IMPLEMENTACAO_MOBILE.md). Destaques por fase:

- **M0:** selecao de empresa com busca, biometria de desbloqueio, tela de privacidade, aviso de sessao, troca de empresa, barra de abas, estados de carregando/vazio/erro, modo somente leitura, tratamento 401/403/409/503.
- **M1:** pesquisa global, filtros em chips, pull-to-refresh, rolagem infinita, mascara de valores, tema claro/escuro, acessibilidade, compartilhar/copiar, cards com drill-down.
- **M2:** graficos simples e supervisao do PDV com atualizacao manual.
- **M3:** confirmacao de escrita com motivo e leitor de codigo de barras na contagem de inventario.
- **M4:** deep links, notificacoes (in-app e push), preferencias, offline com aviso, atalhos e widgets.
