namespace Claudenete;

/// <summary>O que aparece num quadro. As sequências que trazem as próprias caras ignoram a Cara.</summary>
public readonly record struct Cena(string Sequencia, int Quadro, string Cara);

/// <summary>Escolhe cada quadro dela: a sequência certa para a cara, a piscada e, de vez em quando, uma parada.
/// Não conhece janela nem relógio: a hora vem de fora.</summary>
public class Atuacao
{
    /// <summary>Quadros de uma volta. As sequências respiram juntas, então trocar no meio, sem voltar ao começo, não dá salto.</summary>
    public const int Volta = 48;
    /// <summary>Como a think, trabalha no notebook, mas de vez em quando se inclina, tensiona os ombros e torce a boca para um canto.</summary>
    public const string Concentrada = "concentrada";
    /// <summary>Sorriso aberto e olhos de ^^: já fechados, então não pisca.</summary>
    public const string Radiante = "radiante";
    const string Cafe = "cafe", Celular = "celular", Bocejo = "bocejar", Dormindo = "cochilando", Esforco = "esforco", TocToc = "toctoc";
    const string Deitando = "adormecer", Deitado = "dormindo";
    bool levantando;
    Avatar personagem = Catalogo.Todos[0];
    public Avatar Personagem
    {
        get => personagem;
        set
        {
            if (personagem == value) return;
            if (parada is Deitando or Deitado && !value.Deita ||
                parada != null && personagem.Tedio.Contains(parada) && !value.Tedio.Contains(parada))
                (parada, levantando) = (null, false);
            personagem = value;
            feitas = 0;
        }
    }

    /// <summary>As paradas só entram no quadro 0, a cada 4 segundos: com 8, a primeira vem uns 10 segundos depois.</summary>
    static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(8);

    // Quadros da sequência do celular (animar.py): lendo é uma volta fechada, que repete; depois ela guarda.
    // A do esforço repete no mesmo pedaço, e ela torce a boca do Torceu ao Soltou.
    const int Pegou = 8, Lendo = 24, Leu = 72, Guardando = 77, Guardou = 87, FimDoCelular = 96;
    const int Torceu = 10, Soltou = 82;
    // Na do café a caneca tapa a boca do Bebe ao Bebeu, e ela saboreia até o Saboreou.
    const int Bebe = 20, Bebeu = 46, Suspirou = 57, Saboreou = 71;
    /// <summary>O quadro da primeira batida na tela: igual em personagem/busto/toctoc.py. A segunda vem no mesmo som.</summary>
    public const int Batida = 8;
    const int PorSegundo = 12;
    const int EntreCafes = 30 * PorSegundo;
    const int UmRisoEmCada = 4; // voltas, em média

    readonly Random sorte;
    readonly Piscada piscada;
    string cara = "neutral";
    bool ociosa;
    string? parada;
    int naParada, feitas; // em que quadro da parada está; quantas já fez neste tédio
    int ateOCafe = EntreCafes; // quadros de trabalho que faltam: a conta para quando ela para, então tarefa curta também soma
    int voltas, folga; // voltas que ainda segura o esforço; voltas que ainda digita solta
    bool termina, comPressa, riso, sono; // sono: falta bocejar antes de dormir
    bool vaiBater, devendo; // vaiBater: falta começar o toc-toc; devendo: o som dele ainda não saiu
    DateTime? desde;
    int quadro = -1;

    public Atuacao(Random? sorte = null)
    {
        this.sorte = sorte ?? Random.Shared;
        piscada = new Piscada(this.sorte);
    }

    /// <summary>As paradas só começam com ela ociosa. Um pedido corta a parada na hora, mas com o celular na mão ela
    /// guarda antes, em menos de um segundo. Para cochilar, termina o que estava fazendo e boceja.</summary>
    public void Pedir(string cara, bool ociosa)
    {
        if ((this.cara, this.ociosa) == (cara, ociosa)) return;
        if (parada == Cafe && naParada < Bebeu) ateOCafe = 8 * PorSegundo; // ficou sem o gole: tenta de novo logo
        if (parada is Esforco or Cafe) parada = null;
        if (this.ociosa != ociosa) (desde, feitas) = (null, 0);
        if (this.cara != cara) sono = cara == Dormindo && parada is not (Deitando or Deitado);
        (this.cara, this.ociosa, folga) = (cara, ociosa, 0);
        vaiBater = false; // mudou de assunto antes de bater: fica só o som
        if (parada is Deitando or Deitado)
        {
            if (cara != Dormindo) Largar();
            return;
        }
        if (ociosa || parada is null) return;
        if (cara == Dormindo) termina = true;
        else Largar();
    }

    /// <summary>Corta a parada. Com o celular na mão, guarda antes, a não ser que esteja sendo chacoalhada.</summary>
    void Largar()
    {
        if (parada is Deitando or Deitado)
        {
            if (cara == "tonta") (parada, levantando) = (null, false);
            else if (!levantando)
            {
                // Avancar já desconta dois no primeiro quadro da volta.
                naParada = (parada == Deitado ? 11 : naParada) + 2;
                (parada, levantando) = (Deitando, true);
            }
            return;
        }
        if (parada != Celular || cara == "tonta" || naParada is < Pegou or >= Guardou) (parada, comPressa) = (null, false);
        else
        {
            comPressa = true;
            if (naParada < Guardando) (naParada, quadro) = (Guardando - 1, (Guardando - 1) % Volta);
        }
    }

    /// <summary>Ela bate na tela por dentro, já: só espera guardar o celular ou levantar.</summary>
    public void Bater()
    {
        (vaiBater, devendo) = (cara != "tonta", true);
        if (parada is not null) Largar();
    }

    /// <summary>Verdadeiro no quadro em que o som do toc-toc deve sair. Se cortarem o toc-toc antes, sai no corte:
    /// o aviso nunca se perde.</summary>
    public bool Bateu { get; private set; }

    /// <summary>Chamar uma vez por quadro. Falando, ela não começa a tomar café: a caneca taparia a boca.</summary>
    public Cena Passar(DateTime agora, bool falando = false)
    {
        quadro = (quadro + 1) % Volta;
        if (parada is not null) Avancar();
        if (parada is null && vaiBater) (parada, naParada, quadro, vaiBater) = (TocToc, 0, 0, false);
        Bateu = devendo && !vaiBater && (parada != TocToc || naParada == Batida);
        if (Bateu) devendo = false;
        if (parada is null && sono && quadro == 0) (parada, naParada, sono) = (Bocejo, 0, false);
        if (parada is null && personagem.Deita && cara == Dormindo && quadro == 0)
            (parada, naParada) = (Deitando, 0);
        if (parada is Deitando or Deitado) return new(parada, naParada, Dormindo);
        if (parada is null && ociosa) Entediar(agora); // elas começam e terminam iguais ao quadro 0 da parada normal
        var trabalhando = cara is "think" or Concentrada;
        if (trabalhando) ateOCafe--;
        if (parada is null && trabalhando && !falando && quadro == 0 && ateOCafe <= 0)
            (parada, naParada, termina, ateOCafe) = (Cafe, 0, true, EntreCafes);
        if (parada is null && cara == Concentrada && quadro == 0 && ateOCafe >= FimDoCelular && --folga < 0) // só se couber antes do café
            (parada, naParada, termina, voltas) = (Esforco, 0, false, sorte.Next(1, 4));
        if (parada == Esforco) return new(Esforco, naParada, cara + Boca() + Piscar(agora));
        if (parada == Cafe) return new(Cafe, naParada, CaraDoCafe(agora));
        if (parada == TocToc) return new(TocToc, naParada, cara == Dormindo ? "neutral" : cara == Radiante ? cara : cara + Piscar(agora));
        if (parada is not null) return new(parada, naParada, riso ? "celular_riso" : "celular"); // só vale nos quadros sem cara própria
        return (sono ? "neutral" : cara) switch
        {
            "tonta" => new("tonta", quadro, cara),
            Dormindo or Radiante => new("parada", quadro, cara),
            var acordada => new(trabalhando ? "notebook" : "parada", quadro, acordada + Piscar(agora)),
        };
    }

    string Piscar(DateTime agora) => piscada.Passar(agora) switch
    {
        Olhos.Meio => "_meio",
        Olhos.Fechados => "_fechado",
        _ => "",
    };

    string Boca() => naParada switch
    {
        >= Torceu and < Soltou => "_torce",
        >= Torceu - 2 and < Soltou + 2 => "_puxa",
        _ => "",
    };

    /// <summary>A fofinha toma café de olhos felizes; a putassa fecha os olhos, suspira e deixa escapar um sorrisinho.</summary>
    string CaraDoCafe(DateTime agora) => naParada switch
    {
        < Bebe or > Saboreou => cara + Piscar(agora),
        Bebe or Saboreou => cara + "_fechado",
        _ when cara == Concentrada => "cafe_feliz",
        < Bebeu => "cafe_gole",
        < Suspirou => "cafe_suspiro",
        Suspirou => "celular_meio",
        _ => "celular_riso",
    };

    void Avancar()
    {
        if (levantando)
        {
            naParada -= 2;
            if (naParada < 0) (parada, levantando) = (null, false);
            return;
        }
        if (parada is Deitando or Deitado)
        {
            naParada = quadro;
            if (quadro == 12) parada = Deitado;
            return;
        }
        naParada++;
        if (naParada == Leu && parada == Esforco) termina = --voltas <= 0 || ateOCafe < FimDoCelular - Leu + Volta;
        if (naParada == Leu && !termina) naParada = Lendo;
        if (naParada == Lendo) riso = sorte.Next(UmRisoEmCada) == 0;
        if (naParada < (comPressa ? Guardou : parada is Celular or Esforco or Cafe ? FimDoCelular : Volta)) return;
        if (parada == Esforco) folga = 1;
        (parada, comPressa) = (null, false);
    }

    void Entediar(DateTime agora)
    {
        desde ??= agora;
        if (quadro != 0 || agora - desde < Paciencia) return;
        (parada, naParada, termina) = (personagem.Tedio[feitas++ % personagem.Tedio.Length], 0, false);
    }
}
