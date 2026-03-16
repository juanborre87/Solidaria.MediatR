using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Solidaria.MediatR.Extensions;

public static class FluentValidationExtensions
{
    public static IServiceCollection AddFluentValidation(this IServiceCollection services, params Assembly[] assemblies)
    {
        foreach (var assembly in assemblies)
        {
            var validatorTypes = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface)
                .SelectMany(t => t.GetInterfaces(), (t, i) => new { Type = t, Interface = i })
                .Where(x => x.Interface.IsGenericType && x.Interface.GetGenericTypeDefinition() == typeof(IValidator<>))
                .ToList();

            foreach (var v in validatorTypes)
            {
                services.AddTransient(v.Interface, v.Type);
            }
        }

        // Registrar pipeline de FluentValidation
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(FluentValidationBehavior<,>));

        return services;
    }
}
