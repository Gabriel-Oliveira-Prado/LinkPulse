using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LinkPulse.Server.Data;

public sealed class LinkPulseDbContextFactory : IDesignTimeDbContextFactory<LinkPulseDbContext>
{
    public LinkPulseDbContext CreateDbContext(string[] args)
    {
        string connectionString = args.FirstOrDefault(argument =>
                argument.StartsWith("Host=", StringComparison.OrdinalIgnoreCase))
            ?? "Host=localhost;Database=linkpulse_design;Username=postgres";

        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new LinkPulseDbContext(options);
    }
}
