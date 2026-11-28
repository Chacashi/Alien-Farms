using AlienFarms.Core;
using AlienFarms.Data;
using UnityEngine;
using NUnit.Framework;

namespace AlienFarms.Tests
{
    public sealed class PlayerProfileChannelTests
    {
        [Test]
        public void DispatchDependsOnLoadAndSaveState()
        {
            var channel = ScriptableObject.CreateInstance<PlayerProfileChannel>();
            try
            {
                channel.SetLoading("player");
                channel.SetLoaded(default, false, "Alien1234");
                Assert.That(channel.NeedsFirstRun, Is.True);
                Assert.That(channel.RequestSave(default), Is.False);
                Assert.That(channel.LastErrorKey, Is.EqualTo(ProfileErrorKeys.NotConfigured));

                int skips = 0;
                channel.SkipFirstRunRequested += _ => skips++;
                Assert.That(channel.RequestSkipFirstRun(), Is.True);
                Assert.That(skips, Is.EqualTo(1));
                channel.SetSaveState(ProfileSaveState.Saving);
                Assert.That(channel.RequestSkipFirstRun(), Is.False);
                Assert.That(channel.LastErrorKey, Is.EqualTo(ProfileErrorKeys.Busy));
                channel.SetReadOnly();
                Assert.That(channel.RequestSkipFirstRun(), Is.False);
                Assert.That(channel.LastErrorKey, Is.EqualTo(ProfileErrorKeys.NewerSchema));
                channel.SetLoading("next");
                Assert.That(channel.SuggestedNickname, Is.Null);
                Assert.That(channel.SaveState, Is.EqualTo(ProfileSaveState.Idle));
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }
    }
}
