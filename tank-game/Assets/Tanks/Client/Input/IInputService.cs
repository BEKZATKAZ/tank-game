using Tanks.Shared.Input;

namespace Tanks.Client.Input
{
    public interface IInputService<T> where T : unmanaged
    {
        bool IsEnabled { get; }
        InputScheme CurrentScheme { get; }

        T Read();
        void Enable(ushort handle);
        void Disable(ushort handle);
    }
}
