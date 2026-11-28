using AlienFarms.Core;
using UnityEngine;

namespace AlienFarms.Data
{
    [CreateAssetMenu(fileName = "PlayerProfileSettings", menuName = "Alien Farms/Profile/Player Profile Settings")]
    public sealed class PlayerProfileSettings : ScriptableObject
    {
        [Header("Validation")]
        [Range(3, DisplayNameSanitizer.MaxTypedLength)] [SerializeField, Tooltip("Minimum number of characters in a nickname.")] private int _minNickname = 3;
        [Min(0)] [SerializeField, Tooltip("Maximum description length.")] private int _descriptionMax = 120;
        [Min(0)] [SerializeField, Tooltip("Maximum status length.")] private int _statusMax = 40;
        [Range(1900, 9999)] [SerializeField, Tooltip("Earliest allowed birthday year.")] private int _minBirthYear = 1900;
        [SerializeField, Tooltip("Prefix used to generate a suggested nickname.")] private string _nicknamePrefix = "Alien";
        [Header("Cloud Save and UGS")]
        [Min(1)] [SerializeField, Tooltip("Maximum number of attempts to load the profile.")] private int _loadAttempts = 3;
        [Min(0.5f)] [SerializeField, Tooltip("Initial delay in seconds before a load retry.")] private float _retryDelaySeconds = 4f;
        [SerializeField, Tooltip("Copies the saved nickname to the UGS player name.")] private bool _mirrorNameToUgs = true;
        [Header("Diagnostics")]
        [SerializeField, Tooltip("Logs profile load outcomes without player data.")] private bool _logProfile;
        [SerializeField, Tooltip("Simulates profile storage failures in the editor and development builds.")] private bool _simulateProfileFailure;

        public ProfileLimits Limits => new ProfileLimits(_minNickname, _descriptionMax, _statusMax, _minBirthYear);
        public string NicknamePrefix => _nicknamePrefix;
        public int LoadAttempts => Mathf.Max(1, _loadAttempts);
        public float RetryDelaySeconds => _retryDelaySeconds;
        public bool MirrorNameToUgs => _mirrorNameToUgs;
        public bool LogProfile => _logProfile;
        public bool SimulateProfileFailure => _simulateProfileFailure && (Application.isEditor || Debug.isDebugBuild);
    }
}
