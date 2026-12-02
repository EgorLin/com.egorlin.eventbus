using EgorLin.EventBus.Keys;

namespace EgorLin.EventBus.Bus
{
    public interface IEventBusPublisher
    {
        void Publish(KeyEvent key);
        void Publish<T>(KeyEvent<T> key, in T value);
    }
}
