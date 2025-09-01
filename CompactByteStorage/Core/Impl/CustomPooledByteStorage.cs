namespace CompactByteStorage.Core.Impl;

public sealed class CustomPooledByteStorage(int initialCapacity = 256) : IWritableByteBuffer
{
    private static readonly CustomArrayPool<byte> POOL = new();

    private byte[] _buffer = POOL.Rent(initialCapacity)!;
    private int _length;
    private bool _disposed;

    public int Length
    {
        get
        {
            ThrowIfDisposed();
            return _length;
        }
    }

    public int Capacity => _buffer.Length;

    public byte this[int index]
    {
        get
        {
            ThrowIfDisposed();
            if (index < 0 || index >= _length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _buffer[index];
        }
    }

    public ReadOnlySpan<byte> AsSpan()
    {
        ThrowIfDisposed();
        return _buffer.AsSpan(0, _length);
    }

    public ReadOnlySpan<byte> Slice(int start, int length)
    {
        ThrowIfDisposed();
        if (start < 0 || length < 0 || start + length > _length)
        {
            throw new ArgumentOutOfRangeException(nameof(length));
        }

        return _buffer.AsSpan(start, length);
    }

    public int IndexOf(ReadOnlySpan<byte> pattern)
    {
        ThrowIfDisposed();
        return AsSpan().IndexOf(pattern);
    }

    public ValueTask WriteAsync(ReadOnlyMemory<byte> source, int offset, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (offset < 0 || offset + source.Length > _length)
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        source.CopyTo(_buffer.AsMemory(offset, source.Length));
        return ValueTask.CompletedTask;
    }

    public void SetLength(int newLength)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(CustomPooledByteStorage));
        }

        if (newLength < 0 || newLength > _buffer.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(newLength));
        }

        _length = newLength;
    }

    public ValueTask AppendAsync(ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        var requiredCapacity = _length + source.Length;
        EnsureCapacity(requiredCapacity);
        source.CopyTo(_buffer.AsMemory(_length, source.Length));
        _length += source.Length;
        return ValueTask.CompletedTask;
    }

    public ValueTask CopyToAsync(Memory<byte> destination, int sourceOffset, int length,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (sourceOffset < 0 || length < 0 || sourceOffset + length > _length || length > destination.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceOffset));
        }

        _buffer.AsSpan(sourceOffset, length).CopyTo(destination.Span);
        return ValueTask.CompletedTask;
    }

    public void Clear()
    {
        ThrowIfDisposed();
        _length = 0;
    }

    private void EnsureCapacity(int requiredCapacity)
    {
        if (requiredCapacity <= _buffer.Length)
        {
            return;
        }

        var newCapacity = _buffer.Length;
        while (newCapacity < requiredCapacity)
        {
            newCapacity <<= 1;
        }

        var newArray = POOL.Rent(newCapacity);
        Array.Copy(_buffer, 0, newArray!, 0, _length);
        POOL.Return(_buffer, clearArray: true);
        _buffer = newArray!;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        POOL.Return(_buffer, clearArray: true);
        _buffer = null!;
        _length = 0;
        _disposed = true;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, nameof(CustomPooledByteStorage));
}
