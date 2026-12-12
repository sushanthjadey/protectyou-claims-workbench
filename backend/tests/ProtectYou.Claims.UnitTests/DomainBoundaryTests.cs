using ProtectYou.Claims.Domain;

namespace ProtectYou.Claims.UnitTests;

/// <summary>Verifies architectural dependency boundaries.</summary>
public sealed class DomainBoundaryTests
{
    /// <summary>Confirms that the Domain assembly has no Infrastructure dependency.</summary>
    [Fact]
    public void DomainAssembly_DoesNotReferenceInfrastructure()
    {
        var referencedAssemblies = typeof(AssemblyMarker).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            referencedAssemblies,
            assembly => assembly.Name == "ProtectYou.Claims.Infrastructure");
    }
}
