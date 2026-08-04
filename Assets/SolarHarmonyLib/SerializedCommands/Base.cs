using System;
using System.Collections.Generic;

namespace SolarHarmony.CQS;

public interface ICommandSpec;

public interface IHandler
{
    Type SpecType { get; }
}

public static class SpecValidator
{
    public static void Validate<TSpec>()
    {
        var t = typeof(TSpec);
        
        if (!t.IsSerializable)
            throw new InvalidOperationException($"Invalid spec '{t.Name}': must be serializable.");
        
        if (t.IsAbstract)
            throw new InvalidOperationException($"Invalid spec '{t.Name}': must not be abstract.");
        
        if (!t.IsSealed)
            throw new InvalidOperationException($"Invalid spec '{t.Name}': must be sealed.");
    }
}

public abstract class ExecutorBase<THandler, TSpec> 
    where THandler : IHandler
{
    private readonly Dictionary<Type, THandler> _handlers;

    protected ExecutorBase(IEnumerable<THandler> handlers)
    {
        _handlers = new Dictionary<Type, THandler>();
        foreach (THandler h in handlers)
        {
            if (!typeof(TSpec).IsAssignableFrom(h.SpecType))
                continue;
            
            if (_handlers.TryGetValue(h.SpecType, out THandler existing))
                throw new InvalidOperationException(
                    $"Duplicate handler for command spec '{h.SpecType.Name}': " +
                    $"'{existing.GetType().Name}' and '{h.GetType().Name}'. " +
                    $"Only one handler may be registered per spec type.");
            _handlers.Add(h.SpecType, h);
        }
    }
    
    protected THandler GetHandler(TSpec spec)
    {
        if (spec == null)
            throw new ArgumentNullException(nameof(spec));
        
        Type specType = spec.GetType();
        if (!_handlers.TryGetValue(specType, out var handler))
        {
            throw new InvalidOperationException($"Command handler for '{specType.Name}' was not registered.");
        }

        return handler;
    }
}