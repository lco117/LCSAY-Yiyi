using UnityEngine;

namespace Lcsay.Yiyi
{
    /// <summary>和 2D 表情包一一对应的状态；数值就是 Animator 的 Mood 参数。</summary>
    public enum YiyiMood
    {
        Idle = 0, Hi = 1, Ok = 2, Huh = 3, Translating = 4, Again = 5, Love = 6, Cry = 7,
        Angry = 8, Shock = 9, Awesome = 10, Sleep = 11, Wink = 12, Recording = 13, Talk = 14,
        Peek = 15, Wave = 16, Cheer = 17, Clap = 18, Dance = 19, Spin = 20, Dizzy = 21, Shy = 22,
        Sad = 23, Smug = 24, Listening = 25, Loading = 26, Jump = 27, LookAround = 28, Translated = 29
    }

    /// <summary>
    /// 方便在代码和 Inspector 里切状态。所有表现都在动画里，
    /// 不用这个脚本（比如 VRChat 里）直接设 Animator 的 Mood 整数就行。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class Yiyi : MonoBehaviour
    {
        public YiyiMood mood = YiyiMood.Idle;

        Animator _animator;
        static readonly int Mood = Animator.StringToHash("Mood");

        void Awake() => _animator = GetComponent<Animator>();

        void OnEnable() => Apply();

        void OnValidate()
        {
            if (Application.isPlaying && _animator != null) Apply();
        }

        public void Show(YiyiMood next)
        {
            mood = next;
            Apply();
        }

        void Apply() => _animator.SetInteger(Mood, (int)mood);
    }
}
