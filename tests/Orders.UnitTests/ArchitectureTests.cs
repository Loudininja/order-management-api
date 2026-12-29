using System.Reflection;
using Orders.Application;
using Orders.Domain;

namespace Orders.UnitTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void The_domain_depends_only_on_the_runtime() =>
        Assert.All(References(typeof(Order).Assembly), name => Assert.StartsWith("System", name));

    [Fact]
    public void The_application_does_not_know_the_database_or_the_broker() =>
        Assert.DoesNotContain(
            References(typeof(IOrderRepository).Assembly),
            name => name.Contains("EntityFrameworkCore") || name.Contains("RabbitMQ") || name.Contains("Infrastructure"));

    private static IEnumerable<string> References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name!);
}
