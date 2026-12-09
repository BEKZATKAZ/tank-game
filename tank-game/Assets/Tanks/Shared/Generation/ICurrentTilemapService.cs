namespace Tanks.Shared.Generation
{
    public interface ICurrentTilemapService
    {
        TilemapGenerated? Current { get; }
    }
}
