namespace Claudenete;

/// <summary>Escolhe a abertura da boca pelo volume da voz. Não conhece som nem relógio: chamar uma vez por quadro.</summary>
public class Fala
{
    public const int Aberturas = 4; // de 0, fechada, a 3, bem aberta: as caras fala_0 a fala_3
    const float Silencio = 0.008f, MenorTeto = 0.05f;
    const int AteCalar = 8, Seguidos = 3; // em quadros

    float teto = 0.3f; // a voz mais alta dos últimos segundos: assim funciona igual com o volume baixo
    int calada = AteCalar, ultima, iguais;

    /// <summary>A abertura deste quadro, ou nada se ela não está falando: aí vale a boca da própria cara.</summary>
    public int? Passar(float volume)
    {
        teto = Math.Max(Math.Max(teto * 0.99f, MenorTeto), volume);
        var abre = volume < Silencio ? 0 : (volume / teto) switch { < 0.08f => 0, < 0.32f => 1, < 0.62f => 2, _ => 3 };
        // Num som comprido o volume quase não muda, e a boca pareceria travada.
        if (abre > 0 && abre == ultima && iguais >= Seguidos) abre--;
        iguais = abre == ultima ? iguais + 1 : 1;
        ultima = abre;
        calada = abre == 0 ? Math.Min(calada + 1, AteCalar) : 0;
        return calada == AteCalar ? null : abre;
    }
}
