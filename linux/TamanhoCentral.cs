using Avalonia;
using Avalonia.Controls;

namespace Claudenete;

public partial class Central
{
    void LembrarJanela()
    {
        if (config.LarguraCentral is > 0 and < double.PositiveInfinity)
            Width = Math.Max(MinWidth, config.LarguraCentral.Value);
        if (config.AlturaCentral is > 0 and < double.PositiveInfinity)
            Height = Math.Max(MinHeight, config.AlturaCentral.Value);
        Size normal = new(Width, Height);
        Opened += (_, _) =>
        {
            var area = Tela.AreaDe(this, Tela.Onde(this));
            Width = Math.Clamp(Width, MinWidth, Math.Max(MinWidth, area.Width / RenderScaling));
            Height = Math.Clamp(Height, MinHeight, Math.Max(MinHeight, area.Height / RenderScaling - 40));
            AjustarLaterais();
        };
        SizeChanged += (_, e) =>
        {
            if (WindowState == WindowState.Normal && e.NewSize.Width >= MinWidth && e.NewSize.Height >= MinHeight)
                normal = e.NewSize;
        };
        Closed += (_, _) =>
        {
            if (!LembrarTamanho || (config.LarguraCentral, config.AlturaCentral) == (normal.Width, normal.Height)) return;
            config.LarguraCentral = normal.Width;
            config.AlturaCentral = normal.Height;
            config.SalvarEm(RaizTeste ?? Config.Pasta);
        };
    }
}
