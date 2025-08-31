using System.Diagnostics.CodeAnalysis;
using BenchmarkDotNet.Attributes;
using CompactByteStorage.Core.Impl;

namespace CompactByteStorage.Benchmarks;
// ReSharper disable All
[MemoryDiagnoser]
[SuppressMessage("Design", "CA1001")]
public class BufferSizeBenchmark
{
    [Params(100, 1_000, 10_000, 100_000, 1_000_000, 10_000_000, 100_000_000)]
    public int BufferLength;

    private byte[] _testData = null!;
    private PooledByteStorage _pooledStorage = null!;
    private CustomPooledByteStorage _customStorage = null!;

    [GlobalSetup]
    public void Setup()
    {
        _testData = new byte[BufferLength];
        for (var i = 0; i < BufferLength; i++)
        {
            _testData[i] = (byte)(i % 256);
        }

        _pooledStorage = new PooledByteStorage(BufferLength * 10);
        _customStorage = new CustomPooledByteStorage(BufferLength * 10);
    }

    [Benchmark(Baseline = true)]
    public void DirectArrayAllocation()
    {
        var buffer = new byte[BufferLength];
        Array.Copy(_testData, buffer, BufferLength);
        var dummy = buffer[0];
    }

    [Benchmark]
    public async Task AppendRead_PooledByteStorage_MultipleTimes()
    {
        _pooledStorage.Clear();

        await _pooledStorage.AppendAsync(_testData);
        var span = _pooledStorage.AsSpan();
        var dummy = span[0];
    }

    [Benchmark]
    public async Task AppendRead_CustomPooledStorage_MultipleTimes()
    {
        _customStorage.Clear();
        await _customStorage.AppendAsync(_testData.AsMemory(0, _testData.Length));
        var span = _customStorage.AsSpan();
        var dummy = span[0];
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _pooledStorage.Dispose();
        _customStorage.Dispose();
    }
}
