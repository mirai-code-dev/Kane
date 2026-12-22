using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Kane.Common.Helpers;

/// <summary>
/// O SQL Server ordena <c>uniqueidentifier</c> pelos ÚLTIMOS 6 bytes primeiro, então o tempo vai ali (ms desde o Unix epoch, 48 bits, big-endian).
/// <c>Guid.CreateVersion7()</c> põe o tempo nos primeiros bytes e, como PK clusterizada, fragmenta o índice como um v4. Candidato a MiraiCode.Common.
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
