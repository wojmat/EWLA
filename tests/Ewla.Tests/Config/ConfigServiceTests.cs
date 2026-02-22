using Ewla.Core.Config;
using FluentAssertions;

namespace Ewla.Tests.Config;

public class ConfigServiceTests
{
    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Shift+X");
            config.OcrEngine.Should().Be("WindowsOcr");
            config.EnableHistory.Should().BeFalse();
            config.EnableAiProvider.Should().BeFalse();
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_ValidFile_ReadsValues()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var configPath = Path.Combine(tempDir, "config.json");
            File.WriteAllText(configPath, """
                {
                    "hotkey": "Ctrl+Alt+Z",
                    "ocrEngine": "Tesseract",
                    "enableHistory": true,
                    "enableAiProvider": false
                }
                """);

            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Alt+Z");
            config.OcrEngine.Should().Be("Tesseract");
            config.EnableHistory.Should().BeTrue();
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_InvalidJson_ReturnsDefaults()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(Path.Combine(tempDir, "config.json"), "not json{{{");

            var service = new ConfigService(tempDir);
            var config = service.Load();

            config.Hotkey.Should().Be("Ctrl+Shift+X");
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Save_CreatesFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var service = new ConfigService(tempDir);
            var config = new AppConfig { Hotkey = "Ctrl+Alt+Z" };
            service.Save(config);

            File.Exists(Path.Combine(tempDir, "config.json")).Should().BeTrue();

            var loaded = service.Load();
            loaded.Hotkey.Should().Be("Ctrl+Alt+Z");
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
