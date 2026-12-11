using UnityEngine;

namespace Lcsay.Yiyi
{
    /// <summary>眼睛跟着目标看（默认主相机）。只改 _Gaze，不影响动画里的 _Expression / _Look。</summary>
    public class YiyiGaze : MonoBehaviour
    {
        public Renderer eyes;
        public Transform head;
        public Transform target;
        [Range(0, 0.02f)] public float range = 0.014f;
        public float smooth = 8f;

        static readonly int Gaze = Shader.PropertyToID("_Gaze");
        MaterialPropertyBlock _block;
        Vector2 _current;

        void LateUpdate()
        {
            var t = target != null ? target : Camera.main != null ? Camera.main.transform : null;
            if (t == null || eyes == null || head == null) return;
            var local = transform.InverseTransformDirection(t.position - head.position).normalized;
            // 背对时回正；局部 +x 在观众看来是左边
            var want = local.z > 0.2f ? new Vector2(-local.x, local.y) * range * 1.6f : Vector2.zero;
            want = Vector2.ClampMagnitude(want, range);
            _current = Vector2.Lerp(_current, want, 1 - Mathf.Exp(-smooth * Time.deltaTime));
            _block ??= new MaterialPropertyBlock();
            eyes.GetPropertyBlock(_block);
            _block.SetVector(Gaze, _current);
            eyes.SetPropertyBlock(_block);
        }
    }
}
