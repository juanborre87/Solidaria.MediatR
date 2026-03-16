using Microsoft.Extensions.DependencyInjection;
using Solidaria.MediatR.Helpers;
using System.Reflection;

namespace Solidaria.MediatR;

internal class MediatR(IServiceScopeFactory scopeFactory) : IMediatR
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

    // ───────────────────────────────────────────────────────────────
    // Métodos principales
    // ───────────────────────────────────────────────────────────────

    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();

        // Resolver handler
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);

        // Resolver pipelines
        var pipelineType = typeof(IPipelineBehavior<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var pipelines = scope.ServiceProvider.GetServices(pipelineType).Cast<dynamic>().Reverse().ToList();

        // Función final que llama al handler
        Func<IRequest<TResponse>, Task<TResponse>> handlerFunc = r => handler.Handle((dynamic)r, cancellationToken);

        // Aplicar pipelines
        foreach (var pipeline in pipelines)
        {
            var next = handlerFunc;
            handlerFunc = r => pipeline.Handle((dynamic)r, cancellationToken, next);
        }

        return await handlerFunc(request);
    }

    public async Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        using var scope = _scopeFactory.CreateScope();

        // Resolver handler
        var handlerType = typeof(IRequestHandler<>).MakeGenericType(request.GetType());
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);

        // Resolver pipelines
        var pipelineType = typeof(IPipelineBehavior<,>).MakeGenericType(request.GetType(), typeof(Unit));
        var pipelines = scope.ServiceProvider.GetServices(pipelineType).Cast<dynamic>().Reverse().ToList();

        // Función final que llama al handler y devuelve Unit
        Func<TRequest, Task<Unit>> handlerFunc = r => CallHandlerAsync(handler, r, cancellationToken);

        // Aplicar pipelines
        foreach (var pipeline in pipelines)
        {
            var next = handlerFunc;
            handlerFunc = r => pipeline.Handle((dynamic)r, cancellationToken, next);
        }

        await handlerFunc(request);
    }

    public async Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var requestType = request.GetType();

        var isGeneric = requestType.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>));

        if (isGeneric != null)
        {
            var responseType = isGeneric.GetGenericArguments()[0];

            // Validación y pipeline dinámicos
            var validateMethod = typeof(MediatR)
                .GetMethod(nameof(ApplyPipelinesDynamic), BindingFlags.NonPublic | BindingFlags.Instance)
                ?.MakeGenericMethod(requestType, responseType);

            return await (Task<object?>)validateMethod!.Invoke(this, new[] { request, cancellationToken })!;
        }

        // Requests sin retorno
        var nonGenericHandlerType = typeof(IRequestHandler<>).MakeGenericType(requestType);
        dynamic nonGenericHandler = scope.ServiceProvider.GetRequiredService(nonGenericHandlerType);

        var nonGenericPipelineMethod = typeof(MediatR)
            .GetMethod(nameof(ApplyPipelinesDynamicUnit), BindingFlags.NonPublic | BindingFlags.Instance)
            ?.MakeGenericMethod(requestType);

        await (Task)nonGenericPipelineMethod!.Invoke(this, new[] { request, cancellationToken })!;
        return null;
    }

    // ───────────────────────────────────────────────────────────────
    // Métodos internos dinámicos para object Send
    // ───────────────────────────────────────────────────────────────

    private async Task<object?> ApplyPipelinesDynamic<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        using var scope = _scopeFactory.CreateScope();
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(typeof(TRequest), typeof(TResponse));
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);

        var pipelineType = typeof(IPipelineBehavior<,>).MakeGenericType(typeof(TRequest), typeof(TResponse));
        var pipelines = scope.ServiceProvider.GetServices(pipelineType).Cast<dynamic>().Reverse().ToList();

        Func<TRequest, Task<TResponse>> handlerFunc = r => handler.Handle((dynamic)r, cancellationToken);

        foreach (var pipeline in pipelines)
        {
            var next = handlerFunc;
            handlerFunc = r => pipeline.Handle((dynamic)r, cancellationToken, next);
        }

        return await handlerFunc(request);
    }

    private async Task ApplyPipelinesDynamicUnit<TRequest>(TRequest request, CancellationToken cancellationToken)
        where TRequest : IRequest
    {
        using var scope = _scopeFactory.CreateScope();
        var handlerType = typeof(IRequestHandler<>).MakeGenericType(typeof(TRequest));
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);

        var pipelineType = typeof(IPipelineBehavior<,>).MakeGenericType(typeof(TRequest), typeof(Unit));
        var pipelines = scope.ServiceProvider.GetServices(pipelineType).Cast<dynamic>().Reverse().ToList();

        // Función que recibe TRequest directamente
        Func<TRequest, Task<Unit>> handlerFunc = r => CallHandlerAsync(handler, r, cancellationToken);

        foreach (var pipeline in pipelines)
        {
            var next = handlerFunc;
            handlerFunc = r => pipeline.Handle((dynamic)r, cancellationToken, next);
        }

        await handlerFunc(request);
    }

    // ───────────────────────────────────────────────────────────────
    // Métodos auxiliares
    // ───────────────────────────────────────────────────────────────

    private static async Task<Unit> CallHandlerAsync(dynamic handler, dynamic request, CancellationToken cancellationToken)
    {
        await handler.Handle(request, cancellationToken);
        return Unit.Value;
    }

}
