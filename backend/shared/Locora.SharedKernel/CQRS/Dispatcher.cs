using System.Reflection;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Persistence;
using Locora.SharedKernel.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Locora.SharedKernel.CQRS;

public sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    public async Task<Result> SendAsync(ICommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Type commandType = command.GetType();
        object handler = serviceProvider.GetRequiredService(
            typeof(ICommandHandler<>).MakeGenericType(commandType));

        MethodInfo invoker = typeof(Dispatcher)
            .GetMethod(nameof(InvokeCommand), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(commandType);

        Result result = await ((Task<Result>)invoker.Invoke(null, [handler, command, cancellationToken])!)
            .ConfigureAwait(false);

        return await CommitAsync(result, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<TResult>> SendAsync<TResult>(
        ICommand<TResult> command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Type commandType = command.GetType();
        object handler = serviceProvider.GetRequiredService(
            typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResult)));

        MethodInfo invoker = typeof(Dispatcher)
            .GetMethod(nameof(InvokeCommandWithResult), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(commandType, typeof(TResult));

        Result<TResult> result = await ((Task<Result<TResult>>)invoker.Invoke(null, [handler, command, cancellationToken])!)
            .ConfigureAwait(false);

        await CommitAsync(result, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public Task<Result<TResult>> QueryAsync<TResult>(
        IQuery<TResult> query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        Type queryType = query.GetType();
        object handler = serviceProvider.GetRequiredService(
            typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResult)));

        MethodInfo invoker = typeof(Dispatcher)
            .GetMethod(nameof(InvokeQuery), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(queryType, typeof(TResult));

        return (Task<Result<TResult>>)invoker.Invoke(null, [handler, query, cancellationToken])!;
    }

    private async Task<Result> CommitAsync(Result result, CancellationToken cancellationToken)
    {
        if (result.IsFailure)
        {
            return result;
        }

        IUnitOfWork? unitOfWork = serviceProvider.GetService<IUnitOfWork>();

        if (unitOfWork is not null)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return result;
    }

    private static Task<Result> InvokeCommand<TCommand>(object handler, ICommand command, CancellationToken ct)
        where TCommand : ICommand =>
        ((ICommandHandler<TCommand>)handler).HandleAsync((TCommand)command, ct);

    private static Task<Result<TResult>> InvokeCommandWithResult<TCommand, TResult>(
        object handler,
        ICommand<TResult> command,
        CancellationToken ct)
        where TCommand : ICommand<TResult> =>
        ((ICommandHandler<TCommand, TResult>)handler).HandleAsync((TCommand)command, ct);

    private static Task<Result<TResult>> InvokeQuery<TQuery, TResult>(
        object handler,
        IQuery<TResult> query,
        CancellationToken ct)
        where TQuery : IQuery<TResult> =>
        ((IQueryHandler<TQuery, TResult>)handler).HandleAsync((TQuery)query, ct);
}
