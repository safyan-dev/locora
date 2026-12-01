using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.SharedKernel.CQRS;

public sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    public Task<Result> SendAsync(ICommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Type handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        var handler = (ICommandHandler<ICommand>)serviceProvider.GetRequiredService(handlerType);

        return handler.HandleAsync(command, cancellationToken);
    }

    public Task<Result<TResult>> SendAsync<TResult>(
        ICommand<TResult> command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Type handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var handler = (ICommandHandler<ICommand<TResult>, TResult>)serviceProvider.GetRequiredService(handlerType);

        return handler.HandleAsync(command, cancellationToken);
    }

    public Task<Result<TResult>> QueryAsync<TResult>(
        IQuery<TResult> query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        Type handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        var handler = (IQueryHandler<IQuery<TResult>, TResult>)serviceProvider.GetRequiredService(handlerType);

        return handler.HandleAsync(query, cancellationToken);
    }
}
