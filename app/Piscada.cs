namespace Claudenete;

public enum Olhos { Abertos, Meio, Fechados }

/// <summary>Decide quando ela pisca. Os intervalos variam, e às vezes a piscada é dupla. A hora vem de fora.</summary>
public class Piscada
{
    static readonly Olhos[] Uma = [Olhos.Meio, Olhos.Fechados, Olhos.Meio];
    static readonly Olhos[] Duas = [.. Uma, Olhos.Abertos, .. Uma];
    const double Menor = 2, Maior = 6.5, ChanceDeDupla = 0.15;     // em segundos

    readonly Random sorte;
    Olhos[] tempos = [];
    int passo;
    DateTime? proxima;

    public Piscada(Random? sorte = null) => this.sorte = sorte ?? Random.Shared;

    /// <summary>Chamar uma vez por quadro: cada tempo da piscada dura um quadro.</summary>
    public Olhos Passar(DateTime agora)
    {
        proxima ??= Marcar(agora);
        if (passo < tempos.Length)
        {
            var olhos = tempos[passo++];
            if (passo == tempos.Length) proxima = Marcar(agora);
            return olhos;
        }
        if (agora >= proxima)
        {
            tempos = sorte.NextDouble() < ChanceDeDupla ? Duas : Uma;
            passo = 1;
            return tempos[0];
        }
        return Olhos.Abertos;
    }

    DateTime Marcar(DateTime agora) => agora.AddSeconds(Menor + sorte.NextDouble() * (Maior - Menor));
}
