using System;
using System.Collections.Generic;
using AlienFarms.Core;
using AlienFarms.Data;
using AlienFarms.Networking.Session;
using NUnit.Framework;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace AlienFarms.Networking.Tests
{
    public sealed class LobbyListingRulesTests
    {
        [TestCase(null, null, 3)]
        [TestCase("farm", null, 4)]
        [TestCase(null, "classic", 4)]
        [TestCase("farm", "classic", 5)]
        public void FiltersAlwaysRequireAvailableSlotsProtocolAndOpenState(string map, string mode, int count)
        {
            var filters = LobbyListingRules.BuildFilters(6, map, mode);
            Assert.That(filters.Count, Is.EqualTo(count));
            Assert.That(filters[0].Field, Is.EqualTo(FilterField.AvailableSlots));
            Assert.That(filters[0].Operation, Is.EqualTo(FilterOperation.Greater));
            Assert.That(filters[0].Value, Is.EqualTo("0"));
            Assert.That(filters[1].Field, Is.EqualTo(FilterField.StringIndex1));
            Assert.That(filters[1].Value, Is.EqualTo("6"));
            Assert.That(filters[2].Field, Is.EqualTo(FilterField.StringIndex4));
            Assert.That(filters[2].Value, Is.EqualTo("open"));

            int optional = 3;
            if (map != null)
            {
                Assert.That(filters[optional].Field, Is.EqualTo(FilterField.StringIndex2));
                Assert.That(filters[optional++].Value, Is.EqualTo(map));
            }

            if (mode != null)
            {
                Assert.That(filters[optional].Field, Is.EqualTo(FilterField.StringIndex3));
                Assert.That(filters[optional].Value, Is.EqualTo(mode));
            }
        }

        [TestCase(5, "open")]
        [TestCase(6, "playing")]
        [TestCase(6, null)]
        public void ListingRejectsOlderProtocolAndNonOpenState(int protocol, string state)
        {
            var session = new SessionInfo(protocol, state);
            Assert.That(LobbyListingRules.TryCreateListing(session, 6, null, false, out _), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnknownConfigPermitsJoiningUnlessKicked(bool isKicked)
        {
            var catalog = ScriptableObject.CreateInstance<LobbyConfigCatalog>();
            try
            {
                var session = new SessionInfo(6, "open");
                Assert.That(LobbyListingRules.TryCreateListing(session, 6, catalog, isKicked, out OnlineLobbyListing listing), Is.True);
                Assert.That(listing.MapIndex, Is.EqualTo(-1));
                Assert.That(listing.ModeIndex, Is.EqualTo(-1));
                Assert.That(listing.PlayerCount, Is.EqualTo(1));
                Assert.That(listing.HostName, Is.EqualTo("Farmer"));
                Assert.That(listing.IsKickedHere, Is.EqualTo(isKicked));
                Assert.That(listing.IsJoinable, Is.EqualTo(!isKicked));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [TestCase("<b>Fa\u200Brm</b>", "<i>Ho\u202Est</i>", "bFarm/b", "iHost/i")]
        [TestCase("<\u200B>", null, "?", "?")]
        public void ListingSanitizesRoomAndHostNames(string name, string host, string expectedName, string expectedHost)
        {
            var session = new SessionInfo(6, "open", name, host);
            Assert.That(LobbyListingRules.TryCreateListing(session, 6, null, false, out OnlineLobbyListing listing), Is.True);
            Assert.That(listing.Name, Is.EqualTo(expectedName));
            Assert.That(listing.HostName, Is.EqualTo(expectedHost));
        }

        private sealed class SessionInfo : ISessionInfo
        {
            public SessionInfo(int protocol, string state, string name = "The Farm", string host = "Farmer")
            {
                Name = name;
                var properties = SessionListingRules.BuildProperties(protocol, "unknown", "unknown", host);
                if (state == null)
                {
                    properties.Remove(SessionListingKeys.State);
                }
                else
                {
                    properties[SessionListingKeys.State] = new SessionProperty(state);
                }

                Properties = properties;
            }

            public string Id => "room-id";
            public string Name { get; }
            public string Upid => null;
            public string HostId => "host-id";
            public int MaxPlayers => 2;
            public int AvailableSlots => 1;
            public bool IsLocked => false;
            public bool HasPassword => false;
            public DateTime Created => default;
            public DateTime LastUpdated => default;
            public IReadOnlyDictionary<string, SessionProperty> Properties { get; }
        }
    }
}
