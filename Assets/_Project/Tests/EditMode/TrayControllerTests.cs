using System.Collections.Generic;
using CarMatch.Core;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class TrayControllerTests
    {
        [Test]
        public void ReserveCar_AutoGroupsSameColorAdjacentAndShiftsRight()
        {
            var tray = new TrayController(7);

            TrayInsertResult r1 = tray.ReserveCar(1, CarColor.Red);
            TrayInsertResult b1 = tray.ReserveCar(2, CarColor.Blue);
            TrayInsertResult g1 = tray.ReserveCar(3, CarColor.Green);
            TrayInsertResult r2 = tray.ReserveCar(4, CarColor.Red);

            Assert.AreEqual(0, r1.InsertIndex);
            Assert.AreEqual(1, b1.InsertIndex);
            Assert.AreEqual(2, g1.InsertIndex);
            Assert.AreEqual(1, r2.InsertIndex);
            CollectionAssert.AreEqual(new[] { 2, 3 }, r2.ShiftedCarIds);

            Assert.AreEqual(1, tray.Items[0].CarId);
            Assert.AreEqual(4, tray.Items[1].CarId);
            Assert.AreEqual(2, tray.Items[2].CarId);
            Assert.AreEqual(3, tray.Items[3].CarId);
        }

        [Test]
        public void ResolveArrivedMatches_ClearsTripleAndCompactsLeft()
        {
            var tray = new TrayController(7);

            tray.ReserveCar(1, CarColor.Red);
            tray.ReserveCar(2, CarColor.Blue);
            tray.ReserveCar(3, CarColor.Red);
            tray.ReserveCar(4, CarColor.Green);
            tray.ReserveCar(5, CarColor.Red);

            tray.MarkArrived(1);
            tray.MarkArrived(2);
            tray.MarkArrived(3);
            tray.MarkArrived(4);

            // 3rd Red hasn't arrived yet -> no match resolved yet
            Assert.AreEqual(0, tray.ResolveArrivedMatches().Count);

            tray.MarkArrived(5);
            List<TrayMatchResult> matches = tray.ResolveArrivedMatches();

            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(CarColor.Red, matches[0].Color);
            CollectionAssert.AreEqual(new[] { 1, 3, 5 }, matches[0].ClearedCarIds);
            Assert.AreEqual(2, tray.Count);
            Assert.AreEqual(2, tray.Items[0].CarId);
            Assert.AreEqual(4, tray.Items[1].CarId);
        }

        [Test]
        public void SeventhCarCompletingMatch_DoesNotTriggerStuckWhileInFlight()
        {
            var tray = new TrayController(7);

            // 2 Blue, 2 Green, 2 Red arrived = 6 slots used
            int[] ids = { 1, 2, 3, 4, 5, 6 };
            CarColor[] colors = { CarColor.Blue, CarColor.Blue, CarColor.Green, CarColor.Green, CarColor.Red, CarColor.Red };
            for (int i = 0; i < ids.Length; i++)
            {
                tray.ReserveCar(ids[i], colors[i]);
                tray.MarkArrived(ids[i]);
            }

            // 7th slot reserved by 3rd Red (still in flight)
            tray.ReserveCar(7, CarColor.Red);

            Assert.IsFalse(tray.CanReserve());
            Assert.IsFalse(tray.IsFullAndStuck);

            // Once 3rd Red arrives, match resolves and 4 slots remain
            tray.MarkArrived(7);
            List<TrayMatchResult> matches = tray.ResolveArrivedMatches();

            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(4, tray.Count);
            Assert.IsFalse(tray.IsFullAndStuck);
        }

        [Test]
        public void SevenUnmatchedArrivedCars_TriggersFullAndStuck()
        {
            var tray = new TrayController(7);
            CarColor[] colors =
            {
                CarColor.Red, CarColor.Red,
                CarColor.Blue, CarColor.Blue,
                CarColor.Green, CarColor.Green,
                CarColor.Yellow
            };

            for (int i = 0; i < colors.Length; i++)
            {
                tray.ReserveCar(i + 1, colors[i]);
                tray.MarkArrived(i + 1);
            }

            Assert.AreEqual(0, tray.ResolveArrivedMatches().Count);
            Assert.IsTrue(tray.IsFullAndStuck);
        }
    }
}
