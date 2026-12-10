using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VmHostMonitor.Core.Abstractions;
using VmHostMonitor.Infrastructure.Hypervisor;

namespace VmHostMonitor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SimulatedHypervisorOptions>(
            configuration.GetSection(SimulatedHypervisorOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IHypervisorClient, SimulatedHypervisorClient>();

        return services;
    }
}