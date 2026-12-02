using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace EgorLin.EventBus.Buffers
{
    public readonly struct ReadOnlyEventList<T>
    {
        private readonly T[] _array;
        private readonly int _count;

#if UNITY_EDITOR || DEBUG
        private readonly EventBuffer<T> _owner;
        private readonly int _version;
#endif

        public static ReadOnlyEventList<T> Empty => default;

        internal ReadOnlyEventList(T[] array, int count, EventBuffer<T> owner)
        {
            _array = array;
            _count = count;
#if UNITY_EDITOR || DEBUG
            _owner = owner;
            _version = owner != null ? owner.Version : 0;
#endif
        }

        private ReadOnlyEventList(T[] array, int count)
        {
            _array = array;
            _count = count;
#if UNITY_EDITOR || DEBUG
            _owner = null;
            _version = 0;
#endif
        }

        public static ReadOnlyEventList<T> From(T[] array)
        {
            if (array == null)
            {
                throw new ArgumentNullException(nameof(array));
            }

            return new ReadOnlyEventList<T>(array, array.Length);
        }

        public static ReadOnlyEventList<T> From(T[] array, int count)
        {
            if (array == null)
            {
                throw new ArgumentNullException(nameof(array));
            }

            if ((uint)count > (uint)array.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            return new ReadOnlyEventList<T>(array, count);
        }

        public int Count
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                ValidateVersion();
#endif
                return _count;
            }
        }

        public bool IsEmpty => Count == 0;

        public ref readonly T this[int index]
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                ValidateVersion();
#endif
                if ((uint)index >= (uint)_count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return ref _array[index];
            }
        }

        public ReadOnlySpan<T> AsSpan()
        {
#if UNITY_EDITOR || DEBUG
            ValidateVersion();
#endif
            return _count == 0 ? ReadOnlySpan<T>.Empty : new ReadOnlySpan<T>(_array, 0, _count);
        }

        public void CopyTo(Span<T> destination)
        {
            AsSpan().CopyTo(destination);
        }

        public void CopyTo(List<T> destination)
        {
#if UNITY_EDITOR || DEBUG
            ValidateVersion();
#endif
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (_count == 0)
            {
                return;
            }

            if (destination.Capacity < destination.Count + _count)
            {
                destination.Capacity = destination.Count + _count;
            }

            for (var i = 0; i < _count; i++)
            {
                destination.Add(_array[i]);
            }
        }

        public T[] ToArray()
        {
#if UNITY_EDITOR || DEBUG
            ValidateVersion();
#endif
            if (_count == 0)
            {
                return Array.Empty<T>();
            }

            var copy = new T[_count];
            Array.Copy(_array, 0, copy, 0, _count);
            return copy;
        }

        public Enumerator GetEnumerator()
        {
#if UNITY_EDITOR || DEBUG
            ValidateVersion();
            return new Enumerator(_array, _count, _owner, _version);
#else
            return new Enumerator(_array, _count);
#endif
        }

#if UNITY_EDITOR || DEBUG
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ValidateVersion()
        {
            if (_owner != null && _owner.Version != _version)
            {
                throw new InvalidOperationException(
                    "ReadOnlyEventList was accessed after its backing EventBuffer was modified, cleared, or disposed.");
            }
        }
#endif

        public struct Enumerator
        {
            private readonly T[] _array;
            private readonly int _count;
            private int _index;

#if UNITY_EDITOR || DEBUG
            private readonly EventBuffer<T> _owner;
            private readonly int _version;
#endif

#if UNITY_EDITOR || DEBUG
            internal Enumerator(T[] array, int count, EventBuffer<T> owner, int version)
            {
                _array = array;
                _count = count;
                _index = -1;
                _owner = owner;
                _version = version;
            }
#else
            internal Enumerator(T[] array, int count)
            {
                _array = array;
                _count = count;
                _index = -1;
            }
#endif

            public bool MoveNext()
            {
#if UNITY_EDITOR || DEBUG
                if (_owner != null && _owner.Version != _version)
                {
                    throw new InvalidOperationException(
                        "ReadOnlyEventList was accessed after its backing EventBuffer was modified, cleared, or disposed.");
                }
#endif
                var next = _index + 1;
                if (next >= _count)
                {
                    return false;
                }

                _index = next;
                return true;
            }

            public ref readonly T Current
            {
                get
                {
#if UNITY_EDITOR || DEBUG
                    if (_owner != null && _owner.Version != _version)
                    {
                        throw new InvalidOperationException(
                            "ReadOnlyEventList was accessed after its backing EventBuffer was modified, cleared, or disposed.");
                    }
#endif
                    return ref _array[_index];
                }
            }
        }
    }
}
