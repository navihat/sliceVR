namespace SliceVR.Core
{
    public interface IDisplayLayout
    {
        bool SingleScreen { get; }
        float SpacingMm { get; }
        bool TrySetSingleScreen(bool single);
    }
}
