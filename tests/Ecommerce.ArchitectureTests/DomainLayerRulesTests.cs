using System.Reflection;
using AccountManagement.Domain.AccountAgg;
using BlogManagement.Domain.ArticleAgg;
using CommentManagement.Domain.CommentAgg;
using DiscountManagement.Domain.CustomerDiscountAgg;
using InventoryManagement.Domain.InventoryAgg;
using ShopManagement.Domain.OrderAgg;
using Xunit;

namespace Ecommerce.ArchitectureTests;

public class DomainLayerRulesTests
{
    private static readonly Assembly[] DomainAssemblies =
    {
        typeof(Account).Assembly,
        typeof(Article).Assembly,
        typeof(Comment).Assembly,
        typeof(CustomerDiscount).Assembly,
        typeof(Inventory).Assembly,
        typeof(Order).Assembly
    };

    [Fact]
    public void DomainAssemblies_MustNotDependOnInfrastructurePresentationOrWebHost()
    {
        var forbiddenReferenceFragments = new[]
        {
            "Infrastructure.EFCore",
            "Infrastructure.Configuration",
            "Presentation.Api",
            "Microsoft.EntityFrameworkCore",
            "ServiceHost"
        };

        var violations = DomainAssemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies()
                .Where(reference => forbiddenReferenceFragments.Any(fragment =>
                    reference.Name?.Contains(fragment, StringComparison.OrdinalIgnoreCase) == true))
                .Select(reference => $"{assembly.GetName().Name} -> {reference.Name}"))
            .ToArray();

        Assert.True(violations.Length == 0,
            "Domain layer has forbidden dependencies:" + Environment.NewLine +
            string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void DomainAssemblies_MustNotReferenceAspNetCoreOrMvc()
    {
        var violations = DomainAssemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies()
                .Where(reference =>
                    reference.Name?.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase) == true ||
                    reference.Name?.StartsWith("Microsoft.AspNetCore.Mvc", StringComparison.OrdinalIgnoreCase) == true)
                .Select(reference => $"{assembly.GetName().Name} -> {reference.Name}"))
            .ToArray();

        Assert.Empty(violations);
    }
}