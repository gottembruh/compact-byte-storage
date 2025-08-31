using System.Text;
using CompactByteStorage.Core.Impl;

namespace CompactByteStorage.Tests
{
    public class ByteStorageTests
    {
        [Fact]
        public async Task AppendAndReadTest()
        {
            using var storage = new PooledByteStorage(16);
            var data = "Hello"u8.ToArray();
            await storage.AppendAsync(data);
            Assert.Equal(data.Length, storage.Length);
            Assert.Equal("Hello", Encoding.UTF8.GetString(storage.AsSpan()));
        }

        [Fact]
        public async Task WriteAndSliceTest()
        {
            using var storage = new PooledByteStorage(10);
            await storage.AppendAsync(new byte[] { 1, 2, 3, 4, 5 });
            await storage.WriteAsync(new byte[] { 9, 8, 7 }, 1);
            var slice = storage[..5];
            Assert.Equal(new byte[] { 1, 9, 8, 7, 5 }, slice.ToArray());
        }

        [Fact]
        public async Task ThreadSafeWriteReadTest()
        {
            var baseStorage = new PooledByteStorage(16);
            await baseStorage.AppendAsync("Test"u8.ToArray());
            using var threadSafeStorage = new ThreadSafeByteStorage(baseStorage);

            await threadSafeStorage.AppendAsync(" Safe"u8.ToArray());
            Assert.Equal("Test Safe", Encoding.UTF8.GetString(threadSafeStorage.AsSpan()));

            await threadSafeStorage.WriteAsync("XXXX"u8.ToArray(), 0);
            Assert.Equal("XXXX Safe", Encoding.UTF8.GetString(threadSafeStorage.AsSpan()));
        }
    }
}
