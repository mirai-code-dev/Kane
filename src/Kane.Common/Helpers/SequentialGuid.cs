using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Kane.Common.Helpers;

/// <summary>
/// Guid crescente para o SQL Server. O SQL Server ordena <c>uniqueidentifier</c> pelos ÚLTIMOS 6 bytes primeiro, então o tempo
/// vai ali (milissegundos desde o Unix epoch, 48 bits, big-endian) e o resto é aleatório. <c>Guid.CreateVersion7()</c> põe o tempo
/// nos primeiros bytes e, como PK clusterizada no SQL Server, fragmenta o índice como um v4.
/// Sem dependência de EF: candidato a MiraiCode.Common.
/// </summary>
public static class SequentialGuid
{
    public static Guid Create(TimeProvider? time = null)
    {
        var milliseconds = (ulong)(time ?? TimeProvider.System).GetUtcNow().ToUnixTimeMilliseconds();

        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes[..10]);

        Span<byte> timestamp = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(timestamp, milliseconds);
        timestamp[2..].CopyTo(bytes[10..]);

        return new Guid(bytes);
    }
}
