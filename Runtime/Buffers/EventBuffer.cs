using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace EgorLin.EventBus.Buffers
{
    public sealed class EventBuffer<T> : IDisposable
    {
        private const int DefaultCapacity = 4;
        private const int MaxPoolSize = 32;

        private static readonly Stack<EventBuffer<T>> Pool = new();

        private T[] _items;
        private int _count;
        private bool _isRented;

#if UNITY_EDITOR || DEBUG
        private int _version;
        private bool _inPool;

        internal int Version => _version;
#endif

        public EventBuffer(int capacity = DefaultCapacity)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _items = capacity > 0 ? new T[capacity] : Array.Empty<T>();
        }

        public static EventBuffer<T> Rent(int minCapacity = 0)
        {
            if (minCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minCapacity));
            }

            EventBuffer<T> buffer;
            if (Pool.Count > 0)
            {
                buffer = Pool.Pop();
            }
            else
            {
                var initialCapacity = minCapacity > DefaultCapacity ? minCapacity : DefaultCapacity;
                buffer = new EventBuffer<T>(initialCapacity);
            }

            buffer.EnsureCapacity(minCapacity);
            buffer._isRented = true;

#if UNITY_EDITOR || DEBUG
            buffer._inPool = false;
            buffer._version++;
#endif
            return buffer;
        }

        public int Count
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                ThrowIfDisposed();
#endif
                return _count;
            }
        }

        public void Add(in T item)
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            if (_count == _items.Length)
            {
                EnsureCapacity(_count + 1);
            }

            _items[_count++] = item;

#if UNITY_EDITOR || DEBUG
            _version++;
#endif
        }

        public void AddRange(ReadOnlySpan<T> items)
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            if (items.IsEmpty)
            {
                return;
            }

            EnsureCapacity(_count + items.Length);
            items.CopyTo(_items.AsSpan(_count));
            _count += items.Length;

#if UNITY_EDITOR || DEBUG
            _version++;
#endif
        }

        public void AddRange(List<T> items)
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (items.Count == 0)
            {
                return;
            }

            EnsureCapacity(_count + items.Count);
            items.CopyTo(0, _items, _count, items.Count);
            _count += items.Count;

#if UNITY_EDITOR || DEBUG
            _version++;
#endif
        }

        public void Clear()
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            if (_count > 0 && RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            {
                Array.Clear(_items, 0, _count);
            }

            _count = 0;

#if UNITY_EDITOR || DEBUG
            _version++;
#endif
        }

        public ReadOnlyEventList<T> AsReadOnly()
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            return new ReadOnlyEventList<T>(_items, _count, this);
        }

        public ReadOnlySpan<T> AsSpan()
        {
#if UNITY_EDITOR || DEBUG
            ThrowIfDisposed();
#endif
            return _count == 0 ? ReadOnlySpan<T>.Empty : new ReadOnlySpan<T>(_items, 0, _count);
        }

        public void Dispose()
        {
#if UNITY_EDITOR || DEBUG
            if (_inPool)
            {
                return;
            }
#endif
            if (_count > 0 && RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            {
                Array.Clear(_items, 0, _count);
            }

            _count = 0;

#if UNITY_EDITOR || DEBUG
            _version++;
#endif
            if (_isRented)
            {
                _isRented = false;

                if (Pool.Count < MaxPoolSize)
                {
#if UNITY_EDITOR || DEBUG
                    _inPool = true;
#endif
                    Pool.Push(this);
                }
            }
        }

        private void EnsureCapacity(int required)
        {
            if (required <= _items.Length)
            {
                return;
            }

            var grown = _items.Length == 0 ? DefaultCapacity : _items.Length * 2;
            if (grown < required)
            {
                grown = required;
            }

            var next = new T[grown];
            if (_count > 0)
            {
                Array.Copy(_items, 0, next, 0, _count);
            }

            _items = next;
        }

#if UNITY_EDITOR || DEBUG
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfDisposed()
        {
            if (_inPool)
            {
                throw new ObjectDisposedException(nameof(EventBuffer<T>));
            }
        }
#endif
    }
}
