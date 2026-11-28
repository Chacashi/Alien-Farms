using System;
using System.Collections.Generic;
using AlienFarms.Core;
using AlienFarms.Networking.Profile;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests.Profile
{
    public sealed class PlayerProfileCodecTests
    {
        private static readonly ProfileLimits Limits = new ProfileLimits(3, 120, 40, 1900);
        private static readonly DateTime Today = new DateTime(2026, 11, 28);

        [Test]
        public void RoundTripsV1AndAcceptsLegacyMissingVersion()
        {
            ProfileBirthday.TryParseIso("2000-02-29", Today, 1900, out ProfileBirthday birthday);
            var data = new PlayerProfileData("Ana María", "Description", "Status", "alien", birthday);
            var fields = new Dictionary<string, object>();
            PlayerProfileCodec.Write(new PlayerProfileRecord(1, data, 1764300000000), fields);
            Assert.That(Read(fields, out PlayerProfileRecord read), Is.EqualTo(ProfileReadResult.Ok));
            Assert.That(read.Profile, Is.EqualTo(data));
            Assert.That(read.UpdatedAt, Is.EqualTo(1764300000000));

            fields.Remove("v");
            Assert.That(Read(fields, out read), Is.EqualTo(ProfileReadResult.Ok));
            Assert.That(read.Version, Is.EqualTo(1));
        }

        [Test]
        public void HandlesMissingCorruptionFutureSchemaAndFallbacks()
        {
            var fields = new Dictionary<string, object>();
            Assert.That(Read(fields, out _), Is.EqualTo(ProfileReadResult.Missing));
            fields["nickname"] = 123;
            Assert.That(Read(fields, out _), Is.EqualTo(ProfileReadResult.Corrupt));
            fields["v"] = 2d;
            Assert.That(Read(fields, out _), Is.EqualTo(ProfileReadResult.NewerSchema));
            fields["v"] = 1L;
            fields["nickname"] = "Zorg";
            fields["avatar"] = "unknown";
            fields["birthday"] = "2030-02-01";
            Assert.That(Read(fields, out PlayerProfileRecord read), Is.EqualTo(ProfileReadResult.Ok));
            Assert.That(read.Profile.AvatarId, Is.EqualTo("alien"));
            Assert.That(read.Profile.Birthday.IsSet, Is.False);
        }

        private static ProfileReadResult Read(Dictionary<string, object> fields, out PlayerProfileRecord record)
            => PlayerProfileCodec.Read(fields, Limits, Today, id => id == "alien", "alien", out record);
    }
}
