// 迷你测试框架：兼容 xunit 的 [Fact] + Assert API 子集。
// 公司网络无法下载 NuGet 测试包，故内置实现；签名与 xunit 一致，未来可无缝切回。
namespace Xunit;

[AttributeUsage(AttributeTargets.Method)]
public sealed class FactAttribute : Attribute { }

public class AssertFailedException : Exception
{
    public AssertFailedException(string message) : base(message) { }
}

public static class Assert
{
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new AssertFailedException($"Assert.Equal 失败: 期望 {expected}, 实际 {actual}");
    }

    public static void NotEqual<T>(T unexpected, T actual)
    {
        if (EqualityComparer<T>.Default.Equals(unexpected, actual))
            throw new AssertFailedException($"Assert.NotEqual 失败: 不应等于 {unexpected}");
    }

    public static void StartsWith(string expectedPrefix, string actual)
    {
        if (actual == null || !actual.StartsWith(expectedPrefix, StringComparison.Ordinal))
            throw new AssertFailedException($"Assert.StartsWith 失败: \"{actual}\" 不以 \"{expectedPrefix}\" 开头");
    }

    public static void EndsWith(string expectedSuffix, string actual)
    {
        if (actual == null || !actual.EndsWith(expectedSuffix, StringComparison.Ordinal))
            throw new AssertFailedException($"Assert.EndsWith 失败: \"{actual}\" 不以 \"{expectedSuffix}\" 结尾");
    }

    public static void True(bool condition, string? message = null)
    {
        if (!condition)
            throw new AssertFailedException(message ?? "Assert.True 失败");
    }

    public static void False(bool condition, string? message = null)
    {
        if (condition)
            throw new AssertFailedException(message ?? "Assert.False 失败");
    }

    public static void Null(object? value)
    {
        if (value != null)
            throw new AssertFailedException($"Assert.Null 失败: 实际为 {value}");
    }

    public static void NotNull(object? value)
    {
        if (value == null)
            throw new AssertFailedException("Assert.NotNull 失败");
    }

    public static void InRange<T>(T actual, T low, T high) where T : IComparable<T>
    {
        if (actual.CompareTo(low) < 0 || actual.CompareTo(high) > 0)
            throw new AssertFailedException($"Assert.InRange 失败: {actual} 不在 [{low}, {high}] 内");
    }

    public static void Contains<T>(IEnumerable<T> collection, Predicate<T> predicate)
    {
        foreach (var item in collection)
            if (predicate(item)) return;
        throw new AssertFailedException("Assert.Contains 失败: 没有元素满足条件");
    }

    public static void Contains<T>(T expected, IEnumerable<T> collection)
    {
        foreach (var item in collection)
            if (EqualityComparer<T>.Default.Equals(item, expected)) return;
        throw new AssertFailedException($"Assert.Contains 失败: 集合不包含 {expected}");
    }

    public static void DoesNotContain<T>(IEnumerable<T> collection, Predicate<T> predicate)
    {
        foreach (var item in collection)
            if (predicate(item))
                throw new AssertFailedException("Assert.DoesNotContain 失败: 存在满足条件的元素");
    }

    public static void DoesNotContain<T>(T unexpected, IEnumerable<T> collection)
    {
        foreach (var item in collection)
            if (EqualityComparer<T>.Default.Equals(item, unexpected))
                throw new AssertFailedException($"Assert.DoesNotContain 失败: 集合包含 {unexpected}");
    }
}
