namespace LinkPulse.Server.Endpoints;

public static class PrivacyEndpoints
{
    public static IEndpointRouteBuilder MapPrivacyEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/privacy", (IConfiguration configuration) => Results.Ok(new
        {
            controllerName = configuration["Privacy:ControllerName"] ?? "Gabriel Oliveira",
            contactUrl = configuration["Privacy:ContactUrl"] ?? "https://github.com/Gabriel-Oliveira-Prado",
            policyVersion = configuration["Privacy:PolicyVersion"] ?? "2026-08-28",
            accountOptional = true,
            analyticsEnabled = configuration.GetValue<bool?>("Privacy:AnalyticsEnabled") is not false,
            analyticsRetentionDays = configuration.GetValue<int?>("Privacy:AnalyticsRetentionDays") ?? 180,
            guestAnalyticsRetentionDays = configuration.GetValue<int?>("Privacy:AnalyticsRetentionDays") ?? 180,
            accountAnalyticsRetention = "Sem expiração automática enquanto o link e a conta existirem.",
            privacySignalsRespected = configuration.GetValue<bool?>("Privacy:RespectPrivacySignals") is not false,
            analyticsPurpose = "Exibir contagem de acessos, origem resumida, canal QR/link e categoria de dispositivo ao dono do link.",
            analyticsStored = new[] { "horário", "origem do referenciador", "canal de acesso (QR ou link)", "categoria de dispositivo" },
            analyticsNotStored = new[] { "endereço IP", "User-Agent completo", "caminho ou query do referenciador" },
            controls = new[]
            {
                "Exportação CSV dos links e totais de acesso",
                "Exclusão individual ou total de links",
                "Exclusão permanente da conta e dos analytics"
            }
        }))
        .WithName("v1_GetPrivacyInformation")
        .WithSummary("Informa as práticas técnicas de privacidade do serviço");

        return routes;
    }
}
