using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Player settings as code (Play soft-launch spec §5): BuildScripts applies them before every build, so a build never
    /// depends on settings edited by hand.
    /// </summary>
    public static class ReleaseSettings
    {
        /// <summary>The launcher label: short enough not to be cut off under the icon.</summary>
        public const string ProductName = "Kitty KO";
        /// <summary>The name players see in the game and the store.</summary>
        public const string GameTitle = "Kitty Knockout";
        public const string Version = "1.0.0";

        [MenuItem("Smash/Apply Release Settings")]
        public static void Apply()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
        }
    }
}
