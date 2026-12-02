using System;
using System.Collections.Generic;
using System.Threading;

namespace EgorLin.EventBus.Keys
{
    internal static class KeyEventIdGenerator
    {
        private static int _nextVoidId;
        private static int _nextTypedId;

        public static int NextVoidId() => Interlocked.Increment(ref _nextVoidId);
        public static int NextTypedId() => Interlocked.Increment(ref _nextTypedId);

#if UNITY_EDITOR || DEBUG
        private static readonly object DebugNamesLock = new();
        private static readonly Dictionary<int, string> VoidDebugNames = new();
        private static readonly Dictionary<int, string> TypedDebugNames = new();

        public static void RegisterVoidDebugName(int id, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            lock (DebugNamesLock)
            {
                VoidDebugNames[id] = name;
            }
        }

        public static void RegisterTypedDebugName(int id, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            lock (DebugNamesLock)
            {
                TypedDebugNames[id] = name;
            }
        }

        public static string GetVoidDebugName(int id)
        {
            lock (DebugNamesLock)
            {
                return VoidDebugNames.TryGetValue(id, out var name) ? name : null;
            }
        }

        public static string GetTypedDebugName(int id)
        {
            lock (DebugNamesLock)
            {
                return TypedDebugNames.TryGetValue(id, out var name) ? name : null;
            }
        }
#endif
    }

    public readonly struct KeyEvent : IEquatable<KeyEvent>
    {
        public readonly int Id;

        public bool IsValid => Id > 0;

        private KeyEvent(int id)
        {
            Id = id;
        }

        public static KeyEvent Create(string debugName = null)
        {
            var id = KeyEventIdGenerator.NextVoidId();
#if UNITY_EDITOR || DEBUG
            KeyEventIdGenerator.RegisterVoidDebugName(id, debugName);
#endif
            return new KeyEvent(id);
        }

        public bool Equals(KeyEvent other) => Id == other.Id;

        public override bool Equals(object obj) => obj is KeyEvent other && Equals(other);

        public override int GetHashCode() => Id;

        public static bool operator ==(KeyEvent left, KeyEvent right) => left.Id == right.Id;

        public static bool operator !=(KeyEvent left, KeyEvent right) => left.Id != right.Id;

        public override string ToString()
        {
#if UNITY_EDITOR || DEBUG
            if (Id > 0)
            {
                var debugName = KeyEventIdGenerator.GetVoidDebugName(Id);
                if (debugName != null)
                {
                    return debugName;
                }
            }
#endif
            return Id > 0 ? $"KeyEvent({Id})" : "KeyEvent(Invalid)";
        }
    }

    public readonly struct KeyEvent<T> : IEquatable<KeyEvent<T>>
    {
        public readonly int Id;

        public bool IsValid => Id > 0;

        private KeyEvent(int id)
        {
            Id = id;
        }

        public static KeyEvent<T> Create(string debugName = null)
        {
            var id = KeyEventIdGenerator.NextTypedId();
#if UNITY_EDITOR || DEBUG
            KeyEventIdGenerator.RegisterTypedDebugName(id, debugName);
#endif
            return new KeyEvent<T>(id);
        }

        public bool Equals(KeyEvent<T> other) => Id == other.Id;

        public override bool Equals(object obj) => obj is KeyEvent<T> other && Equals(other);

        public override int GetHashCode() => Id;

        public static bool operator ==(KeyEvent<T> left, KeyEvent<T> right) => left.Id == right.Id;

        public static bool operator !=(KeyEvent<T> left, KeyEvent<T> right) => left.Id != right.Id;

        public override string ToString()
        {
#if UNITY_EDITOR || DEBUG
            if (Id > 0)
            {
                var debugName = KeyEventIdGenerator.GetTypedDebugName(Id);
                if (debugName != null)
                {
                    return debugName;
                }
            }
#endif
            return Id > 0 ? $"KeyEvent<{typeof(T).Name}>({Id})" : $"KeyEvent<{typeof(T).Name}>(Invalid)";
        }
    }
}
