# Arquitetura do Agilium Mobile

## Tecnologia

- .NET MAUI
- Consumo das APIs publicadas
- Sem Docker

## Escopo planejado

Detalhamento, matriz de prioridades e fases em [PLANEJAMENTO_MOBILE.md](PLANEJAMENTO_MOBILE.md).
Recursos de interacao do usuario em [MOBILE_INTERACAO_USUARIO.md](MOBILE_INTERACAO_USUARIO.md).

| Prioridade | Recursos |
|---|---|
| ESSENCIAL (leitura) | login e empresa, painel, vendas, turnos/caixas, posicao de estoque, produtos, clientes, contas a pagar/receber, configuracoes |
| RECOMENDADO | relatorios, devolucoes/vouchers, compras, contagem de inventario (escrita), cancelamento de venda (escrita), supervisao do PDV, aprovacoes/tarefas (contrato novo), notificacoes push (infra nova) |
| OPCIONAL | offline somente leitura, biometria/PIN, leitor de codigo de barras, aprovacoes financeiras, cadastros auxiliares, perdas, preferencias locais |

## Recomendacao inicial

Tratar o Mobile como camada complementar de supervisao e consulta, nao como replica integral do Manager ou PDV. Escrita somente apos gates de coexistencia.

## Pendencias

- definir token unico ou um token por API (`MANAGER`/`PDV`);
- refresh token / sessao longa (hoje JWT de 15 min sem refresh);
- perfil de usuario autorizado;
- plataformas alvo (Android / iOS);
- offline, push, armazenamento seguro e endpoint por funcionalidade;
- confirmar que o mobile nao sera usado como PDV;
- confirmar se havera aprovacoes/tarefas (sem equivalente no legado).
