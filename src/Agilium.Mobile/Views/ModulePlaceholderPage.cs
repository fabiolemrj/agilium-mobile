using Agilium.Mobile.Controls;

namespace Agilium.Mobile.Views;

/// <summary>
/// Paginas de aba ainda nao implementadas (fases M1/M2). Mantem a barra de abas (I-09) sem expor escrita.
/// </summary>
public abstract class ModulePlaceholderPage : ContentPage
{
    protected ModulePlaceholderPage(string title, string resourceId, string description)
    {
        Title = title;

        var stack = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 16
        };

        stack.Add(new ReadOnlyBadge());

        var card = new Border();
        card.SetDynamicResource(StyleProperty, "CardBorder");

        var cardContent = new VerticalStackLayout { Spacing = 8 };

        var heading = new Label
        {
            Text = title,
            FontFamily = "OpenSansSemibold",
            FontSize = 18
        };
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
        cardContent.Add(heading);

        cardContent.Add(new Label
        {
            Text = description,
            FontFamily = "OpenSansRegular",
            FontSize = 14
        });

        cardContent.Add(new Label
        {
            Text = $"{resourceId} · disponível na próxima fase",
            FontFamily = "OpenSansSemibold",
            FontSize = 12
        });

        card.Content = cardContent;
        stack.Add(card);

        Content = new ScrollView { Content = stack };
    }
}

public sealed class SalesModulePage : ModulePlaceholderPage
{
    public SalesModulePage()
        : base("Vendas", "M-03", "A consulta de vendas (lista, detalhe, itens, pagamentos, cupom e fiscal) será liberada na fase M1.")
    {
    }
}

public sealed class CashModulePage : ModulePlaceholderPage
{
    public CashModulePage()
        : base("Caixa", "M-04", "A consulta de turnos e caixas será liberada na fase M1.")
    {
    }
}

public sealed class FinanceModulePage : ModulePlaceholderPage
{
    public FinanceModulePage()
        : base("Financeiro", "M-08", "A consulta de contas a pagar e a receber será liberada na fase M1.")
    {
    }
}
