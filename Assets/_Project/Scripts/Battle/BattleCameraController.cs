using UnityEngine;

namespace HunterNenRPG.Battle
{
    /// <summary>
    /// Camera 3D động cho sảnh chờ và đấu trường theo lượt (zoom mượt khi tung chiêu, rung nhẹ khi chí mạng).
    /// </summary>
    public class BattleCameraController : MonoBehaviour
    {
        private Vector3 _targetPos = new Vector3(0f, 5.2f, -10.5f);
        private Vector3 _targetLook = new Vector3(0f, 1.2f, 0f);
        private float _shakeTimer = 0f;
        private float _shakeStrength = 0f;
        private bool _isLobbyView = true;

        public void SetLobbyView()
        {
            _isLobbyView = true;
            _targetPos = new Vector3(2.8f, 2.9f, -6.2f);
            _targetLook = new Vector3(0f, 1.2f, 0f);
        }

        public void SetBattleOverview()
        {
            _isLobbyView = false;
            _targetPos = new Vector3(0f, 5.0f, -11.2f);
            _targetLook = new Vector3(0f, 1.1f, 0.2f);
        }

        public void FocusUnit(Vector3 unitPos, bool closeUp = false)
        {
            _isLobbyView = false;
            Vector3 offset = closeUp ? new Vector3(-2.4f, 2.5f, -4.8f) : new Vector3(unitPos.x * 0.35f, 4.1f, -9.2f);
            _targetPos = unitPos + offset;
            _targetLook = unitPos + Vector3.up * 1.15f;
        }

        public void TriggerShake(float duration = 0.2f, float strength = 0.18f)
        {
            _shakeTimer = duration;
            _shakeStrength = strength;
        }

        private void LateUpdate()
        {
            Vector3 desiredPos = _targetPos;
            if (_isLobbyView)
            {
                desiredPos += new Vector3(Mathf.Sin(Time.time * 0.45f) * 0.85f, Mathf.Sin(Time.time * 0.65f) * 0.15f, 0f);
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 4.2f);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                transform.position += Random.insideUnitSphere * _shakeStrength;
            }

            Quaternion lookRot = Quaternion.LookRotation((_targetLook - transform.position).normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 5.0f);
        }
    }
}
