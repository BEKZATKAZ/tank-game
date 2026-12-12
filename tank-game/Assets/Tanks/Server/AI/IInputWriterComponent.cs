namespace Tanks.Server.AI
{
    public interface IInputWriterComponent<T>
    {
        void Write(T input);
    }
}
