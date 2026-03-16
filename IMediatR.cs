namespace Solidaria.MediatR;

public interface IMediatR
{
    /// <summary>
    /// Envía una solicitud que espera una respuesta de tipo <typeparamref name="TResponse"/>.
    /// </summary>
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía una solicitud que no espera una respuesta (solo ejecución).
    /// </summary>
    Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest;

    /// <summary>
    /// Envía una solicitud de tipo dinámico (no genérico).
    /// </summary>
    Task<object?> Send(object request, CancellationToken cancellationToken = default);
}
