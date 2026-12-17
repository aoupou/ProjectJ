// 상태 이름(Idle, WalkingOn 등)으로 애니메이션 찾아줌. 그림 묶음 바뀌면 목록 다시 만듦

using System;
using System.Collections.Generic;
using UnityEngine;

// 만들기: 우클릭 Create → Animation → Animation Collection (Editor/AnimationCollectionCreator.cs가 Animations/Collections에 만듦)
public class SpriteAnimationCollection : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string state;
        public SpriteAnimationData animation;
    }

    [Serializable]
    public struct ComboStep
    {
        public SpriteAnimationData attack;
        [Tooltip("이 단계 다음 콤보 입력을 기다리는 동안 재생되는 마무리 애니메이션(선택)")]
        public SpriteAnimationData end;
    }

    [Serializable]
    public struct Combo
    {
        public string name;
        public List<ComboStep> steps;
    }

    public string defaultState = "Idle";
    public List<Entry> entries = new List<Entry>();
    public List<Combo> combos = new List<Combo>();

    private Dictionary<string, SpriteAnimationData> lookup;

    private void OnEnable()
    {
        lookup = null; // 다시 만들게 비움
    }

    private void OnValidate()
    {
        lookup = null; // 인스펙터에서 바꾸면 다시 만들게 비움
    }

    public SpriteAnimationData Get(string state)
    {
        // 처음 부를 때 이름 → 애니메이션 목록 만들어둠
        if (lookup == null)
        {
            lookup = new Dictionary<string, SpriteAnimationData>(StringComparer.OrdinalIgnoreCase);

            foreach (Entry e in entries)
            {
                if (!string.IsNullOrEmpty(e.state) && e.animation != null)
                {
                    lookup[e.state] = e.animation;
                }
            }
        }

        if (state == null)
        {
            return null;
        }

        SpriteAnimationData anim;
        if (lookup.TryGetValue(state, out anim))
        {
            return anim;
        }

        return null;
    }
}
