using DotNet.Testcontainers.Builders;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PrepMeUp.Application;
using PrepMeUp.Domain;
using PrepMeUp.Infrastructure;
using Testcontainers.MsSql;

namespace PrepMeUp.Tests.Integration;

public class SqlServerDatabaseTests
{
    private const string Image = "mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04";
    private static readonly Address Home = new("Finlandsgade 22", "8200", "Aarhus N");

    private MsSqlContainer? _container;
    private SqlServerApiFactory? _factory;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        try
        {
            _container = new MsSqlBuilder(Image).Build();
            await _container.StartAsync();
        }
        catch (DockerUnavailableException) when (Environment.GetEnvironmentVariable("CI") != "true")
        {
            Assert.Ignore("Docker is not running, so the tests against SQL Server are skipped.");
        }

        _factory = new SqlServerApiFactory(_container.GetConnectionString());
        _ = _factory.Services;
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _factory?.Dispose();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    [Test]
    public async Task Migrate_EmptySqlServer_LeavesNoPendingMigrations()
    {
        using var scope = CreateScope();

        var pending = await DbContext(scope).Database.GetPendingMigrationsAsync();

        Assert.That(pending, Is.Empty);
    }

    [Test]
    public async Task Migrate_EmptySqlServer_SeedsTheTwoActiveStandardPackageTypes()
    {
        using var scope = CreateScope();

        var packageTypes = await DbContext(scope).PackageTypes
            .Where(type => type.Name == "Normal - Adult" || type.Name == "Normal - Child")
            .Select(type => new { type.Name, type.Status })
            .ToListAsync();

        Assert.That(
            packageTypes.Select(type => (type.Name, type.Status)),
            Is.EquivalentTo(new[] { ("Normal - Adult", PackageTypeStatus.Active), ("Normal - Child", PackageTypeStatus.Active) }));
    }

    [Test]
    public async Task InsertCustomer_FieldsAtMaxLength_IsSaved()
    {
        using var scope = CreateScope();
        var keycloakId = NewKeycloakId();

        await InsertCustomerAsync(DbContext(scope), keycloakId, Customer.NameMaxLength, Address.StreetMaxLength, Address.CityMaxLength);

        Assert.That(await DbContext(scope).Customers.CountAsync(customer => customer.KeycloakId == keycloakId), Is.EqualTo(1));
    }

    [TestCase(Customer.NameMaxLength + 1, 1, 1, "Name")]
    [TestCase(1, Address.StreetMaxLength + 1, 1, "Street")]
    [TestCase(1, 1, Address.CityMaxLength + 1, "City")]
    public void InsertCustomer_FieldOverMaxLength_IsRejected(int nameLength, int streetLength, int cityLength, string column)
    {
        using var scope = CreateScope();

        Assert.That(
            () => InsertCustomerAsync(DbContext(scope), NewKeycloakId(), nameLength, streetLength, cityLength),
            Throws.InstanceOf<SqlException>().With.Message.Contains($"column '{column}'"));
    }

    [Test]
    public void SaveChanges_TwoCustomersWithSameKeycloakId_IsRejected()
    {
        using var scope = CreateScope();
        var dbContext = DbContext(scope);
        var keycloakId = NewKeycloakId();
        dbContext.Customers.Add(new Customer(keycloakId, "First", "first@example.com", null, Home));
        dbContext.Customers.Add(new Customer(keycloakId, "Second", "second@example.com", null, Home));

        Assert.That(
            () => dbContext.SaveChangesAsync(),
            Throws.InstanceOf<DbUpdateException>().With.InnerException.Message.Contains("IX_Customers_KeycloakId"));
    }

    [Test]
    public async Task InsertOrderLine_QuantityZero_IsRejected()
    {
        using var scope = CreateScope();
        var dbContext = DbContext(scope);
        var packageTypes = await PlannedOrderSeed.ActivePackageTypesAsync(dbContext);
        var order = await PlannedOrderSeed.AddOrderAsync(
            dbContext, NewKeycloakId(), "Malthe", Home, DateTimeOffset.UtcNow, (packageTypes[0], 1));

        Assert.That(
            () => dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO OrderLines (Id, OrderId, PackageTypeId, Quantity) VALUES ({Guid.NewGuid()}, {order.Id}, {packageTypes[1].Id}, 0)"),
            Throws.InstanceOf<SqlException>().With.Message.Contains("CK_OrderLines_Quantity"));
    }

    [Test]
    public async Task InsertPackageContent_QuantityZero_IsRejected()
    {
        using var scope = CreateScope();
        var dbContext = DbContext(scope);
        var packageType = (await PlannedOrderSeed.ActivePackageTypesAsync(dbContext))[0];
        var item = new Item { Id = Guid.NewGuid(), Name = "Extra item", Type = ItemType.Food };
        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync();

        Assert.That(
            () => dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO PackageContents (Id, ItemId, PackageTypeId, Quantity) VALUES ({Guid.NewGuid()}, {item.Id}, {packageType.Id}, 0)"),
            Throws.InstanceOf<SqlException>().With.Message.Contains("CK_PackageContents_Quantity"));
    }

    [Test]
    public async Task SaveChanges_OrderAlreadySentByAnotherContext_ThrowsOrderConflictException()
    {
        using var firstScope = CreateScope();
        using var secondScope = CreateScope();
        var dbContext = DbContext(firstScope);
        var packageType = (await PlannedOrderSeed.ActivePackageTypesAsync(dbContext))[0];
        var seeded = await PlannedOrderSeed.AddOrderAsync(
            dbContext, NewKeycloakId(), "Malthe", Home, DateTimeOffset.UtcNow, (packageType, 1));
        var firstRepository = firstScope.ServiceProvider.GetRequiredService<IOrderRepository>();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<IOrderRepository>();
        var firstAdminsOrder = await firstRepository.GetByIdAsync(seeded.Id, CancellationToken.None);
        var secondAdminsOrder = await secondRepository.GetByIdAsync(seeded.Id, CancellationToken.None);
        firstAdminsOrder!.MarkAsSent(DateTimeOffset.UtcNow);
        secondAdminsOrder!.MarkAsSent(DateTimeOffset.UtcNow.AddSeconds(1));
        await firstRepository.SaveChangesAsync(CancellationToken.None);

        await Assert.ThatAsync(
            () => secondRepository.SaveChangesAsync(CancellationToken.None),
            Throws.TypeOf<OrderConflictException>());
    }

    [Test]
    public async Task GetReadyForNextOrderAsync_FiveSubscriptions_ReturnsOnlyTheReadyOne()
    {
        var startedAt = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        var now = new DateTimeOffset(2027, 11, 4, 12, 0, 0, TimeSpan.Zero);
        var expiresInFourteenDays = new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
        var expiresInFifteenDays = new DateTimeOffset(2026, 11, 19, 12, 0, 0, TimeSpan.Zero);
        var customerIds = new List<Guid>();
        Guid readyCustomerId;
        using (var scope = CreateScope())
        {
            var dbContext = DbContext(scope);
            var packageType = (await PlannedOrderSeed.ActivePackageTypesAsync(dbContext))[0];
            Subscription AddSubscription()
            {
                var customer = new Customer(NewKeycloakId(), "Malthe", "malthe@example.com", null, Home);
                dbContext.Customers.Add(customer);
                customerIds.Add(customer.Id);
                var subscription = Subscription.Start(customer.Id, startedAt, [new OrderLine(packageType, 2)]);
                dbContext.Subscriptions.Add(subscription);
                return subscription;
            }

            var ready = AddSubscription();
            ready.Orders.Single().MarkAsSent(expiresInFourteenDays);
            readyCustomerId = ready.CustomerId;

            AddSubscription().Orders.Single().MarkAsSent(expiresInFifteenDays);

            var paused = AddSubscription();
            paused.Orders.Single().MarkAsSent(expiresInFourteenDays);
            paused.Pause();

            var orderWaiting = AddSubscription();
            orderWaiting.Orders.Single().MarkAsSent(expiresInFourteenDays);
            orderWaiting.PlanNextOrder(new DateTimeOffset(2027, 11, 1, 12, 0, 0, TimeSpan.Zero));

            AddSubscription();

            await dbContext.SaveChangesAsync();
        }

        using var readScope = CreateScope();
        var subscriptions = await readScope.ServiceProvider.GetRequiredService<ISubscriptionRepository>()
            .GetReadyForNextOrderAsync(now, CancellationToken.None);

        Assert.That(
            subscriptions.Select(subscription => subscription.CustomerId).Where(customerIds.Contains),
            Is.EqualTo(new[] { readyCustomerId }));
    }

    private IServiceScope CreateScope() => _factory!.Services.CreateScope();

    private static PrepMeUpDbContext DbContext(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<PrepMeUpDbContext>();

    private static string NewKeycloakId() => Guid.NewGuid().ToString();

    private static Task<int> InsertCustomerAsync(
        PrepMeUpDbContext dbContext, string keycloakId, int nameLength, int streetLength, int cityLength)
    {
        var name = new string('a', nameLength);
        var street = new string('a', streetLength);
        var city = new string('a', cityLength);
        return dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Customers (Id, KeycloakId, Name, Email, Street, PostalCode, City) VALUES ({Guid.NewGuid()}, {keycloakId}, {name}, {"malthe@example.com"}, {street}, {"8200"}, {city})");
    }
}
