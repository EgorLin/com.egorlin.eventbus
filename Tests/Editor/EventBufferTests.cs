using System;
using System.Collections.Generic;
using EgorLin.EventBus.Buffers;
using NUnit.Framework;

namespace EgorLin.EventBus.Tests
{
    [TestFixture]
    public class EventBufferTests
    {
        [Test]
        public void Rent_AddPastDefaultCapacity_ReadsAllViewsCorrectly()
        {
            using var buffer = EventBuffer<int>.Rent();
            for (var i = 0; i < 10; i++)
            {
                buffer.Add(i * 10);
            }

            Assert.AreEqual(10, buffer.Count);

            var ro = buffer.AsReadOnly();
            Assert.AreEqual(10, ro.Count);
            Assert.IsFalse(ro.IsEmpty);
            Assert.AreEqual(30, ro[3]);

            var sum = 0;
            foreach (ref readonly var item in ro)
            {
                sum += item;
            }
            Assert.AreEqual(450, sum);

            var span = ro.AsSpan();
            Assert.AreEqual(10, span.Length);
            Assert.AreEqual(90, span[9]);

            var spanCopy = new int[10];
            ro.CopyTo(spanCopy);
            Assert.AreEqual(40, spanCopy[4]);

            var listCopy = new List<int>();
            ro.CopyTo(listCopy);
            Assert.AreEqual(10, listCopy.Count);
            Assert.AreEqual(70, listCopy[7]);

            var arrayCopy = ro.ToArray();
            Assert.AreEqual(10, arrayCopy.Length);
            Assert.AreEqual(80, arrayCopy[8]);
        }

        [Test]
        public void Rent_DoubleDispose_IsSafeAndDoesNotCorruptPool()
        {
            var first = EventBuffer<int>.Rent();
            first.Add(42);
            first.Dispose();
            Assert.DoesNotThrow(() => first.Dispose());

            using var second = EventBuffer<int>.Rent();
            Assert.AreEqual(0, second.Count);
            second.Add(99);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual(99, second.AsReadOnly()[0]);
        }

        [Test]
        public void ReusableBuffer_ClearAndReuse_WorksAcrossFrames()
        {
            var buffer = new EventBuffer<string>(2);

            buffer.Add("a");
            buffer.Add("b");
            buffer.Add("c");
            Assert.AreEqual(3, buffer.AsReadOnly().Count);

            buffer.Clear();
            Assert.AreEqual(0, buffer.Count);
            Assert.IsTrue(buffer.AsReadOnly().IsEmpty);

            buffer.Add("x");
            Assert.AreEqual(1, buffer.AsReadOnly().Count);
            Assert.AreEqual("x", buffer.AsReadOnly()[0]);

            buffer.Dispose();
        }

        [Test]
        public void AddRange_SpanAndList_WorkAndValidateNull()
        {
            using var buffer = EventBuffer<int>.Rent();

            ReadOnlySpan<int> span = stackalloc int[] { 1, 2, 3 };
            buffer.AddRange(span);
            buffer.AddRange(ReadOnlySpan<int>.Empty);

            var list = new List<int> { 4, 5 };
            buffer.AddRange(list);
            buffer.AddRange(new List<int>());

            Assert.Throws<ArgumentNullException>(() => buffer.AddRange((List<int>)null));

            var ro = buffer.AsReadOnly();
            Assert.AreEqual(5, ro.Count);
            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(i + 1, ro[i]);
            }
        }

        [Test]
        public void ReadOnlyEventList_EmptyFromAndBounds_WorkCorrectly()
        {
            var empty = ReadOnlyEventList<int>.Empty;
            Assert.AreEqual(0, empty.Count);
            Assert.IsTrue(empty.IsEmpty);
            Assert.AreEqual(0, empty.AsSpan().Length);
            Assert.AreEqual(0, empty.ToArray().Length);
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = empty[0]; });

            var arr = new[] { 10, 20, 30 };
            var full = ReadOnlyEventList<int>.From(arr);
            Assert.AreEqual(3, full.Count);
            Assert.AreEqual(20, full[1]);

            var partial = ReadOnlyEventList<int>.From(arr, 2);
            Assert.AreEqual(2, partial.Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = partial[2]; });
            Assert.Throws<ArgumentNullException>(() => ReadOnlyEventList<int>.From(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReadOnlyEventList<int>.From(arr, 4));
        }

#if UNITY_EDITOR || DEBUG
        [Test]
        public void DebugVersionValidation_ThrowsOnReadAfterAddClearOrDispose()
        {
            var buffer = EventBuffer<int>.Rent();
            buffer.Add(1);
            var staleAfterAdd = buffer.AsReadOnly();

            buffer.Add(2);
            Assert.Throws<InvalidOperationException>(() => { _ = staleAfterAdd.Count; });
            Assert.Throws<InvalidOperationException>(() => { _ = staleAfterAdd[0]; });
            Assert.Throws<InvalidOperationException>(() => staleAfterAdd.GetEnumerator());
            Assert.Throws<InvalidOperationException>(() => staleAfterAdd.AsSpan());
            Assert.Throws<InvalidOperationException>(() => staleAfterAdd.ToArray());
            Assert.Throws<InvalidOperationException>(() => staleAfterAdd.CopyTo(new List<int>()));

            var staleAfterClear = buffer.AsReadOnly();
            buffer.Clear();
            Assert.Throws<InvalidOperationException>(() => { _ = staleAfterClear.Count; });

            buffer.Add(3);
            var staleAfterDispose = buffer.AsReadOnly();
            buffer.Dispose();
            Assert.Throws<InvalidOperationException>(() => { _ = staleAfterDispose.Count; });
            Assert.Throws<ObjectDisposedException>(() => buffer.Add(4));
        }
#endif
    }
}
