using System.Reflection;
using Xunit;

// 迷你测试运行器：反射查找所有 [Fact] 方法并执行。
var assembly = Assembly.GetExecutingAssembly();
int passed = 0, failed = 0;
var failures = new List<string>();

foreach (var type in assembly.GetTypes().OrderBy(t => t.Name))
{
    var facts = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
        .Where(m => m.GetCustomAttribute<FactAttribute>() != null)
        .ToList();
    if (facts.Count == 0) continue;

    object? instance = null;
    foreach (var method in facts)
    {
        string name = $"{type.Name}.{method.Name}";
        try
        {
            if (!method.IsStatic)
                instance ??= Activator.CreateInstance(type);
            method.Invoke(method.IsStatic ? null : instance, null);
            Console.WriteLine($"  [PASS] {name}");
            passed++;
        }
        catch (Exception ex)
        {
            var inner = ex is TargetInvocationException tie && tie.InnerException != null
                ? tie.InnerException : ex;
            Console.WriteLine($"  [FAIL] {name}");
            Console.WriteLine($"         {inner.Message}");
            failures.Add($"{name}: {inner.Message}");
            failed++;
        }
    }
}

Console.WriteLine();
Console.WriteLine($"========== 测试结果: {passed} 通过 / {failed} 失败 ==========");
if (failures.Count > 0)
{
    Console.WriteLine("失败列表:");
    foreach (var f in failures) Console.WriteLine($"  - {f}");
}
return failed == 0 ? 0 : 1;
