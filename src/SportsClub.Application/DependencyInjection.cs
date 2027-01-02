using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SportsClub.Application.Common.Behaviors;
using SportsClub.Application.Common.Messaging;
using SportsClub.Application.Common.Security;
using SportsClub.Application.Common.Validation;

namespace SportsClub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISender, Sender>();

        services.AddScoped<RequestUser>();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<CurrentUser>());

        // Without a host that knows who is calling, everyone is anonymous and nobody has access.
        services.TryAddScoped<IAuthenticatedUserSource, NoAuthenticatedUser>();
        services.TryAddScoped<IUserAccessReader, NoUserAccessReader>();

        // Order matters: the first behavior is the outermost. Branch and audit behaviors go after authorization.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services.AddHandlersAndValidators(typeof(DependencyInjection).Assembly);
    }

    /// <summary>Registers every command handler, query handler and validator in the assembly.</summary>
    public static IServiceCollection AddHandlersAndValidators(this IServiceCollection services, Assembly assembly)
    {
        var registrations =
            from type in assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType
                && (contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
                    || contract.GetGenericTypeDefinition() == typeof(IValidator<>))
            select (contract, type);

        foreach (var (contract, type) in registrations)
        {
            services.AddTransient(contract, type);
        }

        return services;
    }
}
