#if LINUX
using Avalonia.Controls;
#else
using System.Windows;
using System.Windows.Controls;
#endif

namespace Claudenete;

public partial class Central
{
    static Func<int> Dias(Panel pai, int mascara)
    {
        var checks = Plano.Semana.Select((s, i) => ChaveUI(pai, s, (mascara & (1 << i)) != 0)).ToArray();
        return () => checks.Select((c, i) => c.IsChecked == true ? 1 << i : 0).Sum();
    }

    static Plano PlanoAtual(Registro r)
    {
        var a = r.Agenda!;
        if (a.Plano != null) return a.Plano;
        var modelo = a.Categoria switch
        {
            Categoria.Convite => Modelo.Daily, Categoria.Fechamento => Modelo.Fechamento,
            _ => Modelo.Aviso
        };
        var inicio = a.Quando.Date;
        if (a.Frequencia == Frequencia.Mensal && inicio.Day != a.Dia)
        {
            var anterior = inicio.AddMonths(-1);
            inicio = anterior.AddDays(a.Dia - anterior.Day);
        }
        return new(inicio, a.Frequencia) { Modelo = modelo };
    }

    Func<(Plano, TimeSpan)> EditorPlano(Compromisso? a, bool rito)
    {
        var inicio = a?.Quando ?? DateTime.Now.AddMinutes(30);
        var basePlano = a == null ? new Plano(inicio.Date, rito ? Frequencia.Diaria : Frequencia.Unica, 1, rito ? -1 : 0)
            : PlanoAtual(new(false, 0, "", "") { Agenda = a });
        var dia = basePlano.Inicio.Date;
        var fim = basePlano.Fim ?? (dia.Year == 9999 ? dia : dia.AddYears(1));
        pagina.Children.Add(Rotulo("Início, horário e repetição", 13));
        var seletores = Linha(pagina);
        Calendario(seletores, dia, valor => dia = valor);
        var hora = Relogio(seletores, inicio.TimeOfDay, "Aviso");
        int indice = basePlano switch
        {
            { Unidade: Frequencia.Unica } => 0,
            { Dias: -1 } => 2,
            { Unidade: Frequencia.Semanal, Intervalo: 2, Dias: 0 } => 4,
            { Intervalo: > 1 } or { Dias: > 0 } => 6,
            { Unidade: Frequencia.Diaria } => 1,
            { Unidade: Frequencia.Semanal } => 3,
            _ => 5
        };
        var frequencia = Caixa(seletores, ["Uma vez", "Todos os dias", "Dias de trabalho", "Semanal", "A cada 2 semanas", "Mensal", "Personalizada"], indice, 178);
        var ajuste = Linha(pagina);
        ajuste.Children.Add(Rotulo("Repetir a cada  "));
        var numero = Caixa(ajuste, Enumerable.Range(1, 365).Select(i => i.ToString()).ToArray(), basePlano.Intervalo - 1, 88);
        var unidade = Caixa(ajuste, ["dias", "semanas", "meses"], (int)basePlano.Unidade - 1, 130);
        var semana = Linha(pagina);
        var mascara = Dias(semana, basePlano.Dias > 0 ? basePlano.Dias : 0);
        var termino = Linha(pagina);
        var limitar = ChaveUI(termino, "Termina em", basePlano.Fim.HasValue);
#if !LINUX
        limitar.Style = (Style)PainelAgentes.FindResource("Interruptor");
#endif
        var dataFim = new WrapPanel();
        termino.Children.Add(dataFim);
        Calendario(dataFim, fim, valor => fim = valor);
        void Mostrar()
        {
            Visivel(ajuste, frequencia.SelectedIndex == 6);
            Visivel(semana, frequencia.SelectedIndex == 6 && unidade.SelectedIndex == 1);
            Visivel(termino, frequencia.SelectedIndex > 0);
            Visivel(dataFim, limitar.IsChecked == true);
        }
        limitar.Click += (_, _) => Mostrar();
        unidade.SelectionChanged += (_, _) => Mostrar();
        frequencia.SelectionChanged += (_, _) => Mostrar();
        Mostrar();
        return () =>
        {
            int i = frequencia.SelectedIndex;
            var tipo = i switch { 0 => Frequencia.Unica, 1 or 2 => Frequencia.Diaria, 3 or 4 => Frequencia.Semanal,
                5 => Frequencia.Mensal, _ => (Frequencia)(unidade.SelectedIndex + 1) };
            int dias = i == 2 ? -1 : i == 6 && tipo == Frequencia.Semanal ? mascara() : 0;
            return (new Plano(dia, tipo, i == 4 ? 2 : i == 6 ? numero.SelectedIndex + 1 : 1, dias,
                i > 0 && limitar.IsChecked == true ? fim : null), hora());
        };
    }
}
