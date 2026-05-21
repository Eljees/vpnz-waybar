
public class WaybarJson
{
    public enum WaybarCssClass
    {
        Error = 0,
        Disconnected = 1,
        Connecting = 2,
        Connected = 3,
        Disconnecting = 4,
    }

    public string Text { get; set; } = "Disconnected";
    public string Alt { get; set; } = "disconnected";
    public string Tooltip { get; set; } = "";
    public WaybarCssClass CssClass { get; set; } = WaybarCssClass.Disconnected;

    public void Print()
    {
        string escapedTooltip = Tooltip.Replace("\n", "\\n").Replace("\"", "\\\"");
        string escapedText = Text.Replace("\"", "\\\"");
        string cssClass = this.CssClassToString();
        string jsonOutput = $"{{\"text\":\"{escapedText}\",\"alt\":\"{Alt}\",\"tooltip\":\"{escapedTooltip}\",\"class\":\"{cssClass}\"}}";

        Console.WriteLine(jsonOutput);
    }

    public void PrintErr(string text)
    {
        this.Text = "err";
        this.Alt = "error";
        this.Tooltip = text;
        this.CssClass = WaybarCssClass.Error;
        this.Print();
    }

    private string CssClassToString()
    {
        return this.CssClass.ToString().ToLower();
    }
}
