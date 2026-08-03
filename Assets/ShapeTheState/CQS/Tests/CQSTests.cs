using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using SolarHarmony.CQS;

namespace SolarHarmony.SerializedCommands.Tests
{
    public interface ITestEffectSpec : ICommandSpec {}
    public interface ITestConditionSpec : ICommandSpec {}
    public interface ITestScenarioSpec : ICommandSpec {}

    [Serializable]
    public sealed class HealSpec : ITestEffectSpec
    {
        public int Amount;
    }

    [Serializable]
    public sealed class TeleportSpec : ITestEffectSpec {}

    [Serializable]
    public sealed class GoldSpec : ITestConditionSpec {}

    [Serializable]
    public sealed class WeatherSpec : ITestScenarioSpec {}

    [Serializable]
    public sealed class StoneSpec : ITestConditionSpec {}

    public class NonSerializableSpec : ICommandSpec {}

    [Serializable]
    public abstract class AbstractSpec : ICommandSpec {}

    [Serializable]
    public class NonSealedSpec : ICommandSpec {}

    [Serializable]
    public sealed class ValidSpec : ICommandSpec {}

    public class InvalidEnforcementSpec : ICommandSpec {}

    public sealed class HealCommand : Command<HealSpec>
    {
        public int CallCount;
        public HealSpec LastSpec;

        protected override void Execute(HealSpec spec)
        {
            CallCount++;
            LastSpec = spec;
        }
    }

    public sealed class ThrowingCommand : Command<HealSpec>
    {
        protected override void Execute(HealSpec spec) => throw new InvalidOperationException("handler failed");
    }

    public sealed class InvalidEnforcementCommand : Command<InvalidEnforcementSpec>
    {
        protected override void Execute(InvalidEnforcementSpec spec) {}
    }

    public sealed class HasGoldQuery : Query<GoldSpec, bool>
    {
        protected override bool Execute(GoldSpec spec) => true;
    }

    public sealed class IsRainingQuery : Query<WeatherSpec, bool>
    {
        protected override bool Execute(WeatherSpec spec) => true;
    }

    public sealed class GoldNameQuery : Query<GoldSpec, string>
    {
        protected override string Execute(GoldSpec spec) => "gold";
    }

    public sealed class EffectExecutor : CommandExecutor<ITestEffectSpec>
    {
        public EffectExecutor(List<ICommand> handlers) : base(handlers) {}
        public void Run(ITestEffectSpec spec) => Execute(spec);
    }

    public sealed class ConditionExecutor : QueryExecutor<ITestConditionSpec, bool>
    {
        public ConditionExecutor(List<IQuery> handlers) : base(handlers) {}
        public bool Run(ITestConditionSpec spec) => Execute(spec);
    }

    public sealed class ScenarioExecutor : QueryExecutor<ITestScenarioSpec, bool>
    {
        public ScenarioExecutor(List<IQuery> handlers) : base(handlers) {}
        public bool Run(ITestScenarioSpec spec) => Execute(spec);
    }

    public sealed class SpecHolder : ScriptableObject
    {
        [SerializeReference]
        public List<ITestEffectSpec> Effects;
    }

    public class SerializedCommandsTests
    {
        [Test]
        public void Dispatch_RoutesToCorrectHandler()
        {
            var command = new HealCommand();
            var executor = new EffectExecutor(new List<ICommand> { command });
            var spec = new HealSpec { Amount = 5 };

            executor.Run(spec);

            Assert.AreEqual(1, command.CallCount);
            Assert.AreSame(spec, command.LastSpec);
        }

        [Test]
        public void Dispatch_UnregisteredSpec_ThrowsWithSpecName()
        {
            var executor = new EffectExecutor(new List<ICommand> { new HealCommand() });

            var ex = Assert.Throws<InvalidOperationException>(() => executor.Run(new TeleportSpec()));

            Assert.IsNotNull(ex);
            StringAssert.Contains("TeleportSpec", ex.Message);
        }

        [Test]
        public void Construction_DuplicateHandlerForSpec_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                new EffectExecutor(new List<ICommand> { new HealCommand(), new ThrowingCommand() }));

            Assert.IsNotNull(ex);
            StringAssert.Contains("Duplicate handler", ex.Message);
            StringAssert.Contains("HealSpec", ex.Message);
            StringAssert.Contains("HealCommand", ex.Message);
            StringAssert.Contains("ThrowingCommand", ex.Message);
        }

        [Test]
        public void Execute_RaisesOnExecuted_AfterHandler()
        {
            var command = new HealCommand();
            var executor = new EffectExecutor(new List<ICommand> { command });
            var spec = new HealSpec { Amount = 3 };

            ITestEffectSpec executedSpec = null;
            bool firedAfterHandlerRan = false;
            executor.OnExecuted += s =>
            {
                executedSpec = s;
                firedAfterHandlerRan = command.CallCount == 1;
            };

            executor.Run(spec);

            Assert.AreSame(spec, executedSpec);
            Assert.IsTrue(firedAfterHandlerRan, "OnExecuted must fire after the handler has executed.");
        }

        [Test]
        public void Execute_OnHandlerThrows_EventNotRaised()
        {
            var executor = new EffectExecutor(new List<ICommand> { new ThrowingCommand() });
            bool fired = false;
            executor.OnExecuted += _ => fired = true;

            Assert.Throws<InvalidOperationException>(() => executor.Run(new HealSpec()));
            Assert.IsFalse(fired);
        }

        [Test]
        public void Query_ReturnsResult()
        {
            var executor = new ConditionExecutor(new List<IQuery> { new HasGoldQuery() });

            Assert.IsTrue(executor.Run(new GoldSpec()));
        }

        [Test]
        public void QueryExecutor_WrongResultType_ThrowsAtConstruction()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                new ConditionExecutor(new List<IQuery> { new GoldNameQuery() }));

            Assert.IsNotNull(ex);
            StringAssert.Contains("GoldNameQuery", ex.Message);
            StringAssert.Contains("GoldSpec", ex.Message);
            StringAssert.Contains("String", ex.Message);
            StringAssert.Contains("Boolean", ex.Message);
        }

        [Test]
        public void Execute_NullSpec_ThrowsArgumentNull()
        {
            var executor = new EffectExecutor(new List<ICommand> { new HealCommand() });

            Assert.Throws<ArgumentNullException>(() => executor.Run(null));
        }

        [Test]
        public void MultipleExecutors_SharePoolBySpecIsolation()
        {
            var pool = new List<IQuery> { new HasGoldQuery(), new IsRainingQuery() };
            var conditions = new ConditionExecutor(pool);
            var scenarios = new ScenarioExecutor(pool);

            Assert.IsTrue(conditions.Run(new GoldSpec()));
            Assert.IsTrue(scenarios.Run(new WeatherSpec()));

            var ex = Assert.Throws<InvalidOperationException>(() => conditions.Run(new StoneSpec()));
            Assert.IsNotNull(ex);
            StringAssert.Contains("StoneSpec", ex.Message);
        }

        [Test]
        public void SerializeReference_RoundTripsConcreteSpec()
        {
            var holder = ScriptableObject.CreateInstance<SpecHolder>();
            holder.Effects = new List<ITestEffectSpec> { new HealSpec { Amount = 42 } };

            string json = EditorJsonUtility.ToJson(holder);
            var restored = ScriptableObject.CreateInstance<SpecHolder>();
            EditorJsonUtility.FromJsonOverwrite(json, restored);

            Assert.AreEqual(1, restored.Effects.Count);
            Assert.IsInstanceOf<HealSpec>(restored.Effects[0]);
            Assert.AreEqual(42, ((HealSpec)restored.Effects[0]).Amount);
        }

        [Test]
        public void SpecValidator_NonSerializableSpec_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => SpecValidator.Validate<NonSerializableSpec>());

            Assert.IsNotNull(ex);
            StringAssert.Contains("NonSerializableSpec", ex.Message);
            StringAssert.Contains("serializable", ex.Message);
        }

        [Test]
        public void SpecValidator_AbstractSpec_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => SpecValidator.Validate<AbstractSpec>());

            Assert.IsNotNull(ex);
            StringAssert.Contains("AbstractSpec", ex.Message);
            StringAssert.Contains("abstract", ex.Message);
        }

        [Test]
        public void SpecValidator_NonSealedSpec_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => SpecValidator.Validate<NonSealedSpec>());

            Assert.IsNotNull(ex);
            StringAssert.Contains("NonSealedSpec", ex.Message);
            StringAssert.Contains("sealed", ex.Message);
        }

        [Test]
        public void SpecValidator_ValidSpec_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => SpecValidator.Validate<ValidSpec>());
        }

        [Test]
        public void CommandStaticCtor_InvalidSpec_ThrowsOnInstantiation()
        {
            var ex = Assert.Throws<TypeInitializationException>(() => new InvalidEnforcementCommand());

            Assert.IsNotNull(ex);
            Assert.IsInstanceOf<InvalidOperationException>(ex.InnerException);
            StringAssert.Contains("InvalidEnforcementSpec", ex.InnerException.Message);
        }

        [Test]
        public void Query_UnregisteredSpec_ThrowsWithSpecName()
        {
            var executor = new ConditionExecutor(new List<IQuery> { new HasGoldQuery() });

            var ex = Assert.Throws<InvalidOperationException>(() => executor.Run(new StoneSpec()));

            Assert.IsNotNull(ex);
            StringAssert.Contains("StoneSpec", ex.Message);
        }

        [Test]
        public void ExecuteQuery_NullSpec_ThrowsArgumentNull()
        {
            var executor = new ConditionExecutor(new List<IQuery> { new HasGoldQuery() });

            Assert.Throws<ArgumentNullException>(() => executor.Run(null));
        }
    }
}
