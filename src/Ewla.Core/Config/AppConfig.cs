namespace Ewla.Core.Config;

public class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Shift+X";

    public string OcrEngine { get; set; } = "WindowsOcr";

    public bool EnableHistory { get; set; }

    public bool EnableAiProvider { get; set; }
}
