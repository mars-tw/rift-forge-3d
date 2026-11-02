using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RiftForge.Editor;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RiftForge.Tests.EditMode
{
    /// <summary>R8: Sigilsmith rename and the Mecanim character controller contract.</summary>
    public sealed class RiftR8RenameAndAnimatorTests
    {
        private const string RuntimeFolder = "Assets/_Project/Scripts/Runtime";
        private static readonly Regex Literal = new Regex("\"(?:[^\"\\\\]|\\\\.)*\"");
        private static readonly Regex Cjk = new Regex("[\\u4e00-\\u9fff]");
        // Non-player-facing contexts where the RiftForge code name legitimately appears.
        private static readonly string[] IdentifierContexts =
        {
            "new GameObject(", "Resources.Load", "MakePrimitive(", "Pivot(", "Exception(", "Key", "riftforge.", "Audio/rift", "ControllerName"
        };
        // Interpolation holes such as {RiftRoutes.Name(route)} are code, not displayed text.
        private static readonly Regex Hole = new Regex(@"\{[^{}]*\}");

        [Test] public void PlayerFacingRuntimeStringsUseForgeWordingOnly()
        {
            var offenders = new List<string>();
            foreach (string file in Directory.GetFiles(RuntimeFolder, "*.cs"))
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].TrimStart().StartsWith("//")) continue;
                    foreach (Match m in Literal.Matches(lines[i]))
                    {
                        string value = Hole.Replace(m.Value, "");
                        bool chinese = Cjk.IsMatch(value);
                        bool banned = value.Contains("裂隙") || value.Contains("裂縫") || value.Contains("RIFT");
                        bool codeName = value.IndexOf("rift", System.StringComparison.OrdinalIgnoreCase) >= 0;
                        bool identifier = !chinese && IdentifierContexts.Any(c => lines[i].Contains(c));
                        if (banned || (codeName && !identifier))
                            offenders.Add(Path.GetFileName(file) + ":" + (i + 1) + " " + value);
                    }
                }
            }
            Assert.That(offenders, Is.Empty, string.Join("\n", offenders));
        }

        [Test] public void ProductNameIsSigilsmithEverywhereButIdentifiersStay()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Sigilsmith"));
            Assert.That(NativeExport.ProductName, Is.EqualTo(PlayerSettings.productName));
            Assert.That(File.ReadAllText("Assets/_Project/Scripts/Editor/NativeExport.cs"), Does.Not.Contain("Rift Forge 3D"));
            Assert.That(PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android), Is.EqualTo("tw.mars.riftforge3d"));
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo(NativeExport.Version));
            Assert.That(PlayerSettings.Android.bundleVersionCode, Is.EqualTo(NativeExport.Build));
        }

        [Test] public void CharacterModelsImportAsGenericWithNamedLoopingClips()
        {
            foreach (string character in RiftAnimatorSetup.Characters)
            {
                string path = RiftAnimatorSetup.ModelPath(character);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic), character);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var animator = model.GetComponent<Animator>();
                Assert.That(animator, Is.Not.Null, character + " needs an Animator on the model root.");
                Assert.That(animator.avatar, Is.Not.Null.And.Property("isValid").True, character);
                var clips = RiftAnimatorSetup.Clips(character);
                foreach (string state in RiftCharacter.RequiredStates)
                {
                    Assert.That(clips.ContainsKey(state), Is.True, character + " " + state);
                    Assert.That(clips[state].legacy, Is.False);
                    Assert.That(clips[state].isLooping, Is.EqualTo(state == "Idle" || state == "Run"), character + " " + state);
                }
            }
        }

        [Test] public void ControllerHasEveryCombatStateAndEventTransition()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RiftAnimatorSetup.BaseControllerPath);
            Assert.That(controller, Is.Not.Null);
            var machine = controller.layers[0].stateMachine;
            var states = machine.states.ToDictionary(s => s.state.name, s => s.state);
            Assert.That(states.Keys, Is.EquivalentTo(RiftCharacter.RequiredStates));
            Assert.That(machine.defaultState.name, Is.EqualTo("Idle"));
            foreach (var pair in states)
                Assert.That(((AnimationClip)pair.Value.motion).name, Is.EqualTo(pair.Key), "State must play its own authored clip.");
            Assert.That(states["Run"].speedParameter, Is.EqualTo("RunSpeed"));
            Assert.That(states["SwordSlash"].speedParameter, Is.EqualTo("SlashSpeed"));
            Assert.That(states["Roll"].speedParameter, Is.EqualTo("RollSpeed"));
            var parameters = controller.parameters.ToDictionary(p => p.name, p => p.type);
            Assert.That(parameters["Speed"], Is.EqualTo(AnimatorControllerParameterType.Float));
            Assert.That(parameters["Slash"], Is.EqualTo(AnimatorControllerParameterType.Trigger));
            Assert.That(parameters["Roll"], Is.EqualTo(AnimatorControllerParameterType.Trigger));
            Assert.That(parameters["Hit"], Is.EqualTo(AnimatorControllerParameterType.Trigger));
            Assert.That(parameters["Dead"], Is.EqualTo(AnimatorControllerParameterType.Bool));
            Assert.That(parameters["Victory"], Is.EqualTo(AnimatorControllerParameterType.Bool));

            string AnyBy(string parameter) => machine.anyStateTransitions.Single(t => t.conditions.Any(c => c.parameter == parameter && c.mode == AnimatorConditionMode.If)).destinationState.name;
            Assert.That(AnyBy("Slash"), Is.EqualTo("SwordSlash"));
            Assert.That(AnyBy("Roll"), Is.EqualTo("Roll"));
            Assert.That(AnyBy("Hit"), Is.EqualTo("RecieveHit"));
            Assert.That(AnyBy("Dead"), Is.EqualTo("Death"));
            Assert.That(AnyBy("Victory"), Is.EqualTo("Victory"));
            Assert.That(machine.anyStateTransitions[0].destinationState.name, Is.EqualTo("Death"), "Death must win over same-frame actions.");

            Assert.That(states["Idle"].transitions.Single().conditions.Single().mode, Is.EqualTo(AnimatorConditionMode.Greater));
            Assert.That(states["Run"].transitions.Single().conditions.Single().mode, Is.EqualTo(AnimatorConditionMode.Less));
            foreach (string oneShot in new[] { "SwordSlash", "Roll", "RecieveHit" })
            {
                var back = states[oneShot].transitions.Single();
                Assert.That(back.destinationState.name, Is.EqualTo("Idle"));
                Assert.That(back.hasExitTime, Is.True); Assert.That(back.exitTime, Is.EqualTo(1f), oneShot + " (a whiffed slash included) must play to the end.");
                Assert.That(back.conditions, Is.Empty);
            }
            Assert.That(states["Death"].transitions.Single().hasExitTime, Is.False, "Death only leaves when a new run clears Dead.");
        }

        [Test] public void EnemyOverridesUseEachModelsOwnClips()
        {
            foreach (string character in RiftAnimatorSetup.Characters.Where(c => c != "Sentinel"))
            {
                var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(RiftAnimatorSetup.OverridePath(character));
                Assert.That(overrides, Is.Not.Null, character);
                var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(); overrides.GetOverrides(list);
                Assert.That(list.Count, Is.EqualTo(RiftCharacter.RequiredStates.Length));
                foreach (var pair in list)
                {
                    Assert.That(pair.Value, Is.Not.Null, character + " " + pair.Key.name);
                    Assert.That(AssetDatabase.GetAssetPath(pair.Value), Is.EqualTo(RiftAnimatorSetup.ModelPath(character)));
                    Assert.That(pair.Value.name, Is.EqualTo(pair.Key.name));
                }
            }
        }

        [Test] public void SlashImpactConstantMatchesTheClipsFastestFistFrame()
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RiftAnimatorSetup.ModelPath("Sentinel")));
            try
            {
                var clip = RiftAnimatorSetup.Clips("Sentinel")["SwordSlash"];
                var fist = model.GetComponentsInChildren<Transform>().First(t => t.name == "Fist.R");
                int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
                Vector3 previous = Vector3.zero; float best = 0f; int bestFrame = 0;
                for (int f = 0; f <= frames; f++)
                {
                    clip.SampleAnimation(model, f / clip.frameRate);
                    Vector3 p = model.transform.InverseTransformPoint(fist.position);
                    if (f > 0 && (p - previous).magnitude > best) { best = (p - previous).magnitude; bestFrame = f; }
                    previous = p;
                }
                Assert.That(best, Is.GreaterThan(0f), "SwordSlash must move the right fist.");
                Assert.That((float)bestFrame / frames, Is.EqualTo(RiftCharacter.SlashImpactNormalized).Within(1f / frames + 0.001f));
            }
            finally { Object.DestroyImmediate(model); }
        }
    }
}
