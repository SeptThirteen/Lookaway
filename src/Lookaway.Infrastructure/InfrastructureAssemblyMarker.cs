using Lookaway.Core;

namespace Lookaway.Infrastructure;

public sealed class InfrastructureAssemblyMarker
{
    public Type MarkerType => typeof(CoreAssemblyMarker);
}