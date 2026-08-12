using Aetherwing.Core.Config;

namespace Aetherwing.Tests;

/// <summary>定位仓库内 server/configs 目录并加载真实配置表（同时充当配置表冒烟测试）。</summary>
public static class TestConfig
{
    private static ConfigDatabase? _cached;

    public static ConfigDatabase Load()
    {
        if (_cached != null) return _cached;

        var dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "configs")))
            dir = Directory.GetParent(dir)?.FullName;

        if (dir == null)
            throw new DirectoryNotFoundException("未找到 configs 目录（应位于 server/configs）");

        _cached = ConfigDatabase.LoadFromDirectory(Path.Combine(dir, "configs"));
        return _cached;
    }
}
