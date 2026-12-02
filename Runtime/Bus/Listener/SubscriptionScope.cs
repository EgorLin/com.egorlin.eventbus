using System;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;

namespace EgorLin.EventBus.Bus
{
    public sealed class SubscriptionScope : IDisposable
    {
        private IEventBusListener _listener;
        private readonly SubscriptionBag _bag;

        public SubscriptionScope(IEventBusListener listener, int initialCapacity = 4)
        {
            _listener = listener ?? throw new ArgumentNullException(nameof(listener));
            _bag = new SubscriptionBag(initialCapacity);
        }

        public int Count => _bag.Count;

        public bool IsDisposed => _bag.IsDisposed;

        public void Subscribe(KeyEvent key, Action callback)
        {
            ThrowIfDisposed();
            _bag.Add(_listener.Subscribe(key, callback));
        }

        public void Subscribe<TState>(KeyEvent key, TState state, Action<TState> callback) where TState : class
        {
            ThrowIfDisposed();
            _bag.Add(_listener.Subscribe(key, state, callback));
        }

        public void Subscribe<T>(KeyEvent<T> key, EventCallback<T> callback)
        {
            ThrowIfDisposed();
            _bag.Add(_listener.Subscribe(key, callback));
        }

        public void Subscribe<T, TState>(KeyEvent<T> key, TState state, EventCallback<TState, T> callback) where TState : class
        {
            ThrowIfDisposed();
            _bag.Add(_listener.Subscribe(key, state, callback));
        }

        public void Add(EventSubscription subscription)
        {
            ThrowIfDisposed();
            _bag.Add(subscription);
        }

        public void Clear()
        {
            _bag.Clear();
        }

        public void Dispose()
        {
            if (_bag.IsDisposed)
            {
                return;
            }

            _bag.Dispose();
            _listener = null;
        }

        private void ThrowIfDisposed()
        {
            if (_bag.IsDisposed)
            {
                throw new ObjectDisposedException(nameof(SubscriptionScope));
            }
        }
    }

    public static class EventBusListenerExtensions
    {
        public static SubscriptionScope CreateScope(this IEventBusListener listener, int initialCapacity = 4)
        {
            return new SubscriptionScope(listener, initialCapacity);
        }
    }
}
