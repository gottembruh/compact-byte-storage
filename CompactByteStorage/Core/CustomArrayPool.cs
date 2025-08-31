namespace CompactByteStorage.Core;

public class CustomArrayPool<T>
{
    private const int MaxBuckets = 20;
    private const int MaxArraysPerBucket = 50;

    [ThreadStatic] private static T[][]? _threadLocalCache;

    private readonly Bucket[] _buckets = new Bucket[MaxBuckets];

    public CustomArrayPool()
    {
        for (var i = 0; i < MaxBuckets; i++)
        {
            var size = 1 << i;
            _buckets[i] = new Bucket(size, MaxArraysPerBucket);
        }
    }

    public T[]? Rent(int minimumLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumLength);

        var bucketIndex = GetBucketIndex(minimumLength);
        if (bucketIndex == -1)
        {
            return new T[minimumLength];
        }

        if (_threadLocalCache == null)
        {
            _threadLocalCache = new T[MaxBuckets][];
        }

        var cachedArray = _threadLocalCache[bucketIndex];
        if (cachedArray != null)
        {
            _threadLocalCache[bucketIndex] = null!;
            return cachedArray;
        }

        return _buckets[bucketIndex].Rent();
    }

    public void Return(T[]? array, bool clearArray = false)
    {
        if (array == null)
        {
            return;
        }

        var bucketIndex = GetBucketIndex(array.Length);
        if (bucketIndex == -1)
        {
            return;
        }

        if (clearArray)
        {
            Array.Clear(array, 0, array.Length);
        }

        if (_threadLocalCache == null)
        {
            _threadLocalCache = new T[MaxBuckets][];
        }

        if (_threadLocalCache[bucketIndex] == null)
        {
            _threadLocalCache[bucketIndex] = array;
            return;
        }

        _buckets[bucketIndex].Return(array);
    }

    private static int GetBucketIndex(int length)
    {
        if (length > (1 << (MaxBuckets - 1)))
        {
            return -1;
        }

        var bucketIndex = 0;
        var size = 1;
        while (size < length)
        {
            size <<= 1;
            bucketIndex++;
        }

        return bucketIndex;
    }

    private class Bucket(int arraySize, int maxArrays)
    {
        private readonly T[]?[] _arrays = new T[maxArrays][];
        private int _count;
        private readonly object _lock = new object();

        public T[]? Rent()
        {
            lock (_lock)
            {
                if (_count > 0)
                {
                    _count--;
                    var arr = _arrays[_count];
                    _arrays[_count] = null;
                    return arr;
                }
            }

            return new T[arraySize];
        }

        public void Return(T[] array)
        {
            if (array.Length != arraySize)
            {
                throw new InvalidOperationException("Invalid array size returned to bucket.");
            }

            lock (_lock)
            {
                if (_count >= _arrays.Length)
                {
                    return;
                }

                _arrays[_count] = array;
                _count++;
            }
        }
    }
}
