using LinkPulse.Server.Configuration;
using LinkPulse.Server.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Recursos compartilhados do .NET Aspire: health checks, telemetria e descoberta de serviços.
builder.AdicionarServicosPadrao();

// Cada chamada abaixo configura uma responsabilidade da aplicação.
// Os detalhes ficam na pasta Configuration para manter este arquivo fácil de ler.
builder.AdicionarPersistencia();
builder.AdicionarServicosLinkPulse();
builder.AdicionarSeguranca();
builder.AdicionarHttp();

var app = builder.Build();

// A ordem dos middlewares é importante e está centralizada nas configurações abaixo.
app.UsarHttp();
app.UsarSeguranca();
app.UsarPaginasErro();

// Publica health checks, autenticação e controllers da API.
app.MapearEndpointsPadrao();
app.MapAuthEndpoints();
app.MapControllers();

// Entrega o frontend compilado e permite abrir diretamente as páginas legais.
app.UseFileServer();
app.MapFallbackToFile("/legal/{*path:nonfile}", "index.html");

app.Run();
