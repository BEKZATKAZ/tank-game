namespace Tanks.Shared.Entities.Health
{
    public sealed class InfiniteHealthBehaviour : HealthBehaviour
    {
        protected override bool HasInfiniteHealth => true;
    }
}
