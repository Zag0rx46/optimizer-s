using OptimizerS.Core;

public class ByteSizeTests
{
    [Theory]
    [InlineData(null, "Bilinmiyor")]
    [InlineData(-1L, "Bilinmiyor")]
    [InlineData(0L, "0 B")]
    [InlineData(999L, "999 B")]
    [InlineData(1000L, "1,0 KB")]
    [InlineData(999949L, "999,9 KB")]
    [InlineData(999950L, "1,0 MB")]
    [InlineData(1000000L, "1,0 MB")]
    [InlineData(12500000L, "12,5 MB")]
    [InlineData(1000000000L, "1,0 GB")]
    [InlineData(1073741824L, "1,1 GB")]
    [InlineData(1000000000000L, "1,0 TB")]
    [InlineData(long.MaxValue, "9,2 EB")]
    public void DecimalTurkishUnits(long? bytes, string expected) => Assert.Equal(expected, ByteSize.Format(bytes));
}
