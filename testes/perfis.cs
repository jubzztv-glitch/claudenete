#:project ../app/Claudenete.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false

using Claudenete;
using System.Text.Json;

const string loja = @"C:\a\loja", outra = @"C:\b\loja";
var c = Config.Converter("""
    {"Som":"Toc-toc","Volume":37,"Personalidade":"Fofinha","Aparencia":{"Cabelo":"curto"},
     "AbrirComWindows":false,"LarguraCentral":900,"X":123,"Pastas":{"C:\\a\\loja":"2026-01-01"}}
    """);
c.Perfil.Definir(loja, new("Gota", 12));
for (int i = 0; i < 2; i++)
{
    c = Config.Converter(JsonSerializer.Serialize(c));
    if (c.Personalidade != "Fofinha" || c.Aparencia.Cabelo != "curto" || c.AbrirComWindows ||
        c.LarguraCentral != 900 || c.X != 123 || !c.Pastas.ContainsKey(loja)) throw new Exception("Migração");
    if (c.Perfil.AvisoPara("c:/A/LOJA/") != new SomDoAviso("Gota", 12) ||
        c.Perfil.AvisoPara(outra) != new SomDoAviso("Toc-toc", 37)) throw new Exception("Pastas homônimas");
}
var humor = new Humor();
var agora = DateTime.UtcNow;
var avisos = new List<SomDoAviso>();
humor.Avisar += (_, _) => avisos.Add(c.Perfil.AvisoPara(humor.PastaDoAviso));
humor.Receber(new("Stop", Sessao: "1", Projeto: "loja", Pasta: outra), agora);
humor.Receber(new("Stop", Sessao: "2", Projeto: "loja", Pasta: loja), agora);
humor.Passar(agora + Humor.EntreAvisos);
if (avisos is not [{ Som: "Toc-toc", Volume: 37 }, { Som: "Gota", Volume: 12 }]) throw new Exception("Fila");
c.Perfil.Projetos.Remove(loja);
c.Volume = 73;
if (c.Perfil.AvisoPara(loja).Volume != 73) throw new Exception("Herança");
var antigo = Config.Converter("""{"AvatarAtivo":"ausente","Som":"ausente","Volume":120}""");
if (antigo.AvatarAtivo != Catalogo.Original || antigo.Volume != 100 || antigo.Som != Aviso.Padrao)
    throw new Exception("Valores inválidos");
Console.WriteLine("OK: migração, herança, pastas homônimas, fila e valores inválidos.");
