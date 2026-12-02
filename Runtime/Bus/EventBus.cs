using System;
using System.Runtime.CompilerServices;
using EgorLin.EventBus.Containers;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;

namespace EgorLin.EventBus.Bus
{
    public sealed class EventBus : IEventBusListener, IEventBusPublisher, IDisposable
    {
        private EventContainer[] _voidContainers = Array.Empty<EventContainer>();
        private IEventContainer[] _typedContainers = Array.Empty<IEventContainer>();

        public EventSubscription Subscribe(KeyEvent key, Action callback)
        {
            ValidateKey(key.IsValid, nameof(key));
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var container = GetOrCreate(key);
            var token = container.Add(callback);
            return new EventSubscription(container, token);
        }

        public EventSubscription Subscribe<TState>(KeyEvent key, TState state, Action<TState> callback) where TState : class
        {
            ValidateKey(key.IsValid, nameof(key));
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var container = GetOrCreate(key);
            var token = container.Add(state, callback);
            return new EventSubscription(container, token);
        }

        public EventSubscription Subscribe<T>(KeyEvent<T> key, EventCallback<T> callback)
        {
            ValidateKey(key.IsValid, nameof(key));
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var container = GetOrCreate(key);
            var token = container.Add(callback);
            return new EventSubscription(container, token);
        }

        public EventSubscription Subscribe<T, TState>(KeyEvent<T> key, TState state, EventCallback<TState, T> callback) where TState : class
        {
            ValidateKey(key.IsValid, nameof(key));
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var container = GetOrCreate(key);
            var token = container.Add(state, callback);
            return new EventSubscription(container, token);
        }

        public void Publish(KeyEvent key)
        {
            var index = key.Id - 1;
            var containers = _voidContainers;
            if ((uint)index < (uint)containers.Length)
            {
                containers[index]?.Invoke();
            }
        }

        public void Publish<T>(KeyEvent<T> key, in T value)
        {
            var index = key.Id - 1;
            var containers = _typedContainers;
            if ((uint)index < (uint)containers.Length)
            {
                var container = containers[index];
                if (container != null)
                {
                    ((EventContainer<T>)container).Invoke(in value);
                }
            }
        }

        public void Clear()
        {
            for (var i = 0; i < _voidContainers.Length; i++)
            {
                _voidContainers[i]?.Clear();
            }

            for (var i = 0; i < _typedContainers.Length; i++)
            {
                _typedContainers[i]?.Clear();
            }
        }

        public void Dispose()
        {
            Clear();
        }

#if UNITY_EDITOR || DEBUG
        public int GetListenerCount(KeyEvent key)
        {
            var index = key.Id - 1;
            if ((uint)index >= (uint)_voidContainers.Length)
            {
                return 0;
            }

            var container = _voidContainers[index];
            return container != null ? container.ListenerCount : 0;
        }

        public int GetListenerCount<T>(KeyEvent<T> key)
        {
            var index = key.Id - 1;
            if ((uint)index >= (uint)_typedContainers.Length)
            {
                return 0;
            }

            var container = _typedContainers[index];
            return container != null ? container.ListenerCount : 0;
        }

        public int TotalListenerCount
        {
            get
            {
                var total = 0;

                for (var i = 0; i < _voidContainers.Length; i++)
                {
                    var container = _voidContainers[i];
                    if (container != null)
                    {
                        total += container.ListenerCount;
                    }
                }

                for (var i = 0; i < _typedContainers.Length; i++)
                {
                    var container = _typedContainers[i];
                    if (container != null)
                    {
                        total += container.ListenerCount;
                    }
                }

                return total;
            }
        }
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private EventContainer GetOrCreate(KeyEvent key)
        {
            var index = key.Id - 1;
            if (index >= _voidContainers.Length)
            {
                Grow(ref _voidContainers, index + 1);
            }

            var container = _voidContainers[index];
            if (container == null)
            {
                container = new EventContainer();
                _voidContainers[index] = container;
            }

            return container;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private EventContainer<T> GetOrCreate<T>(KeyEvent<T> key)
        {
            var index = key.Id - 1;
            if (index >= _typedContainers.Length)
            {
                Grow(ref _typedContainers, index + 1);
            }

            var raw = _typedContainers[index];
            if (raw == null)
            {
                var created = new EventContainer<T>();
                _typedContainers[index] = created;
                return created;
            }

            return (EventContainer<T>)raw;
        }

        private static void Grow<TContainer>(ref TContainer[] array, int requiredLength)
        {
            var nextLength = array.Length == 0 ? 8 : array.Length * 2;
            while (nextLength < requiredLength)
            {
                nextLength *= 2;
            }

            var next = new TContainer[nextLength];
            if (array.Length > 0)
            {
                Array.Copy(array, 0, next, 0, array.Length);
            }

            array = next;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ValidateKey(bool isValid, string paramName)
        {
            if (!isValid)
            {
                throw new ArgumentException("KeyEvent is not initialized (use KeyEvent.Create).", paramName);
            }
        }
    }
}
