using System;
using System.Collections.Generic;

namespace SolarHarmony.CQS;

public interface IQuery : IHandler
{
    Type ResultType { get; }
    object Execute(object spec);
}

public abstract class Query<TSpec, TResult> : IQuery
    where TSpec : ICommandSpec
{
    static Query() => SpecValidator.Validate<TSpec>();

    public Type SpecType => typeof(TSpec);
    public Type ResultType => typeof(TResult);
    protected abstract TResult Execute(TSpec spec);
    object IQuery.Execute(object spec) => Execute((TSpec)spec);
}

public abstract class QueryExecutor<TSpec, TResult> : ExecutorBase<IQuery, TSpec>
    where TSpec : ICommandSpec
{
    protected QueryExecutor(List<IQuery> handlers) : base(handlers)
    {
        foreach (IQuery h in handlers)
        {
            if (!typeof(TSpec).IsAssignableFrom(h.SpecType) || h.ResultType == typeof(TResult))
                continue;
            
            throw new InvalidOperationException(
                $"Query handler '{h.GetType().Name}' for spec '{h.SpecType.Name}' returns " +
                $"'{h.ResultType.Name}', but {nameof(QueryExecutor<,>)} requires '{typeof(TResult).Name}'.");
        }
    }
    protected TResult Execute(TSpec spec) => (TResult)GetHandler(spec).Execute(spec);
}