namespace MediaLiftBot.Models;

public sealed class DownloadProgress
{
    public int Percentage { get; set; }
    public string? Speed { get; set; }
    public string? Eta { get; set; }
    public string? FileSize { get; set; }
    
    public override string ToString()
    {
        if (Percentage == 100)
            return "Download complete ✅";
        
        var message = $"Downloading... {Percentage}%";
        
        if (!string.IsNullOrEmpty(Speed) || !string.IsNullOrEmpty(Eta))
        {
            var details = new List<string>();
            if (!string.IsNullOrEmpty(Speed))
                details.Add(Speed);
            if (!string.IsNullOrEmpty(Eta))
                details.Add($"ETA: {Eta}");
            
            if (details.Count > 0)
                message += $" ({string.Join(", ", details)})";
        }
        
        return message;
    }
}
