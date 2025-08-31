namespace CompactByteStorage.Core;

public interface IReadOnlyByteSequence
{
    public int Length { get; }

    public byte this[int index] { get; }

    public ReadOnlySpan<byte> AsSpan();

    public ReadOnlySpan<byte> Slice(int start, int length);

    public int IndexOf(ReadOnlySpan<byte> pattern);
}
