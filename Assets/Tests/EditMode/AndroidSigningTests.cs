using System.Collections.Generic;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The release build signs with the upload key from the environment (Play soft-launch spec §5.2).</summary>
    public sealed class AndroidSigningTests
    {
        private const string KeystorePath = "/keys/smashit-upload.keystore";

        private static Dictionary<string, string> AllSet() => new Dictionary<string, string>
        {
            [AndroidSigning.KeystorePathVariable] = KeystorePath,
            [AndroidSigning.KeystorePassVariable] = "store-secret",
            [AndroidSigning.KeyAliasVariable] = "smashit-upload",
            [AndroidSigning.KeyPassVariable] = "key-secret",
        };

        private static List<string> Problems(Dictionary<string, string> env, bool keystoreExists = true) =>
            AndroidSigning.Problems(name => env.TryGetValue(name, out string value) ? value : null,
                path => keystoreExists && path == KeystorePath);

        [Test]
        public void AndroidSigning_AllSet_NoProblems() => CollectionAssert.IsEmpty(Problems(AllSet()));

        [TestCase("SMASH_KEYSTORE_PATH")]
        [TestCase("SMASH_KEYSTORE_PASS")]
        [TestCase("SMASH_KEY_ALIAS")]
        [TestCase("SMASH_KEY_PASS")]
        public void AndroidSigning_MissingVariable_IsNamed(string variable)
        {
            var env = AllSet();
            env[variable] = "  ";

            var problems = Problems(env);

            Assert.IsTrue(problems.Exists(p => p.Contains(variable)), string.Join(" | ", problems));
        }

        [Test]
        public void AndroidSigning_KeystoreFileMissing_IsReported()
        {
            var problems = Problems(AllSet(), keystoreExists: false);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains(KeystorePath, problems[0]);
        }

        [Test]
        public void AndroidSigning_ProblemsNeverShowPasswords()
        {
            var env = AllSet();
            env[AndroidSigning.KeyAliasVariable] = null;

            foreach (string problem in Problems(env, keystoreExists: false))
            {
                StringAssert.DoesNotContain("store-secret", problem);
                StringAssert.DoesNotContain("key-secret", problem);
            }
        }

        /// <summary>ProjectSettings is committed to a public repo: after a release build it keeps no trace of the key.</summary>
        [Test]
        public void UseDebugKey_ClearsKeystorePathAndAlias()
        {
            UnityEditor.PlayerSettings.Android.keystoreName = KeystorePath;
            UnityEditor.PlayerSettings.Android.keyaliasName = "smashit-upload";

            AndroidSigning.UseDebugKey();

            Assert.IsEmpty(UnityEditor.PlayerSettings.Android.keystoreName);
            Assert.IsEmpty(UnityEditor.PlayerSettings.Android.keyaliasName);
            Assert.IsFalse(UnityEditor.PlayerSettings.Android.useCustomKeystore);
        }
    }
}
