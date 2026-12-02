using System;
using EgorLin.EventBus.Containers;

namespace EgorLin.EventBus.Subscriptions
{
    public readonly struct EventSubscription : IDisposable, IEquatable<EventSubscription>
    {
        private readonly IEventContainer _container;
        private readonly int _token;

        internal EventSubscription(IEventContainer container, int token)
        {
            _container = container;
            _token = token;
        }

        public bool IsValid => _container != null && _token > 0;

        public void Dispose()
        {
            _container?.Remove(_token);
        }

        public bool Equals(EventSubscription other)
        {
            return ReferenceEquals(_container, other._container) && _token == other._token;
        }

        public override bool Equals(object obj)
        {
            return obj is EventSubscription other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((_container != null ? _container.GetHashCode() : 0) * 397) ^ _token;
            }
        }

        public static bool operator ==(EventSubscription left, EventSubscription right) => left.Equals(right);

        public static bool operator !=(EventSubscription left, EventSubscription right) => !left.Equals(right);
    }
}
