# Agilium Mobile

Repositório planejado para o aplicativo complementar Agilium Mobile em .NET MAUI.

O Mobile não será executado em Docker e deverá consumir as APIs públicas.

## Documentacao de planejamento

- [Planejamento de recursos](docs/PLANEJAMENTO_MOBILE.md) — matriz de recursos, prioridades, fases e pendencias.
- [Arquitetura do Agilium Mobile](docs/ARQUITETURA_MOBILE.md) — tecnologia e escopo.
- [Recursos de interacao do usuario](docs/MOBILE_INTERACAO_USUARIO.md) — catalogo I-01..I-42, prioridade por fase, dependencias e criterios de aceite.
- [Prompt de implementacao do Mobile](docs/PROMPT_IMPLEMENTACAO_MOBILE.md) — handoff completo para implementar o app em outra maquina (ambiente, contratos das APIs, fases, validacao).

## Posicionamento

Camada complementar de **supervisao e consulta** (somente leitura por padrao), nao uma replica integral do Manager nem substituto do PDV.

## Recursos planejados

| Prioridade | Recursos |
|---|---|
| ESSENCIAL (leitura) | login e empresa, painel, vendas, turnos/caixas, posicao de estoque, produtos, clientes, contas a pagar/receber, configuracoes |
| RECOMENDADO | relatorios, devolucoes/vouchers, compras, supervisao do PDV; contagem de inventario e cancelamento de venda como escritas condicionadas a gate; aprovacoes/tarefas e notificacoes push como contratos novos |
| OPCIONAL | offline somente leitura, biometria/PIN, leitor de codigo de barras, aprovacoes financeiras, cadastros auxiliares, perdas, preferencias locais |

Detalhes em [docs/PLANEJAMENTO_MOBILE.md](docs/PLANEJAMENTO_MOBILE.md).

## Fora de escopo

Venda, pagamento, NFC-e, gaveta, balanca e impressao no celular; manutencao completa de cadastros; administracao de usuarios/perfis com escrita.

## Estado

Apenas planejamento nesta fase: nenhum projeto MAUI, tela ou codigo de implementacao foi criado.
