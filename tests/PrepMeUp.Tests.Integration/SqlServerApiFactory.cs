using Microsoft.AspNetCore.Hosting;

namespace PrepMeUp.Tests.Integration;

public class SqlServerApiFactory(string connectionString) : AuthenticatedApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:PrepMeUpDb", connectionString);
    }
}
