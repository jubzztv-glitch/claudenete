namespace Claudenete;

/// <summary>Percebe quando sacodem ela: várias viradas de direção em pouco tempo. A hora vem de fora.</summary>
public class Chacoalho
{
    const int Distancia = 40, Viradas = 4; // pixels em cada ida e volta
    static readonly TimeSpan Janela = TimeSpan.FromSeconds(1.2);

    readonly Eixo horizontal = new(), vertical = new();

    public void Pegar(int x, int y)
    {
        horizontal.Comecar(x);
        vertical.Comecar(y);
    }

    /// <summary>Verdadeiro na virada que completa o chacoalho, e em cada uma depois dela enquanto continuar.</summary>
    public bool Mover(int x, int y, DateTime agora) => horizontal.Mover(x, agora) | vertical.Mover(y, agora);

    class Eixo
    {
        readonly Queue<DateTime> viradas = new();
        int ponta, lado;

        public void Comecar(int onde)
        {
            viradas.Clear();
            (ponta, lado) = (onde, 0);
        }

        public bool Mover(int onde, DateTime agora)
        {
            var andou = onde - ponta;
            if (Math.Sign(andou) == lado) ponta = onde; // segue no mesmo rumo
            else if (Math.Abs(andou) >= Distancia)
            {
                if (lado != 0) viradas.Enqueue(agora);
                (ponta, lado) = (onde, Math.Sign(andou));
                while (viradas.Count > 0 && agora - viradas.Peek() > Janela) viradas.Dequeue();
                return viradas.Count >= Viradas;
            }
            return false;
        }
    }
}
