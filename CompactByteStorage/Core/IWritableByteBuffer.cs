namespace CompactByteStorage.Core;

public interface IWritableByteBuffer : IReadOnlyByteSequence, IDisposable
{
    public ValueTask WriteAsync(ReadOnlyMemory<byte> source, int offset, CancellationToken cancellationToken = default);

    public ValueTask AppendAsync(ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default);

    public ValueTask CopyToAsync(Memory<byte> destination, int sourceOffset, int length,
        CancellationToken cancellationToken = default);

    public void Clear();

    public int  Capacity { get; }

    public void SetLength(int newLength);
}
