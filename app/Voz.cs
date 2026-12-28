using System.Runtime.InteropServices;

namespace Claudenete;

/// <summary>Acompanha a chamada de voz do Claude Code: se está aberta e o volume da voz. Tudo numa linha à parte,
/// para o som do Windows nunca atrasar o desenho.</summary>
public sealed class Voz : IDisposable
{
    const string Programa = "claude";
    const int Olhada = 15;          // ms entre uma leitura e outra, com a chamada aberta
    const int Procura = 2000;       // ms entre uma procura e outra: a voz pode mudar de programa ou de saída de som

    readonly ManualResetEventSlim sair = new();
    readonly Thread linha;
    volatile bool aberta;
    float maior;

    public Voz()
    {
        linha = new Thread(Acompanhar) { IsBackground = true, Name = "Voz", Priority = ThreadPriority.BelowNormal };
        linha.Start();
    }

    /// <summary>O Claude só deixa o som aberto durante a chamada.</summary>
    public bool Aberta => aberta;

    /// <summary>O volume mais alto desde a última vez que alguém perguntou.</summary>
    public float Colher() => Interlocked.Exchange(ref maior, 0);

    void Acompanhar()
    {
        while (!sair.IsSet)
        {
            try
            {
                using var ouvido = new Ouvido();
                while (!sair.IsSet) Olhar(ouvido);
            }
            // Fone desligado ou serviço de som reiniciado: começa de novo daqui a pouco.
            catch (Exception e) when (e is COMException or InvalidCastException or NullReferenceException) { }
            aberta = false;
            sair.Wait(Procura);
        }
    }

    void Olhar(Ouvido ouvido)
    {
        if (ouvido.Procurar(Programa) == 0)
        {
            aberta = false;
            sair.Wait(Procura);
            return;
        }
        for (var fim = Environment.TickCount64 + Procura; Environment.TickCount64 < fim && !sair.IsSet;)
        {
            var (tocando, volume) = (false, 0f);
            foreach (var som in ouvido.Ouvir())
                if (som.Tocando) (tocando, volume) = (true, Math.Max(volume, som.Volume));
            aberta = tocando;
            if (volume > Volatile.Read(ref maior)) Volatile.Write(ref maior, volume);
            sair.Wait(tocando ? Olhada : 200);
        }
    }

    public void Dispose()
    {
        sair.Set();
        linha.Join(1000);
    }
}
