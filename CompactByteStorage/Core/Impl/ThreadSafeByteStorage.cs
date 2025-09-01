namespace CompactByteStorage.Core.Impl
{
    public sealed class ThreadSafeByteStorage(IWritableByteBuffer inner) : IWritableByteBuffer
    {
        private readonly IWritableByteBuffer _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        private readonly SemaphoreSlim _semaphore = new(1, 1);
        private bool _disposed;

        public int Length
        {
            get
            {
                _semaphore.Wait();
                try
                {
                    return _inner.Length;
                }
                finally
                {
                    _semaphore.Release();
                }
            }
        }

        public byte this[int index]
        {
            get
            {
                _semaphore.Wait();
                try
                {
                    return _inner[index];
                }
                finally
                {
                    _semaphore.Release();
                }
            }
        }

        public ReadOnlySpan<byte> AsSpan()
        {
            _semaphore.Wait();
            try
            {
                var span = _inner.AsSpan();
                return span.ToArray();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public ReadOnlySpan<byte> Slice(int start, int length)
        {
            _semaphore.Wait();
            try
            {
                var span = _inner.Slice(start, length);
                return span.ToArray();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public int IndexOf(ReadOnlySpan<byte> pattern)
        {
            _semaphore.Wait();
            try
            {
                return _inner.IndexOf(pattern);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async ValueTask WriteAsync(ReadOnlyMemory<byte> source, int offset,
            CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                await _inner.WriteAsync(source, offset, cancellationToken);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async ValueTask AppendAsync(ReadOnlyMemory<byte> source, CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                await _inner.AppendAsync(source, cancellationToken);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async ValueTask CopyToAsync(Memory<byte> destination, int sourceOffset, int length,
            CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                await _inner.CopyToAsync(destination, sourceOffset, length, cancellationToken);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public void Clear()
        {
            _semaphore.Wait();

            try
            {
                _inner.Clear();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public int Capacity { get; }
        public void SetLength(int newLength) => throw new NotImplementedException();

        public void Dispose()
        {
            _semaphore.Wait();

            if (_disposed)
            {
                return;
            }

            _inner.Dispose();
            _semaphore.Dispose();
            _disposed = true;
        }
    }
}
