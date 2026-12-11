using UnityEngine;

namespace Lcsay.Yiyi
{
    /// <summary>天线弹簧：整只被拖动或弹跳时天线跟着甩，叠加在动画之上。</summary>
    [DefaultExecutionOrder(100)]
    public class YiyiSpring : MonoBehaviour
    {
        public Transform bone;
        public Transform tip;
        public float stiffness = 120f;
        public float damping = 8f;
        [Range(0, 60)] public float maxAngle = 35f;

        Vector3 _pos, _vel;
        bool _ready;

        void LateUpdate()
        {
            if (bone == null || tip == null) return;
            var rest = tip.position;
            if (!_ready || (rest - _pos).sqrMagnitude > 1f) // 首帧或瞬移
            {
                _pos = rest;
                _vel = Vector3.zero;
                _ready = true;
            }
            var dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            _vel += ((rest - _pos) * stiffness - _vel * damping) * dt;
            _pos += _vel * dt;
            // Animator 每帧会重写骨骼，这里直接在其结果上偏转
            var swing = Quaternion.FromToRotation(rest - bone.position, _pos - bone.position);
            bone.rotation = Quaternion.RotateTowards(Quaternion.identity, swing, maxAngle) * bone.rotation;
        }
    }
}
