using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;

namespace WackyTown.Tests
{
    // The Hollow's ghosts: one that the car runs into hunts it, and the horn scares the hunters off (GhostChase). Positions are in Unity's frame.
    public sealed class GhostChaseTests
    {
        static readonly Vector3 Car = Vector3.zero;
        static readonly Vector3 Nose = new Vector3(0f, 0f, -1f);           // the car points along -z
        static readonly Vector3[] InTheWay = { new Vector3(0f, 3f, 0f) };   // a ghost floating just above the car
        static readonly Vector3[] ToTheSide = { new Vector3(8f, 3f, 0f) };  // a ghost well off to the side

        // Runs the frames for a number of seconds, with the car and the ghosts where they are given. Returns the moans sounded.
        static int Run(GhostChase chase, float seconds, Vector3 car, float speed, Vector3[] home)
        {
            int moans = 0;
            int steps = Mathf.RoundToInt(seconds / 0.05f);
            for (int i = 0; i < steps; i++) moans += chase.Update(0.05f, car, Nose, speed, home);
            return moans;
        }

        [Test]
        public void GhostInTheCarsWayStartsToHunt()
        {
            var chase = new GhostChase(1);
            int moans = chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Chase, chase.StateOf(0), "A ghost the car runs into should start to hunt it.");
            Assert.AreEqual(1, moans, "The hit should moan once.");
        }

        [Test]
        public void GhostOffToTheSideIsNotHit()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, ToTheSide);
            Assert.AreEqual(GhostChase.State.Home, chase.StateOf(0), "A ghost well off to the side should not hunt the car.");
        }

        [Test]
        public void GhostFarAboveIsNotHit()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, new[] { new Vector3(0f, 12f, 0f) });
            Assert.AreEqual(GhostChase.State.Home, chase.StateOf(0), "A ghost far above the car should not hunt it.");
        }

        [Test]
        public void HunterKeepsUpWithACarGoingFast()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            Vector3 car = Car;
            for (int i = 0; i < 40; i++) // two seconds at 20 metres a second, along -z
            {
                car += new Vector3(0f, 0f, -1f);
                chase.Update(0.05f, car, Nose, 20f, InTheWay);
            }
            Assert.AreEqual(GhostChase.State.Chase, chase.StateOf(0), "The hunt should go on while the car is near.");
            Assert.Less(Vector3.Distance(chase.PositionOf(0), car), 6f, "A hunter should stay close behind a car going 20 metres a second.");
        }

        [Test]
        public void HornSendsTheHuntersFleeingAndThenHome()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            chase.Startle(Car);
            Assert.AreEqual(GhostChase.State.Flee, chase.StateOf(0), "The horn should scare a hunter into fleeing.");
            Run(chase, 3f, Car, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Return, chase.StateOf(0), "After its flight a scared ghost should head home.");
        }

        [Test]
        public void GhostThatHasGoneHomeLeavesTheCarAloneForAWhile()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            chase.Startle(Car);
            int steps = 0;
            while (chase.StateOf(0) != GhostChase.State.Home && steps++ < 400) chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Home, chase.StateOf(0), "The scared ghost should get back home.");
            Run(chase, 2f, Car, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Home, chase.StateOf(0), "A ghost that has just gone home should ignore the car for a few seconds.");
            Run(chase, 4f, Car, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Chase, chase.StateOf(0), "After that, a ghost with the car still in its way should hunt it again.");
        }

        [Test]
        public void HuntEndsWhenItsTimeIsUp()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            Run(chase, 15f, Car, 0f, InTheWay);
            Assert.AreNotEqual(GhostChase.State.Chase, chase.StateOf(0), "A hunt should end after its time, even with the car standing still.");
        }

        [Test]
        public void HunterGivesUpWhenTheCarGetsFarAway()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            chase.Update(0.05f, new Vector3(0f, 0f, -300f), Nose, 0f, InTheWay);
            Assert.AreEqual(GhostChase.State.Return, chase.StateOf(0), "A hunter far from the car should give up and head home.");
        }

        [Test]
        public void HunterMoansNowAndThen()
        {
            var chase = new GhostChase(1);
            chase.Update(0.05f, Car, Nose, 0f, InTheWay);
            int moans = Run(chase, 3.5f, Car, 0f, InTheWay);
            Assert.GreaterOrEqual(moans, 1, "A hunter should moan again a few seconds into the hunt.");
        }
    }
}
