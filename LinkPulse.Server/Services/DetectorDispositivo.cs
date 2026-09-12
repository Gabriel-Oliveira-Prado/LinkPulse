namespace LinkPulse.Server.Services;

public static class DetectorDispositivo
{
    public static string DetectarTipo(string? agenteUsuario)
    {
        if (string.IsNullOrWhiteSpace(agenteUsuario))
            return "Desconhecido";

        string agenteNormalizado = agenteUsuario.ToLowerInvariant();

        if (agenteNormalizado.Contains("bot") ||
            agenteNormalizado.Contains("crawler") ||
            agenteNormalizado.Contains("spider") ||
            agenteNormalizado.Contains("slurp"))
            return "Bot";

        if (agenteNormalizado.Contains("ipad") ||
            agenteNormalizado.Contains("tablet") ||
            (agenteNormalizado.Contains("android") && !agenteNormalizado.Contains("mobile")))
            return "Tablet";

        if (agenteNormalizado.Contains("mobile") ||
            agenteNormalizado.Contains("iphone") ||
            agenteNormalizado.Contains("android") ||
            agenteNormalizado.Contains("ipod") ||
            agenteNormalizado.Contains("webos"))
            return "Mobile";

        return "Desktop";
    }
}