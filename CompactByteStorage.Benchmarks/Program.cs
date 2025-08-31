using BenchmarkDotNet.Running;


namespace CompactByteStorage.Benchmarks;

public static class Program
{
    public static void Main() => BenchmarkRunner.Run<BufferSizeBenchmark>();
}
