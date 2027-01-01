using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Claudenete;

static class Banco
{
    /// <summary>O SQLite do pacote pede uma glibc mais nova que a do Ubuntu 20.04. Se ele não abrir, vale o do sistema.</summary>
    [ModuleInitializer]
    internal static void Escolher() =>
        NativeLibrary.SetDllImportResolver(typeof(SQLitePCL.SQLite3Provider_e_sqlite3).Assembly, (nome, quem, onde) =>
            NativeLibrary.TryLoad(nome, quem, onde, out var pacote) ? pacote
            : NativeLibrary.TryLoad("libsqlite3.so.0", out var sistema) ? sistema : 0);
}
