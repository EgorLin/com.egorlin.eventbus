using System;
using System.Collections.Generic;

namespace EgorLin.EventBus.Subscriptions
{
    public sealed class SubscriptionBag : IDisposable
    {
        private readonly List<EventSubscription> _subscriptions;
        private bool _disposed;

        public SubscriptionBag(int initialCapacity = 4)
        {
            if (initialCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            }

            _subscriptions = new List<EventSubscription>(initialCapacity);
        }

        public int Count => _subscriptions.Count;

        public bool IsDisposed => _disposed;

        public void Add(EventSubscription subscription)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SubscriptionBag));
            }

            if (!subscription.IsValid)
            {
                return;
            }

            _subscriptions.Add(subscription);
        }

        public void Clear()
        {
            for (var i = _subscriptions.Count - 1; i >= 0; i--)
            {
                _subscriptions[i].Dispose();
            }

            _subscriptions.Clear();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Clear();
        }
    }
}
