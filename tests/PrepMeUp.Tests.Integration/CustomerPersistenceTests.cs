using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PrepMeUp.Application;
using PrepMeUp.Domain;
using PrepMeUp.Infrastructure;

namespace PrepMeUp.Tests.Integration;

public class CustomerPersistenceTests
{
    private const string Email = "malthe@example.com";
    private static readonly Address Home = new("Finlandsgade 22", "8200", "Aarhus N");
    private static readonly Address NewHome = new("Nørrebrogade 1", "8000", "Aarhus C");

    private SqliteConnection _connection = null!;
    private SqliteApiFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _factory = new SqliteApiFactory(_connection);
        _factory.EnsureDatabaseCreated();
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
        _connection.Dispose();
    }

    [Test]
    public async Task SaveDetails_NewCustomer_AllFieldsAreReadBack()
    {
        await SaveDetailsAsync("sub-1", "Malthe", "12345678", Home);

        var customer = await GetAsync("sub-1");

        Assert.That(
            (customer?.Name, customer?.Email, customer?.Phone, customer?.Address),
            Is.EqualTo(("Malthe", Email, "12345678", Home)));
    }

    [Test]
    public async Task SaveDetails_NewCustomerWithoutPhone_PhoneIsReadBackAsNull()
    {
        await SaveDetailsAsync("sub-1", "Malthe", null, Home);

        var customer = await GetAsync("sub-1");

        Assert.That((customer is not null, customer?.Phone), Is.EqualTo((true, (string?)null)));
    }

    [Test]
    public async Task SaveDetails_SameCustomerTwice_KeepsOneCustomerWithLatestDetailsAndFirstEmail()
    {
        await SaveDetailsAsync("sub-1", "Malthe", null, Home);
        await SaveDetailsAsync("sub-1", "Malthe Winther", "12345678", NewHome, email: "other@example.com");

        var customer = await GetAsync("sub-1");

        Assert.That(
            (await CountAsync("sub-1"), customer?.Name, customer?.Email, customer?.Phone, customer?.Address),
            Is.EqualTo((1, "Malthe Winther", Email, "12345678", NewHome)));
    }

    [Test]
    public async Task SaveDetails_NewCustomerWithBlankName_IsRejectedAndNothingIsSaved()
    {
        Assert.That(() => SaveDetailsAsync("sub-1", " ", null, Home), Throws.InstanceOf<ArgumentException>());

        Assert.That(await CountAsync("sub-1"), Is.Zero);
    }

    [Test]
    public async Task SaveDetails_ExistingCustomerWithBlankName_IsRejectedAndDetailsAreUnchanged()
    {
        await SaveDetailsAsync("sub-1", "Malthe", "12345678", Home);

        Assert.That(() => SaveDetailsAsync("sub-1", " ", null, NewHome), Throws.InstanceOf<ArgumentException>());

        var customer = await GetAsync("sub-1");
        Assert.That(
            (customer?.Name, customer?.Phone, customer?.Address),
            Is.EqualTo(("Malthe", "12345678", Home)));
    }

    [Test]
    public async Task Get_UnknownCustomer_ReturnsNull()
    {
        var customer = await GetAsync("unknown");

        Assert.That(customer, Is.Null);
    }

    [Test]
    public void SaveChanges_TwoCustomersWithSameKeycloakId_IsRejected()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PrepMeUpDbContext>();
        dbContext.Customers.Add(new Customer("sub-1", "First", "first@example.com", null, Home));
        dbContext.Customers.Add(new Customer("sub-1", "Second", "second@example.com", null, Home));

        Assert.That(
            () => dbContext.SaveChangesAsync(),
            Throws.InstanceOf<DbUpdateException>().With.InnerException.Message.Contains("Customers.KeycloakId"));
    }

    private async Task SaveDetailsAsync(string keycloakId, string name, string? phone, Address address, string email = Email)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CustomerService>()
            .SaveDetailsAsync(keycloakId, email, name, phone, address, CancellationToken.None);
    }

    private async Task<Customer?> GetAsync(string keycloakId)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<CustomerService>()
            .GetAsync(keycloakId, CancellationToken.None);
    }

    private async Task<int> CountAsync(string keycloakId)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PrepMeUpDbContext>().Customers
            .CountAsync(customer => customer.KeycloakId == keycloakId);
    }
}
