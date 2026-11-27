using NUnit.Framework;
using UnityEngine;

namespace Knotical.Tests
{
    public class SailAeroTests
    {
        [Test]
        public void BearingAndDirectionRoundTrip()
        {
            foreach (float angle in new[] { -150f, -90f, -20f, 0f, 35f, 90f, 170f })
            {
                Assert.AreEqual(angle, SailAero.Bearing(SailAero.Direction(angle)), 0.01f);
            }
        }

        [Test]
        public void ZeroPointsAftAndPositiveSwingsToTheLeft()
        {
            Vector3 aft = SailAero.Direction(0f);
            Vector3 left = SailAero.Direction(90f);
            Assert.AreEqual(-1f, aft.z, 0.0001f);
            Assert.AreEqual(-1f, left.x, 0.0001f);
        }

        [Test]
        public void EdgeOnSailMakesNoPushAndFlaps()
        {
            float incidence = SailAero.Incidence(30f, 30f);
            Assert.AreEqual(0f, incidence, 0.0001f);
            Assert.AreEqual(0f, SailAero.Coefficient(incidence, 2.6f), 0.0001f);
            Assert.AreEqual(0f, SailAero.Fill(incidence, 4f, 14f), 0.0001f);
        }

        [Test]
        public void SquareOnSailPushesFully()
        {
            float incidence = SailAero.Incidence(0f, 90f);
            Assert.AreEqual(90f, incidence, 0.0001f);
            Assert.AreEqual(1f, SailAero.Coefficient(incidence, 2.6f), 0.0001f);
            Assert.AreEqual(1f, SailAero.Fill(incidence, 4f, 14f), 0.0001f);
        }

        [Test]
        public void IncidenceFoldsWhenWindComesFromBehindTheSail()
        {
            Assert.AreEqual(SailAero.Incidence(0f, 40f), SailAero.Incidence(0f, 140f), 0.0001f);
        }

        [Test]
        public void FillRisesWithIncidence()
        {
            float previous = -1f;
            for (float a = 0f; a <= 30f; a += 2f)
            {
                float fill = SailAero.Fill(a, 4f, 14f);
                Assert.GreaterOrEqual(fill, previous);
                previous = fill;
            }
        }

        [Test]
        public void BoomFollowsTheWindUntilTheRopeStopsIt()
        {
            Assert.AreEqual(20f, SailAero.BoomTarget(20f, 0f, 45f, 12f), 0.0001f);
            Assert.AreEqual(45f, SailAero.BoomTarget(100f, 10f, 45f, 12f), 0.0001f);
            Assert.AreEqual(-45f, SailAero.BoomTarget(-100f, 10f, 45f, 12f), 0.0001f);
        }

        [Test]
        public void BoomHoldsItsSideUntilWindIsWellPastDeadBehind()
        {
            Assert.AreEqual(45f, SailAero.BoomTarget(-175f, 45f, 45f, 12f), 0.0001f);
            Assert.AreEqual(-45f, SailAero.BoomTarget(-160f, 45f, 45f, 12f), 0.0001f);
        }
    }
}
