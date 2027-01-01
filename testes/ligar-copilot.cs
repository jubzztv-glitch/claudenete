#:project ../linux/Claudenete.csproj
#:property PublishAot=false
#:property AssemblyName=TesteAgentesLinux

// dotnet run testes/ligar-copilot.cs <programa> <projeto>: prepara testes/copilot-real.sh, como a pessoa faria na página Agentes.
using Claudenete;

new Ligacao(Evento.Copilot, FimDeTurno.Casa(Evento.Copilot), args[0]).Ligar();
var config = new Config();
config.Agentes.Ativa = config.Agentes.Copilot = config.Agentes.Bugs.Criar = config.Agentes.Anotacoes.Criar = true;
config.Agentes.Anotacoes.Confirmar = false; // o bug pergunta, a anotação não
if (!config.SalvarEm(Config.Pasta)) throw new IOException("Não gravei a configuração.");
using var banco = new Caderno(Config.Pasta);
banco.Adicionar(args[1]);
