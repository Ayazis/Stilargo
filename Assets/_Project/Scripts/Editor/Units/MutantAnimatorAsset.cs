using System;
using System.IO;
using System.Linq;
using Stilargo.Core.Animation;
using Stilargo.Gameplay.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Builds the mutant Animator Controller from the clips inside the mutant model itself. Its rig has no hand
    /// bones, so it cannot be Humanoid: model and clips stay Generic on their own skeleton. States are named after
    /// <see cref="UnitPose"/> like the soldiers' controller, so <c>UnitAnimationView</c> drives both the same way;
    /// mutants fight hand-to-hand, so "Aim" plays an attack swing and "Crouch" a plain idle.
    /// </summary>
    public static class MutantAnimatorAsset
    {
        private const string ModelPath = "Assets/_Project/Art/Models/Units/Mutant_01/Mutant_01.fbx";
        private const string ControllerPath = "Assets/_Project/Units/MutantAnimator.controller";

        // Blender names each FBX take "<armature>|<action>"; the clips are renamed to the action alone.
        private const char TakeNameSeparator = '|';

        private const string IdleClip = "Idle";
        private const string RunClip = "Run";
        private const string AttackClip = "Idle_Attack";

        /// <summary>Sets the mutant model's importer to a Generic rig with looping, plainly named clips.</summary>
        public static void ConfigureRig(ModelImporter importer)
        {
            if (importer == null)
            {
                throw new ArgumentNullException(nameof(importer));
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = ActionName(clip.takeName);
                clip.loopTime = true;
            }

            importer.clipAnimations = clips;
        }

        /// <summary>Loads the controller, creating it (or refreshing its clips) from the imported mutant model.</summary>
        public static AnimatorController LoadOrCreate()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = CreateController();
            }

            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (Enum.TryParse(child.state.name, out UnitPose pose))
                {
                    child.state.motion = LoadClip(ClipNameFor(pose));
                }
            }

            DriveRunSpeed(controller);
            return controller;
        }

        private static AnimatorController CreateController()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            foreach (UnitPose pose in Enum.GetValues(typeof(UnitPose)))
            {
                states.AddState(pose.ToString());
            }

            states.defaultState = states.states.First(child => child.state.name == UnitPose.Idle.ToString()).state;
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = UnitAnimationView.RunSpeedParameter,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f,
            });
            return controller;
        }

        // The run state plays at the speed the view sets, so the feet keep pace with the NavMeshAgent.
        private static void DriveRunSpeed(AnimatorController controller)
        {
            AnimatorState run = controller.layers[0].stateMachine.states
                .Select(child => child.state)
                .First(state => state.name == UnitPose.Run.ToString());
            run.speedParameterActive = true;
            run.speedParameter = UnitAnimationView.RunSpeedParameter;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static string ClipNameFor(UnitPose pose)
        {
            switch (pose)
            {
                case UnitPose.Idle:
                case UnitPose.Crouch:
                    return IdleClip;
                case UnitPose.Run:
                    return RunClip;
                case UnitPose.Aim:
                    return AttackClip;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "No mutant clip for this pose.");
            }
        }

        private static AnimationClip LoadClip(string clipName)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(asset => asset.name == clipName);
            if (clip == null)
            {
                throw new InvalidOperationException($"{ModelPath} has no '{clipName}' clip; was its rig configured by {nameof(ConfigureRig)}?");
            }

            return clip;
        }

        private static string ActionName(string takeName)
        {
            int separator = takeName.LastIndexOf(TakeNameSeparator);
            return separator < 0 ? takeName : takeName.Substring(separator + 1);
        }
    }
}
