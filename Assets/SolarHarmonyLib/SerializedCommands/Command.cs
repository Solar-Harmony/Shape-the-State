using System;
using System.Collections.Generic;

namespace SolarHarmony.CQS;

public interface ICommand : IHandler
{
    void Execute(object spec);
}

public abstract class Command<TSpec> : ICommand 
    where TSpec : ICommandSpec
{
    static Command() => SpecValidator.Validate<TSpec>();

    public Type SpecType => typeof(TSpec);
    protected abstract void Execute(TSpec spec);
    void ICommand.Execute(object spec) => Execute((TSpec)spec);
}

public abstract class CommandExecutor<TSpec>(List<ICommand> handlers) : ExecutorBase<ICommand, TSpec>(handlers) 
    where TSpec : ICommandSpec
{
    public event Action<TSpec> OnExecuted;

    protected void Execute(TSpec spec)
    {
        GetHandler(spec).Execute(spec);
        OnExecuted?.Invoke(spec);
    }
}