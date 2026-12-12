namespace Tanks.Shared.Input
{
    public interface IInputProviderComponent<T>
    {
        InputScheme CurrentScheme { get; }

        T Read();
    }
}
