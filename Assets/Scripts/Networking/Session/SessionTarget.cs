using System.Collections.Generic;
using AlienFarms.Core;
using Unity.Services.Multiplayer;

namespace AlienFarms.Networking.Session
{
    internal readonly struct SessionTarget
    {
        internal enum Kind { Create, Code, Id }

        private SessionTarget(Kind type, string value, OnlineRoomOptions options,
            Dictionary<string, SessionProperty> properties)
        {
            Type = type;
            Value = value;
            Options = options;
            Properties = properties;
        }

        internal Kind Type { get; }
        internal string Value { get; }
        internal OnlineRoomOptions Options { get; }
        internal Dictionary<string, SessionProperty> Properties { get; }

        internal static SessionTarget Create(in OnlineRoomOptions options, Dictionary<string, SessionProperty> properties) =>
            new SessionTarget(Kind.Create, null, options, properties);

        internal static SessionTarget Code(string code) => new SessionTarget(Kind.Code, code, default, null);
        internal static SessionTarget Id(string id) => new SessionTarget(Kind.Id, id, default, null);
    }
}
