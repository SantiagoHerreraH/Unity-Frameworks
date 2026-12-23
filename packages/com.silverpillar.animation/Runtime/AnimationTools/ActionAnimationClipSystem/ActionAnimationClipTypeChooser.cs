using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Animation
{
    [CreateAssetMenu(fileName = "ActionAnimationClipTypeChooser", menuName = "SilverPillar/Animation/ActionAnimationClipTypeChooser")]
    public class ActionAnimationClipTypeChooser : SaveableScriptableObject
    {
        [Title("Pre Action")]
        [OdinSerialize]
        private List<ChooseSingleValue<AnimationClip>> m_PreActionClips;

        [Title("Action")]
        [OdinSerialize]
        private List<ChooseSingleValue<AnimationClip>> m_ActionClips;

        [Title("Post Action")]
        [OdinSerialize]
        private List<ChooseSingleValue<AnimationClip>> m_PostActionClips;

        public ActionAnimationClipData CreateData()
        {
            ActionAnimationClipData data = null;
            CreateData(ref data);
            return data;
        }

        public void CreateData(ref ActionAnimationClipData data)
        {
            CreateData(ref data, null);
        }

        public void CreateData(ref ActionAnimationClipData data, GameObject owner)
        {
            data ??= new ActionAnimationClipData();

            ChooseClips(m_PreActionClips, data.PreActionClips, owner);
            ChooseClips(m_ActionClips, data.ActionClips, owner);
            ChooseClips(m_PostActionClips, data.PostActionClips, owner);
        }

        private static void ChooseClips(
            List<ChooseSingleValue<AnimationClip>> choosers,
            List<AnimationClip> clips,
            GameObject owner)
        {
            clips.Clear();

            if (choosers == null)
                return;

            if (clips.Capacity < choosers.Count)
                clips.Capacity = choosers.Count;

            for (int i = 0; i < choosers.Count; i++)
            {
                ChooseSingleValue<AnimationClip> chooser = choosers[i];

                if (chooser == null)
                    continue;

                // ScriptableObject assets can be shared by multiple characters.
                // Rebind owner-dependent choosers before each selection.
                if (owner != null && !chooser.SetGameObject(owner))
                    continue;

                chooser.Choose();

                if (chooser.TryGetChosenValue(out AnimationClip clip) &&
                    clip != null)
                {
                    clips.Add(clip);
                }
            }
        }
    }

    [Serializable]
    public class ActionAnimationClipData
    {
        [Title("Pre Action")]
        [SerializeField]
        private List<AnimationClip> m_PreActionClips;

        [Title("Action")]
        [SerializeField]
        private List<AnimationClip> m_ActionClips;

        [Title("Post Action")]
        [SerializeField]
        private List<AnimationClip> m_PostActionClips;

        public List<AnimationClip> PreActionClips => m_PreActionClips ??= new List<AnimationClip>();
        public List<AnimationClip> ActionClips => m_ActionClips ??= new List<AnimationClip>();
        public List<AnimationClip> PostActionClips => m_PostActionClips ??= new List<AnimationClip>();

        public ActionAnimationClipData()
        {
            m_PreActionClips = new List<AnimationClip>();
            m_ActionClips = new List<AnimationClip>();
            m_PostActionClips = new List<AnimationClip>();
        }

        public ActionAnimationClipData(ActionAnimationClipData other)
        {
            CopyFrom(other);
        }

        public void CopyFrom(ActionAnimationClipData other)
        {
            if (ReferenceEquals(this, other))
                return;

            CopyList(
                ref m_PreActionClips,
                other?.m_PreActionClips,
                other,
                m_ActionClips,
                m_PostActionClips);

            CopyList(
                ref m_ActionClips,
                other?.m_ActionClips,
                other,
                m_PreActionClips,
                m_PostActionClips);

            CopyList(
                ref m_PostActionClips,
                other?.m_PostActionClips,
                other,
                m_PreActionClips,
                m_ActionClips);
        }

        private static void CopyList(
            ref List<AnimationClip> destination,
            List<AnimationClip> source,
            ActionAnimationClipData sourceData,
            List<AnimationClip> siblingA,
            List<AnimationClip> siblingB)
        {
            // A destination list must be independent of all source lists
            // and of the other phase lists, not just its matching source.
            if (destination == null ||
                ReferenceEquals(destination, siblingA) ||
                ReferenceEquals(destination, siblingB) ||
                (sourceData != null &&
                 (ReferenceEquals(destination, sourceData.m_PreActionClips) ||
                  ReferenceEquals(destination, sourceData.m_ActionClips) ||
                  ReferenceEquals(destination, sourceData.m_PostActionClips))))
            {
                destination = source != null
                    ? new List<AnimationClip>(source)
                    : new List<AnimationClip>();

                return;
            }

            destination.Clear();

            if (source == null)
                return;

            if (destination.Capacity < source.Count)
                destination.Capacity = source.Count;

            destination.AddRange(source);
        }
    }
}
