using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Kane.Common.Idempotency;

/// <summary>
/// Derivada dos DADOS da operação, nunca de <c>Guid.NewGuid()</c> nem do relógio: a retentativa precisa gerar a MESMA chave.
/// Mudar o algoritmo invalida as chaves em voo; para mudar, crie um segundo método e migre.
/// </summary>
public static class IdempotencyKeys
{
    private const char Separator = '\u001f';

    /// <param name="operation">Nome da operação; entra na chave para operações diferentes com os mesmos dados não colidirem.</param>
    public static Guid Derive(string operation, params object[] parts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        var text = string.Join(Separator, new object[] { operation }.Concat(parts).Select(p => Convert.ToString(p, CultureInfo.InvariantCulture)));
        return new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16));
    }
}
