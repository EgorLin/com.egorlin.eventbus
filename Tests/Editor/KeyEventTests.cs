using EgorLin.EventBus.Keys;
using NUnit.Framework;

namespace EgorLin.EventBus.Tests
{
    [TestFixture]
    public class KeyEventTests
    {
        [Test]
        public void Create_AssignsIncreasingPositiveUniqueIds()
        {
            var voidA = KeyEvent.Create();
            var voidB = KeyEvent.Create("VoidB");

            Assert.IsTrue(voidA.IsValid);
            Assert.IsTrue(voidB.IsValid);
            Assert.IsTrue(voidA.Id > 0);
            Assert.IsTrue(voidB.Id > voidA.Id);

            var typedInt = KeyEvent<int>.Create();
            var typedFloat = KeyEvent<float>.Create("TypedFloat");

            Assert.IsTrue(typedInt.IsValid);
            Assert.IsTrue(typedFloat.IsValid);
            Assert.IsTrue(typedInt.Id > 0);
            Assert.IsTrue(typedFloat.Id > typedInt.Id);
        }

        [Test]
        public void DefaultKeys_AreInvalidWithZeroId()
        {
            KeyEvent defaultVoid = default;
            KeyEvent<int> defaultTyped = default;

            Assert.AreEqual(0, defaultVoid.Id);
            Assert.IsFalse(defaultVoid.IsValid);
            Assert.AreEqual(0, defaultTyped.Id);
            Assert.IsFalse(defaultTyped.IsValid);
        }

        [Test]
        public void Equality_WorksForVoidAndTypedKeys()
        {
            var voidA1 = KeyEvent.Create("A");
            var voidA2 = voidA1;
            var voidB = KeyEvent.Create("B");

            Assert.IsTrue(voidA1.Equals(voidA2));
            Assert.IsTrue(voidA1.Equals((object)voidA2));
            Assert.IsTrue(voidA1 == voidA2);
            Assert.IsFalse(voidA1 != voidA2);
            Assert.AreEqual(voidA1.GetHashCode(), voidA2.GetHashCode());

            Assert.IsFalse(voidA1.Equals(voidB));
            Assert.IsTrue(voidA1 != voidB);

            var typedA1 = KeyEvent<string>.Create("TA");
            var typedA2 = typedA1;
            var typedB = KeyEvent<string>.Create("TB");

            Assert.IsTrue(typedA1.Equals(typedA2));
            Assert.IsTrue(typedA1.Equals((object)typedA2));
            Assert.IsTrue(typedA1 == typedA2);
            Assert.IsFalse(typedA1 != typedA2);
            Assert.AreEqual(typedA1.GetHashCode(), typedA2.GetHashCode());

            Assert.IsFalse(typedA1.Equals(typedB));
            Assert.IsTrue(typedA1 != typedB);
        }

        [Test]
        public void ToString_IncludesDebugNameInDebugOrFallback()
        {
            var namedVoid = KeyEvent.Create("OnTestVoid");
            var unnamedVoid = KeyEvent.Create();
            KeyEvent invalidVoid = default;

            var namedTyped = KeyEvent<int>.Create("OnTestTyped");
            var unnamedTyped = KeyEvent<int>.Create();
            KeyEvent<int> invalidTyped = default;

#if UNITY_EDITOR || DEBUG
            Assert.AreEqual("OnTestVoid", namedVoid.ToString());
            Assert.AreEqual("OnTestTyped", namedTyped.ToString());
#else
            Assert.AreEqual($"KeyEvent({namedVoid.Id})", namedVoid.ToString());
            Assert.AreEqual($"KeyEvent<Int32>({namedTyped.Id})", namedTyped.ToString());
#endif

            Assert.AreEqual($"KeyEvent({unnamedVoid.Id})", unnamedVoid.ToString());
            Assert.AreEqual("KeyEvent(Invalid)", invalidVoid.ToString());

            Assert.AreEqual($"KeyEvent<Int32>({unnamedTyped.Id})", unnamedTyped.ToString());
            Assert.AreEqual("KeyEvent<Int32>(Invalid)", invalidTyped.ToString());
        }
    }
}
