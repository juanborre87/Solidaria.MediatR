using FluentValidation;

namespace Solidaria.MediatR;

public class FluentValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public FluentValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken, Func<TRequest, Task<TResponse>> next)
    {

        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var validationResults = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));
            var failures = validationResults.SelectMany(r => r.Errors)
                                            .Where(f => f != null)
                                            .ToList();

            if (failures.Count != 0)
            {
                // Lanzar excepción para que el middleware la capture
                throw new ValidationException(failures);
            }
        }

        return await next(request);
    }
}
