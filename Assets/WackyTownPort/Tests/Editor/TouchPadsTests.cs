using NUnit.Framework;
using System.Collections.Generic;
using WackyTown.Driving;

namespace WackyTown.Tests
{
    // The pads let go of a finger the screen no longer reports as down, so a missed release cannot leave the gas held open.
    public sealed class TouchPadsTests
    {
        // An 800 by 400 screen with no safe area: the unit is 4 px, so the gas pedal is the box from x 704 to 784 and y 20 to 148.
        const double GasX = 744, GasY = 84;

        static TouchPads NewPads() => new TouchPads(TouchPads.Layout(800, 400, 0, 0, 0));

        [Test]
        public void FingerOnGasHoldsItUntilItLifts()
        {
            var pads = NewPads();
            pads.Down(1, GasX, GasY);
            Assert.IsTrue(pads.Gas, "A finger on the gas pedal should hold gas.");
            pads.Up(1);
            Assert.IsFalse(pads.Gas, "Lifting the finger should let go of gas.");
        }

        [Test]
        public void FingerThatTheScreenNoLongerReportsLetsGo()
        {
            var pads = NewPads();
            pads.Down(1, GasX, GasY);
            pads.Keep(new HashSet<int>());
            Assert.IsFalse(pads.Gas, "A finger the screen no longer reports as down should let go of gas.");
        }

        [Test]
        public void FingerThatIsStillDownKeepsGas()
        {
            var pads = NewPads();
            pads.Down(1, GasX, GasY);
            pads.Keep(new HashSet<int> { 1 });
            Assert.IsTrue(pads.Gas, "A finger the screen still reports as down should keep holding gas.");
        }

        [Test]
        public void ClearLetsGoOfEveryFinger()
        {
            var pads = NewPads();
            pads.Down(1, GasX, GasY);
            pads.Down(2, GasX, GasY);
            pads.Clear();
            Assert.IsFalse(pads.Gas, "Clear should let go of every held finger.");
        }
    }
}
