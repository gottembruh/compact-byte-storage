using System.Buffers;

namespace CompactByteStorage.Core.Impl
{
    public sealed class PooledByteStorage(int initialCapacity = 4096) : IWritableByteBuffer
    {
        private byte[] _buffer = ArrayPool<byte>.Shared.Rent(initialCapacity);
        private bool _disposed;

        public int Length { get; private set; }

        public byte this[int index]
        {
            get
            {
                ThrowIfDisposed();
                if (index < 0 || index >= Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return _buffer[index];
            }
        }

        public ReadOnlySpan<byte> AsSpan()
        {
            ThrowIfDisposed();
            return _buffer.AsSpan(0, Length);
        }

        public ReadOnlySpan<byte> Slice(int start, int length)
        {
            ThrowIfDisposed();
            if (start < 0 || length < 0 || start + length > Length)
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

        public async ValueTask WriteAsync(ReadOnlyMemory<byte> source, int offset,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (offset < 0 || offset + source.Length > Length)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            source.Span.CopyTo(_buffer.AsSpan(offset, source.Length));

            await ValueTask.CompletedTask;
        }

        public async ValueTask AppendAsync(ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            EnsureCapacity(Length + source.Length);
            source.Span.CopyTo(_buffer.AsSpan(Length, source.Length));
            Length += source.Length;
            await ValueTask.CompletedTask;
        }

        public async ValueTask CopyToAsync(Memory<byte> destination, int sourceOffset, int length,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (sourceOffset < 0 || length < 0 || sourceOffset + length > Length || length > destination.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceOffset));
            }

            AsSpan().Slice(sourceOffset, length).CopyTo(destination.Span);
            await ValueTask.CompletedTask;
        }

        public void Clear()
        {
            ThrowIfDisposed();
            Array.Clear(_buffer, 0, Length);
            Length = 0;
        }

        public int Capacity { get; }
        public void SetLength(int newLength) => throw new NotImplementedException();

        private void EnsureCapacity(int required)
        {
            if (required <= _buffer.Length)
            {
                return;
            }

            var newSize = Math.Max(required, _buffer.Length * 2);
            var newBuffer = ArrayPool<byte>.Shared.Rent(newSize);
            _buffer.AsSpan(0, Length).CopyTo(newBuffer);
            ArrayPool<byte>.Shared.Return(_buffer, clearArray: true);
            _buffer = newBuffer;
        }


        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            ArrayPool<byte>.Shared.Return(_buffer, clearArray: true);
            _buffer = null!;
            Length = 0;
            _disposed = true;
        }

        private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, nameof(PooledByteStorage));
    }
}
