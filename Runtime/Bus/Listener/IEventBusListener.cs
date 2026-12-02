using System;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;

namespace EgorLin.EventBus.Bus
{
    public interface IEventBusListener
    {
        EventSubscription Subscribe(KeyEvent key, Action callback);
        EventSubscription Subscribe<TState>(KeyEvent key, TState state, Action<TState> callback) where TState : class;
        EventSubscription Subscribe<T>(KeyEvent<T> key, EventCallback<T> callback);
        EventSubscription Subscribe<T, TState>(KeyEvent<T> key, TState state, EventCallback<TState, T> callback) where TState : class;
    }
}
