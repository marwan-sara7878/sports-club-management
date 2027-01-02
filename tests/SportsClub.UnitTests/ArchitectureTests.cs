using System.Reflection;

namespace SportsClub.UnitTests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_depends_on_nothing_but_the_base_libraries() =>
        Assert.Empty(ForbiddenReferences(typeof(Domain.AssemblyMarker).Assembly));

    [Fact]
    public void Application_depends_only_on_domain() =>
        Assert.Empty(ForbiddenReferences(typeof(Application.AssemblyMarker).Assembly, "SportsClub.Domain"));

    private static string[] ForbiddenReferences(Assembly assembly, params string[] allowedProjects) =>
        [.. assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("SportsClub.") && !allowedProjects.Contains(name)
                || name.StartsWith("Microsoft.EntityFrameworkCore")
                || name.StartsWith("Microsoft.AspNetCore")
                || name.StartsWith("Microsoft.Extensions.Identity")
                || name.StartsWith("Microsoft.Data.SqlClient")
                || name.StartsWith("System.Data.SqlClient"))];
}
