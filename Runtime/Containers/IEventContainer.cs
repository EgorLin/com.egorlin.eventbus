namespace EgorLin.EventBus.Containers
{
    internal interface IEventContainer
    {
        int ListenerCount { get; }
        void Remove(int token);
        void Clear();
    }
}
