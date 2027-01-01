using System.Globalization;
#if LINUX
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using FontWeights = Avalonia.Media.FontWeight;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
#endif

namespace Claudenete;

public partial class Central
{
#if LINUX
    internal static readonly CultureInfo Brasil = DatasBrasileiras();

    static CultureInfo DatasBrasileiras()
    {
        var cultura = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        var datas = cultura.DateTimeFormat;
        datas.DayNames = ["domingo", "segunda-feira", "terça-feira", "quarta-feira", "quinta-feira", "sexta-feira", "sábado"];
        datas.MonthNames = datas.MonthGenitiveNames = ["janeiro", "fevereiro", "março", "abril", "maio", "junho",
            "julho", "agosto", "setembro", "outubro", "novembro", "dezembro", ""];
        datas.ShortDatePattern = "dd/MM/yyyy";
        datas.ShortTimePattern = "HH:mm";
        cultura.NumberFormat.NumberDecimalSeparator = ",";
        cultura.NumberFormat.NumberGroupSeparator = ".";
        return CultureInfo.ReadOnly(cultura);
    }

    static void Dica(Control item, string texto) => ToolTip.SetTip(item, texto);
#else
    internal static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    static void Dica(Control item, string texto) => item.ToolTip = texto;
#endif
    static string DataAmigavel(DateTime dia)
    {
        var nome = dia.Date == DateTime.Today ? "Hoje" : dia.Date == DateTime.Today.AddDays(-1) ? "Ontem" :
            dia.Date == DateTime.Today.AddDays(1) ? "Amanhã" : Brasil.TextInfo.ToTitleCase(dia.ToString("dddd", Brasil));
        return nome + dia.ToString(" · d 'de' MMMM 'de' yyyy", Brasil);
    }

    static Border MolduraAgenda(StackPanel conteudo) => new()
    {
        Background = Fundo, BorderBrush = new SolidColorBrush(Color.FromRgb(46, 86, 92)),
        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(15),
        Margin = new Thickness(2, 7, 9, 6), Padding = new Thickness(16, 12, 16, 12),
#if LINUX
        BoxShadow = BoxShadows.Parse("0 3 8 #38000000"),
#else
        Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 3, Opacity = .22 },
#endif
        Child = conteudo
    };

    static StackPanel CartaoAgenda(Panel pai)
    {
        var conteudo = new StackPanel();
        pai.Children.Add(MolduraAgenda(conteudo));
        return conteudo;
    }

    static Func<TimeSpan> Relogio(Panel pai, TimeSpan valor, string nome)
    {
        string[] Numeros(int n) => Enumerable.Range(0, n).Select(i => i.ToString("00")).ToArray();
        var grupo = new StackPanel { Orientation = Orientation.Horizontal };
        pai.Children.Add(grupo);
        var horas = Caixa(grupo, Numeros(24), valor.Hours, 72);
        var separador = Rotulo(":", 17, true);
        separador.Margin = new Thickness(0, 7, 7, 0);
        grupo.Children.Add(separador);
        var minutos = Caixa(grupo, Numeros(60), valor.Minutes, 72);
        AutomationProperties.SetName(horas, nome + " · hora");
        AutomationProperties.SetName(minutos, nome + " · minuto");
        return () => new TimeSpan(horas.SelectedIndex, minutos.SelectedIndex, 0);
    }

    void Calendario(Panel pai, DateTime data, Action<DateTime> escolher, Func<DateTime, bool>? ocorre = null, HashSet<DateTime>? registros = null)
    {
        var corpo = new StackPanel { Width = 292 };
        var borda = MolduraAgenda(corpo);
        borda.Margin = new Thickness(8);
#if LINUX
        var popup = new Popup { Placement = PlacementMode.Bottom, IsLightDismissEnabled = true, Child = borda };
#else
        var popup = new Popup { AllowsTransparency = true, Placement = PlacementMode.Bottom,
            StaysOpen = false, Child = borda, PopupAnimation = PopupAnimation.Fade };
#endif
        var botao = Botao(pai, DataAmigavel(data) + "   ▾", () => popup.IsOpen = true);
        botao.FontWeight = FontWeights.SemiBold;
        Dica(botao, "Escolher data");
        popup.PlacementTarget = botao;
        pai.Children.Add(popup);
        botao.Unloaded += (_, _) => popup.IsOpen = false;
        var cabecalho = Linha(corpo);
        var mes = new DateTime(data.Year, data.Month, 1);
        var grade = new UniformGrid { Columns = 7 };
        corpo.Children.Add(grade);
        Button anterior = null!, proximo = null!;
        TextBlock nome = null!;
        anterior = Botao(cabecalho, "‹", () => Mostrar(mes.AddMonths(-1)));
        nome = Rotulo("", 16);
        nome.Width = 200;
        nome.TextAlignment = TextAlignment.Center;
        nome.Margin = new Thickness(0, 8, 0, 0);
        cabecalho.Children.Add(nome);
        proximo = Botao(cabecalho, "›", () => Mostrar(mes.AddMonths(1)));
        void Selecionar(DateTime dia)
        {
            popup.IsOpen = false;
            data = dia;
            botao.Content = DataAmigavel(data) + "   ▾";
            escolher(data);
        }
        void Mostrar(DateTime inicio)
        {
            mes = inicio;
            nome.Text = Brasil.TextInfo.ToTitleCase(mes.ToString("MMMM yyyy", Brasil));
            anterior.IsEnabled = mes.Year > 1 || mes.Month > 1;
            proximo.IsEnabled = mes.Year < 9999 || mes.Month < 12;
            grade.Children.Clear();
            foreach (string dia in new[] { "D", "S", "T", "Q", "Q", "S", "S" })
            {
                var letra = Rotulo(dia, 12, true);
                letra.TextAlignment = TextAlignment.Center;
                grade.Children.Add(letra);
            }
            for (int i = 0; i < (int)mes.DayOfWeek; i++) grade.Children.Add(new Border());
            for (int i = 0; i < DateTime.DaysInMonth(mes.Year, mes.Month); i++)
            {
                var dia = mes.AddDays(i);
                bool selecionado = dia == data.Date;
                var b = Botao(grade, dia.Day.ToString(), () => Selecionar(dia), selecionado);
                b.Padding = new Thickness(0, 7, 0, 7);
                b.Margin = new Thickness(2);
                b.HorizontalAlignment = HorizontalAlignment.Stretch;
                if (!selecionado) b.Background = Brushes.Transparent;
                if (dia == DateTime.Today && !selecionado) b.Foreground = Destaque;
                bool salvo = registros?.Contains(dia) == true;
                b.IsEnabled = Permitido(dia);
                if (!b.IsEnabled) b.Foreground = Brushes.SlateGray;
                if (salvo)
                {
                    b.FontWeight = FontWeights.Bold;
                    Dica(b, "Com registro");
                    if (!selecionado) b.Background = new SolidColorBrush(Color.FromRgb(36, 105, 109));
                }
                AutomationProperties.SetName(b, DataAmigavel(dia));
            }
        }
        bool Permitido(DateTime dia) => ocorre == null || ocorre(dia) || registros?.Contains(dia) == true;
        var hoje = Botao(Linha(corpo), "Hoje", () => Selecionar(DateTime.Today));
        popup.Opened += (_, _) =>
        {
            hoje.IsEnabled = Permitido(DateTime.Today);
            Mostrar(new DateTime(data.Year, data.Month, 1));
        };
    }
}
