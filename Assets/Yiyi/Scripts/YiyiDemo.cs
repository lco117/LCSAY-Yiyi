using System;
using UnityEngine;

namespace Lcsay.Yiyi
{
    /// <summary>演示场景用：按 Play 后点按钮切状态，鼠标右键拖动转着看。</summary>
    public class YiyiDemo : MonoBehaviour
    {
        public Yiyi yiyi;
        float _yaw;

#if ENABLE_LEGACY_INPUT_MANAGER
        void Update()
        {
            var cam = Camera.main;
            if (cam == null || !Input.GetMouseButton(1)) return;
            _yaw += Input.GetAxis("Mouse X") * 5f;
            var turn = Quaternion.Euler(0, _yaw, 0);
            cam.transform.position = turn * new Vector3(0, 0.3f, 1.5f);
            cam.transform.rotation = turn * Quaternion.Euler(0, 180, 0);
        }
#endif

        void OnGUI()
        {
            if (yiyi == null) return;
            var names = Enum.GetNames(typeof(YiyiMood));
            var pick = GUILayout.SelectionGrid((int)yiyi.mood, names, 2, GUILayout.Width(220));
            if (pick != (int)yiyi.mood) yiyi.Show((YiyiMood)pick);
        }
    }
}
