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

Fundacao **M0** implementada (somente leitura, sem escrita e sem push/notificacoes):

- `src/Agilium.Mobile` — app .NET MAUI (`net9.0-android`): login Manager, selecao de empresa com busca e ultima empresa lembrada, sessao em `SecureStorage`, troca de empresa, logout com confirmacao, barra de abas por permissao (`TAG:1011`), tela de privacidade (`FLAG_SECURE`), modo somente leitura, acessibilidade base e tratamento 401/403/409/503.
- `src/Agilium.Mobile.Core` — servicos e ViewModels testaveis (AuthService, SessionService, JWT reader, mapeamento de erros pt-BR, handler Bearer com 401 -> re-login).
- `tests/Agilium.Mobile.Tests` — testes xUnit de servicos e ViewModels.

Validacao: `dotnet build src\Agilium.Mobile\Agilium.Mobile.csproj -f net9.0-android` e `dotnet test tests\Agilium.Mobile.Tests\Agilium.Mobile.Tests.csproj`.
Consultas (M1), supervisao PDV/relatorios (M2), escritas (M3) e extras (M4) permanecem pendentes conforme [docs/PLANEJAMENTO_MOBILE.md](docs/PLANEJAMENTO_MOBILE.md).
