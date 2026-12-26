using System;
using UnityEngine;

namespace VRControls
{
    public static class VRControlsPersistence
    {
#if UNITY_EDITOR
        public const string ProfileKey = "VRControls_Editor_Profile_v1";
#else
        public const string ProfileKey = "VRControls_Android_Profile_v1";
#endif

        public static void Save(VRControlsProfile profile)
        {
            var copy = profile.Copy();
            if (!copy.Validate()) throw new ArgumentException("Cấu hình điều khiển không hợp lệ.");
            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(copy));
            PlayerPrefs.Save();
        }

        public static bool HasSavedProfile() => PlayerPrefs.HasKey(ProfileKey);

        public static bool TryLoad(out VRControlsProfile profile)
        {
            profile = null;
            if (!HasSavedProfile()) return false;
            try
            {
                // Omitted optional fields inherit defaults, but required v1 fields must be present.
                var loaded = new VRControlsProfile { schemaVersion = 0, tabControlName = null, selectControlName = null };
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(ProfileKey), loaded);
                if (loaded.Validate())
                {
                    profile = loaded;
                    return true;
                }
            }
            catch (ArgumentException)
            {
                // A truncated or invalid JSON payload is treated like an incompatible profile.
            }
            Clear();
            return false;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(ProfileKey);
            PlayerPrefs.Save();
        }
    }
}
