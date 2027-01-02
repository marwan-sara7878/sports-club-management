using SportsClub.Domain.Common;

namespace SportsClub.Application.Common.Messaging;

/// <summary>Base of commands and queries. Implement <see cref="ICommand"/> or <see cref="IQuery{T}"/>, not this.</summary>
public interface IRequest<TResult>
    where TResult : Result, IFailable<TResult>;

/// <summary>Changes data.</summary>
public interface ICommand : IRequest<Result>;

/// <summary>Changes data and returns a value, such as the new record's id.</summary>
public interface ICommand<T> : IRequest<Result<T>>;

/// <summary>Reads data and changes nothing.</summary>
public interface IQuery<T> : IRequest<Result<T>>;
