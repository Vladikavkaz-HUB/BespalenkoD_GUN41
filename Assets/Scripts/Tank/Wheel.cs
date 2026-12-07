using UnityEngine;

namespace Tanks
{
    /// <summary>
    /// Управляет логикой колес и эффектами
    /// </summary>
    public class Wheel : MonoBehaviour
    {
        [SerializeField, Tooltip("Ссылка на коллайдер колеса")]
        private WheelCollider _collider;
        [SerializeField, Tooltip("Ссылка на меш колеса")]
        private Transform _mesh;

        private Vector3 _visualCenter;
        private Quaternion _visualRotation;

        /// <summary>
        /// Угол поворота колеса вдоль своей оси Y
        /// </summary>
        public float SteerAngle
        {
            get => _collider.steerAngle;
            set => _collider.steerAngle = value;
        }

        /// <summary>
        /// Флаг, на земле-ли стоит колесо
        /// </summary>
        public bool IsGrounded => _collider.isGrounded;

        /// <summary>
        /// Крутящий момент колеса
        /// </summary>
        public float Torque
        {
            get => _collider.motorTorque;
            set => _collider.motorTorque = value;
        }

        /// <summary>
        /// Тормозной момент колеса
        /// </summary>
        public float Brake
        {
            get => _collider.brakeTorque;
            set => _collider.brakeTorque = value;
        }

        /// <summary>
        /// Информация о коллизии колеса
        /// </summary>
        public WheelHit GetGroundHit
        {
            get
            {
                _collider.GetGroundHit(out var hit);
                return hit;
            }
        }

        private void Awake()
        {
            if (_collider == null || _mesh == null)
            {
                Debug.LogError("Incorrect configuration", this);
                return;
            }

            var meshFilter = _mesh.GetComponent<MeshFilter>();
            _visualCenter = meshFilter != null ? meshFilter.sharedMesh.bounds.center : Vector3.zero;
            _visualRotation = Quaternion.Inverse(_collider.transform.rotation) * _mesh.rotation;
        }
        
        /// <summary>
        /// Обновление визуальной составляющей колеса по физической
        /// </summary>
        public void UpdateVisual()
        {
            _collider.GetWorldPose(out var position, out var rotation);
            _mesh.rotation = rotation * _visualRotation;
            _mesh.position = position - _mesh.TransformVector(_visualCenter);
        }
    }
}