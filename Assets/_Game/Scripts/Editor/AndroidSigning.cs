using System;
using System.Collections.Generic;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// The upload key for release bundles (Play soft-launch spec §5.2). It lives outside the repo; its path, alias and
    /// passwords come from the environment, so nothing secret is ever written into the project.
    /// </summary>
    public static class AndroidSigning
    {
        public const string KeystorePathVariable = "SMASH_KEYSTORE_PATH";
        public const string KeystorePassVariable = "SMASH_KEYSTORE_PASS";
        public const string KeyAliasVariable = "SMASH_KEY_ALIAS";
        public const string KeyPassVariable = "SMASH_KEY_PASS";

        private static readonly string[] Variables =
            { KeystorePathVariable, KeystorePassVariable, KeyAliasVariable, KeyPassVariable };

        /// <summary>What stops a signed build: unset variables by name, or a keystore path with no file. Never values.</summary>
        public static List<string> Problems(Func<string, string> env, Func<string, bool> fileExists)
        {
            var problems = new List<string>();
            foreach (string variable in Variables)
                if (string.IsNullOrWhiteSpace(env(variable)))
                    problems.Add($"Environment variable {variable} is not set.");
            string path = env(KeystorePathVariable);
            if (!string.IsNullOrWhiteSpace(path) && !fileExists(path.Trim()))
                problems.Add($"No keystore at {path.Trim()} ({KeystorePathVariable}).");
            return problems;
        }

        /// <summary>Signs with the upload key, or throws with every problem when it can't.</summary>
        public static void Apply(Func<string, string> env, Func<string, bool> fileExists)
        {
            var problems = Problems(env, fileExists);
            if (problems.Count > 0)
                throw new InvalidOperationException("[AndroidSigning] " + string.Join(" ", problems));
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = env(KeystorePathVariable).Trim();
            PlayerSettings.Android.keystorePass = env(KeystorePassVariable);
            PlayerSettings.Android.keyaliasName = env(KeyAliasVariable).Trim();
            PlayerSettings.Android.keyaliasPass = env(KeyPassVariable);
        }

        /// <summary>
        /// Development builds use Unity's debug key. Also clears the passwords from the editor session and the keystore
        /// path and alias from ProjectSettings (committed to a public repo).
        /// </summary>
        public static void UseDebugKey()
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
        }
    }
}
