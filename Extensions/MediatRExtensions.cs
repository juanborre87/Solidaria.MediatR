using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Solidaria.MediatR.Extensions;

public static class MediatRExtensions
{
    public static IServiceCollection AddMediatR(this IServiceCollection services, params Assembly[] assemblies)
    {
        foreach (var assembly in assemblies)
        {
            var handlers = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface)
                .SelectMany(t => t.GetInterfaces(), (t, i) => new { Type = t, Interface = i })
                .Where(x =>
                    x.Interface.IsGenericType &&
                    x.Interface.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
                );

            foreach (var handler in handlers)
            {
                services.AddTransient(handler.Interface, handler.Type);
            }
        }

        services.AddSingleton<IMediatR, MediatR>();

        return services;
    }
}
