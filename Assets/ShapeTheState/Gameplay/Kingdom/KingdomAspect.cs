namespace ShapeTheState.Gameplay.Kingdom
{
    public class KingdomAspect
    {
        public KingdomAspectSO Config;
        public int Value;
        
        public KingdomAspect(KingdomAspectSO config)
        {
            Config = config;
            Value = config.StartingValue;
        }
    }
}