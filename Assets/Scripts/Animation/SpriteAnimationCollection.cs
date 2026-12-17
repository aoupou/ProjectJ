// SpriteAnimator가 상태 이름으로 요청한 애니메이션을 찾아 준다. 그림 묶음이 바뀌면 조회 정보를 갱신한다.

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

    private void OnEnable() => lookup = null;
    private void OnValidate() => lookup = null;

    public SpriteAnimationData Get(string state)
    {
        if (lookup == null)
        {
            lookup = new Dictionary<string, SpriteAnimationData>(StringComparer.OrdinalIgnoreCase);
            foreach (Entry e in entries)
                if (!string.IsNullOrEmpty(e.state) && e.animation != null)
                    lookup[e.state] = e.animation;
        }
        return state != null && lookup.TryGetValue(state, out var anim) ? anim : null;
    }
}
