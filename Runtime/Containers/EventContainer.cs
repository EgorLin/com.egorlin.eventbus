using System;
using System.Runtime.CompilerServices;

namespace EgorLin.EventBus.Containers
{
    internal delegate void StatefulEventInvoker<T>(Delegate callback, object state, in T value);

    internal static class StatefulInvoker<TState, T> where TState : class
    {
        public static readonly StatefulEventInvoker<T> Invoke = Execute;

        private static void Execute(Delegate callback, object state, in T value)
        {
            ((EventCallback<TState, T>)callback)((TState)state, in value);
        }
    }

    internal static class StatefulInvoker<TState> where TState : class
    {
        public static readonly Action<Delegate, object> Invoke = Execute;

        private static void Execute(Delegate callback, object state)
        {
            ((Action<TState>)callback)((TState)state);
        }
    }

    internal sealed class EventContainer<T> : IEventContainer
    {
        private struct Entry
        {
            public int Token;
            public EventCallback<T> Callback;
            public Delegate StateCallback;
            public object State;
            public StatefulEventInvoker<T> Invoker;
        }

        private Entry[] _entries = new Entry[2];
        private int _count;
        private int _activeCount;
        private int _nextToken;
        private int _invokeDepth;
        private bool _hasRemovals;

        public int ListenerCount => _activeCount;

        public int Add(EventCallback<T> callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            EnsureCapacity();

            var token = ++_nextToken;
            _entries[_count++] = new Entry
            {
                Token = token,
                Callback = callback
            };
            _activeCount++;

            return token;
        }

        public int Add<TState>(TState state, EventCallback<TState, T> callback) where TState : class
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            EnsureCapacity();

            var token = ++_nextToken;
            _entries[_count++] = new Entry
            {
                Token = token,
                StateCallback = callback,
                State = state,
                Invoker = StatefulInvoker<TState, T>.Invoke
            };
            _activeCount++;

            return token;
        }

        public void Remove(int token)
        {
            if (token <= 0)
            {
                return;
            }

            for (var i = 0; i < _count; i++)
            {
                if (_entries[i].Token != token)
                {
                    continue;
                }

                _activeCount--;

                if (_invokeDepth > 0)
                {
                    _entries[i] = default;
                    _hasRemovals = true;
                }
                else
                {
                    _count--;
                    if (i < _count)
                    {
                        Array.Copy(_entries, i + 1, _entries, i, _count - i);
                    }

                    _entries[_count] = default;
                }

                return;
            }
        }

        public void Invoke(in T value)
        {
            if (_activeCount == 0)
            {
                return;
            }

            var count = _count;
            _invokeDepth++;

            try
            {
                for (var i = 0; i < count; i++)
                {
                    var entry = _entries[i];
                    if (entry.Callback != null)
                    {
                        entry.Callback(in value);
                    }
                    else if (entry.Invoker != null)
                    {
                        entry.Invoker(entry.StateCallback, entry.State, in value);
                    }
                }
            }
            finally
            {
                _invokeDepth--;

                if (_invokeDepth == 0 && _hasRemovals)
                {
                    Compact();
                }
            }
        }

        public void Clear()
        {
            if (_count == 0)
            {
                return;
            }

            Array.Clear(_entries, 0, _count);
            _activeCount = 0;

            if (_invokeDepth > 0)
            {
                _hasRemovals = true;
                return;
            }

            _count = 0;
            _hasRemovals = false;
        }

        private void Compact()
        {
            var write = 0;
            for (var read = 0; read < _count; read++)
            {
                if (_entries[read].Token == 0)
                {
                    continue;
                }

                if (write != read)
                {
                    _entries[write] = _entries[read];
                }

                write++;
            }

            if (write < _count)
            {
                Array.Clear(_entries, write, _count - write);
            }

            _count = write;
            _hasRemovals = false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnsureCapacity()
        {
            if (_count < _entries.Length)
            {
                return;
            }

            var nextSize = _entries.Length == 0 ? 2 : _entries.Length * 2;
            var next = new Entry[nextSize];
            if (_count > 0)
            {
                Array.Copy(_entries, 0, next, 0, _count);
            }

            _entries = next;
        }
    }

    internal sealed class EventContainer : IEventContainer
    {
        private struct Entry
        {
            public int Token;
            public Action Callback;
            public Delegate StateCallback;
            public object State;
            public Action<Delegate, object> Invoker;
        }

        private Entry[] _entries = new Entry[2];
        private int _count;
        private int _activeCount;
        private int _nextToken;
        private int _invokeDepth;
        private bool _hasRemovals;

        public int ListenerCount => _activeCount;

        public int Add(Action callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            EnsureCapacity();

            var token = ++_nextToken;
            _entries[_count++] = new Entry
            {
                Token = token,
                Callback = callback
            };
            _activeCount++;

            return token;
        }

        public int Add<TState>(TState state, Action<TState> callback) where TState : class
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            EnsureCapacity();

            var token = ++_nextToken;
            _entries[_count++] = new Entry
            {
                Token = token,
                StateCallback = callback,
                State = state,
                Invoker = StatefulInvoker<TState>.Invoke
            };
            _activeCount++;

            return token;
        }

        public void Remove(int token)
        {
            if (token <= 0)
            {
                return;
            }

            for (var i = 0; i < _count; i++)
            {
                if (_entries[i].Token != token)
                {
                    continue;
                }

                _activeCount--;

                if (_invokeDepth > 0)
                {
                    _entries[i] = default;
                    _hasRemovals = true;
                }
                else
                {
                    _count--;
                    if (i < _count)
                    {
                        Array.Copy(_entries, i + 1, _entries, i, _count - i);
                    }

                    _entries[_count] = default;
                }

                return;
            }
        }

        public void Invoke()
        {
            if (_activeCount == 0)
            {
                return;
            }

            var count = _count;
            _invokeDepth++;

            try
            {
                for (var i = 0; i < count; i++)
                {
                    var entry = _entries[i];
                    if (entry.Callback != null)
                    {
                        entry.Callback();
                    }
                    else if (entry.Invoker != null)
                    {
                        entry.Invoker(entry.StateCallback, entry.State);
                    }
                }
            }
            finally
            {
                _invokeDepth--;

                if (_invokeDepth == 0 && _hasRemovals)
                {
                    Compact();
                }
            }
        }

        public void Clear()
        {
            if (_count == 0)
            {
                return;
            }

            Array.Clear(_entries, 0, _count);
            _activeCount = 0;

            if (_invokeDepth > 0)
            {
                _hasRemovals = true;
                return;
            }

            _count = 0;
            _hasRemovals = false;
        }

        private void Compact()
        {
            var write = 0;
            for (var read = 0; read < _count; read++)
            {
                if (_entries[read].Token == 0)
                {
                    continue;
                }

                if (write != read)
                {
                    _entries[write] = _entries[read];
                }

                write++;
            }

            if (write < _count)
            {
                Array.Clear(_entries, write, _count - write);
            }

            _count = write;
            _hasRemovals = false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnsureCapacity()
        {
            if (_count < _entries.Length)
            {
                return;
            }

            var nextSize = _entries.Length == 0 ? 2 : _entries.Length * 2;
            var next = new Entry[nextSize];
            if (_count > 0)
            {
                Array.Copy(_entries, 0, next, 0, _count);
            }

            _entries = next;
        }
    }
}
