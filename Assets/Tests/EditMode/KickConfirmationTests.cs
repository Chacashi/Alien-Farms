using AlienFarms.UI;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class KickConfirmationTests
    {
        [Test]
        public void OnlySecondSubmitConfirmsAndClears()
        {
            var confirmation = new KickConfirmation();
            Assert.That(confirmation.Submit(10), Is.False);
            Assert.That(confirmation.IsPending, Is.True);
            Assert.That(confirmation.Submit(12.99), Is.True);
            Assert.That(confirmation.IsPending, Is.False);
        }

        [Test]
        public void SubmitAtDeadlineStartsANewConfirmationEvenWithoutTick()
        {
            var confirmation = new KickConfirmation();
            confirmation.Submit(10);
            Assert.That(confirmation.Submit(13), Is.False);
            Assert.That(confirmation.IsPending, Is.True);
        }

        [Test]
        public void TickClearsAtThreeSeconds()
        {
            var confirmation = new KickConfirmation();
            confirmation.Submit(10);
            Assert.That(confirmation.Tick(12.99), Is.False);
            Assert.That(confirmation.Tick(13), Is.True);
            Assert.That(confirmation.IsPending, Is.False);
        }

        [Test]
        public void CancelOrDeselectResetsTheFirstStep()
        {
            var confirmation = new KickConfirmation();
            confirmation.Submit(10);
            Assert.That(confirmation.Reset(), Is.True);
            Assert.That(confirmation.Reset(), Is.False);
            Assert.That(confirmation.Submit(11), Is.False);
        }
    }
}
