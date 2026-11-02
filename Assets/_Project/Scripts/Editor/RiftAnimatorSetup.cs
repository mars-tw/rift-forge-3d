using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RiftForge.Editor
{
    /// <summary>
    /// Builds the shared character AnimatorController from the licensed Quaternius clips.
    /// Sentinel uses the base controller; Stalker, Lancer and Warden get override controllers that
    /// swap in each FBX's own clips. Run in batch mode:
    /// <c>-executeMethod RiftForge.Editor.RiftAnimatorSetup.Build</c>.
    /// </summary>
    public static class RiftAnimatorSetup
    {
        public const string Folder = "Assets/_Project/Resources/Characters/Animation";
        public const string BaseControllerPath = Folder + "/RiftCharacter.controller";
        public static readonly string[] Characters = { "Sentinel", "Stalker", "Lancer", "Warden" };
        public static readonly string[] States = RiftCharacter.RequiredStates;
        private const float FadeSeconds = 0.06f;

        public static string ModelPath(string character) => RiftCharacterImporter.CharacterFolder + character + ".fbx";
        public static string OverridePath(string character) => Folder + "/" + character + ".overrideController";

        [MenuItem("Rift Forge/Rebuild Character Animator")]
        public static void Build()
        {
            foreach (string character in Characters)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath(character));
                RiftCharacterImporter.Configure(importer);
                importer.clipAnimations = RiftCharacterImporter.NamedClips(importer);
                importer.SaveAndReimport();
            }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Resources/Characters", "Animation");

            var baseClips = Clips("Sentinel");
            AssetDatabase.DeleteAsset(BaseControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(BaseControllerPath);
            BuildStateMachine(controller, baseClips);
            EditorUtility.SetDirty(controller);

            foreach (string character in Characters.Where(c => c != "Sentinel"))
            {
                var own = Clips(character);
                string path = OverridePath(character);
                AssetDatabase.DeleteAsset(path);
                var overrides = new AnimatorOverrideController(controller) { name = character };
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                foreach (var clip in controller.animationClips)
                    pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip, own[clip.name]));
                overrides.ApplyOverrides(pairs);
                AssetDatabase.CreateAsset(overrides, path);
            }
            AssetDatabase.SaveAssets();
            WriteReport(controller);
            Debug.Log("RIFT_ANIMATOR_BUILT " + BaseControllerPath);
        }

        public static Dictionary<string, AnimationClip> Clips(string character)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath(character)).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
            foreach (string state in States)
                if (!clips.ContainsKey(state)) throw new System.InvalidOperationException(character + " is missing clip " + state);
            return clips;
        }

        private static void BuildStateMachine(AnimatorController controller, Dictionary<string, AnimationClip> clips)
        {
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AddFloat(controller, "RunSpeed", 1f);
            AddFloat(controller, "SlashSpeed", 1f);
            AddFloat(controller, "RollSpeed", 1f);
            controller.AddParameter("Slash", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Roll", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Victory", AnimatorControllerParameterType.Bool);

            var machine = controller.layers[0].stateMachine;
            var idle = AddState(machine, "Idle", clips["Idle"], new Vector3(300, 0));
            var run = AddState(machine, "Run", clips["Run"], new Vector3(300, 120), "RunSpeed");
            var roll = AddState(machine, "Roll", clips["Roll"], new Vector3(620, -120), "RollSpeed");
            var slash = AddState(machine, "SwordSlash", clips["SwordSlash"], new Vector3(620, 0), "SlashSpeed");
            var hit = AddState(machine, "RecieveHit", clips["RecieveHit"], new Vector3(620, 120));
            var death = AddState(machine, "Death", clips["Death"], new Vector3(620, 240));
            var victory = AddState(machine, "Victory", clips["Victory"], new Vector3(620, 360));
            machine.defaultState = idle;

            var toRun = idle.AddTransition(run); Fade(toRun, 0.12f);
            toRun.AddCondition(AnimatorConditionMode.Greater, RiftCharacter.RunThreshold, "Speed");
            var toIdle = run.AddTransition(idle); Fade(toIdle, 0.12f);
            toIdle.AddCondition(AnimatorConditionMode.Less, RiftCharacter.RunThreshold, "Speed");

            // Death first so it wins over any action trigger raised in the same frame.
            var anyDeath = machine.AddAnyStateTransition(death); Fade(anyDeath, 0.1f);
            anyDeath.canTransitionToSelf = false;
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "Dead");
            var anyVictory = machine.AddAnyStateTransition(victory); Fade(anyVictory, 0.15f);
            anyVictory.canTransitionToSelf = false;
            anyVictory.AddCondition(AnimatorConditionMode.If, 0, "Victory");
            anyVictory.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            Action(machine, hit, "Hit");
            Action(machine, roll, "Roll");
            Action(machine, slash, "Slash");

            // One-shots always play to the end (a whiffed slash included) before returning.
            foreach (var oneShot in new[] { roll, slash, hit })
            {
                var back = oneShot.AddTransition(idle);
                back.hasExitTime = true; back.exitTime = 1f; Fade(back, FadeSeconds);
            }
            var revive = death.AddTransition(idle); Fade(revive, 0.1f);
            revive.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            var leaveVictory = victory.AddTransition(idle); Fade(leaveVictory, 0.15f);
            leaveVictory.AddCondition(AnimatorConditionMode.IfNot, 0, "Victory");
        }

        private static void AddFloat(AnimatorController controller, string name, float value)
        {
            controller.AddParameter(new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Float, defaultFloat = value });
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip, Vector3 at, string speedParameter = null)
        {
            var state = machine.AddState(name, at);
            state.motion = clip;
            state.writeDefaultValues = true;
            if (speedParameter != null) { state.speedParameter = speedParameter; state.speedParameterActive = true; }
            return state;
        }

        private static void Action(AnimatorStateMachine machine, AnimatorState state, string trigger)
        {
            var t = machine.AddAnyStateTransition(state); Fade(t, 0.04f);
            t.canTransitionToSelf = true;
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Victory");
        }

        private static void Fade(AnimatorStateTransition t, float seconds)
        {
            t.hasFixedDuration = true;
            t.duration = seconds;
            if (!t.hasExitTime) t.exitTime = 0f;
        }

        private static void WriteReport(AnimatorController controller)
        {
            var sb = new StringBuilder();
            sb.AppendLine("RiftCharacter AnimatorController (" + BaseControllerPath + ")");
            sb.AppendLine("parameters: " + string.Join(", ", controller.parameters.Select(p => p.name + ":" + p.type)));
            foreach (var child in controller.layers[0].stateMachine.states)
            {
                var clip = child.state.motion as AnimationClip;
                sb.AppendLine("state " + child.state.name + " clip=" + (clip != null ? clip.name + " len=" + clip.length.ToString("0.000") + " loop=" + clip.isLooping : "none")
                    + (child.state.speedParameterActive ? " speed=" + child.state.speedParameter : ""));
                foreach (var t in child.state.transitions)
                    sb.AppendLine("  -> " + t.destinationState.name + (t.hasExitTime ? " exit=" + t.exitTime : "") + " " + string.Join(" & ", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold)));
            }
            foreach (var t in controller.layers[0].stateMachine.anyStateTransitions)
                sb.AppendLine("any -> " + t.destinationState.name + " " + string.Join(" & ", t.conditions.Select(c => c.parameter + " " + c.mode)));
            foreach (string character in Characters.Where(c => c != "Sentinel"))
            {
                var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath(character));
                var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(); overrides.GetOverrides(list);
                sb.AppendLine("override " + character + ": " + string.Join(", ", list.Select(p => p.Key.name + "<-" + AssetDatabase.GetAssetPath(p.Value).Replace(RiftCharacterImporter.CharacterFolder, ""))));
            }
            Directory.CreateDirectory("docs/evidence/r8");
            File.WriteAllText("docs/evidence/r8/animator-controller.txt", sb.ToString());
        }
    }
}
