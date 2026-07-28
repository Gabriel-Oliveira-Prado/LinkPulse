namespace LinkPulse.Server.Services;

// Identifica o tipo de dispositivo (Mobile, Desktop, Tablet, Bot) a partir do UserAgent
public static class DeviceDetector
{
    public static string DetectDeviceType(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return "Desconhecido";

        var ua = userAgent.ToLowerInvariant();

        if (ua.Contains("bot") || ua.Contains("crawler") || ua.Contains("spider") || ua.Contains("slurp"))
            return "Bot";

        if (ua.Contains("ipad") || ua.Contains("tablet") || (ua.Contains("android") && !ua.Contains("mobile")))
            return "Tablet";

        if (ua.Contains("mobile") || ua.Contains("iphone") || ua.Contains("android") || ua.Contains("ipod") || ua.Contains("webos"))
            return "Mobile";

        return "Desktop";
    }
}