using Controller;
using Player;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace UI
{
    [RequireComponent(typeof(Image))]
    public class SignalMarkView : MonoBehaviour
    {
        private Image m_image;
        private SignalReceiver m_signalReceiver;
        private PlayerMovement m_playerMovement;

        private static readonly int Shader_AngleStart = Shader.PropertyToID("_AngleStart");
        private static readonly int Shader_AngleEnd = Shader.PropertyToID("_AngleEnd");

        [SerializeField] private float m_tweenDuration = 0.5f;
        private float m_currentHalfAngle;
        private bool m_isShowing;
        private Tween m_angleTween;

        private void Awake()
        {
            m_image = GetComponent<Image>();
            transform.localScale = Vector3.zero;
            m_image.enabled = false;
        }

        private void Start()
        {
            m_signalReceiver = GameManager.instance.signalReceiver;
            m_playerMovement = GameManager.instance.playerMovement;
            
            m_signalReceiver.OnSignalAreaUpdated += HandleSignalAreaUpdated;
            
            // 初始同步一次状态
            HandleSignalAreaUpdated(Vector3.zero, 0);
        }

        private void OnDestroy()
        {
            if (m_signalReceiver != null)
            {
                m_signalReceiver.OnSignalAreaUpdated -= HandleSignalAreaUpdated;
            }
        }

        private void HandleSignalAreaUpdated(Vector3 center, float radius)
        {
            bool shouldShow = radius > 0.0001f;
            bool isFirstAppearance = false;

            if (shouldShow && !m_isShowing)
            {
                m_isShowing = true;
                isFirstAppearance = true;
                m_image.enabled = true;
                transform.DOScale(1f, m_tweenDuration).SetEase(Ease.OutBack);
            }
            else if (!shouldShow && m_isShowing)
            {
                m_isShowing = false;
                transform.DOScale(0f, m_tweenDuration).SetEase(Ease.InBack).OnComplete(() => m_image.enabled = false);
            }

            if (shouldShow)
            {
                UpdateSignalMark(m_playerMovement.worldPosition, center, radius, isFirstAppearance);
            }
        }

        private void UpdateSignalMark(Vector3 playerPosition, Vector3 signalCenter, float signalRadius, bool instantRotation = false)
        {
            Vector2 direction = signalCenter - playerPosition;
            float distance = direction.magnitude;

            if (distance < 0.001f)
            {
                // 玩家就在圆心，显示全圆
                TweenSectorAngles(180f, instantRotation);
                return;
            }

            // 1. 旋转：让图片正上方 (Vector2.up) 指向圆心
            float lookAtRotation = Vector2.SignedAngle(Vector2.up, direction);
            if (instantRotation)
            {
                transform.eulerAngles = new Vector3(0, 0, lookAtRotation);
            }
            else
            {
                transform.DORotate(new Vector3(0, 0, lookAtRotation), m_tweenDuration).SetEase(Ease.OutSine);
            }

            // 2. 计算张角：使得裁切线与圆相切
            // sin(theta) = r / d
            float halfAngle = 180f;
            if (distance > signalRadius)
            {
                float sinTheta = Mathf.Clamp01(signalRadius / distance);
                halfAngle = Mathf.Asin(sinTheta) * Mathf.Rad2Deg;
            }

            // 3. 动画设置材质参数
            TweenSectorAngles(halfAngle, instantRotation);
        }

        private void TweenSectorAngles(float targetHalfAngle, bool instant = false)
        {
            m_angleTween?.Kill();
            if (instant)
            {
                m_currentHalfAngle = targetHalfAngle;
                SetSectorAngles(-m_currentHalfAngle, m_currentHalfAngle);
            }
            else
            {
                m_angleTween = DOTween.To(() => m_currentHalfAngle, x => 
                {
                    m_currentHalfAngle = x;
                    SetSectorAngles(-m_currentHalfAngle, m_currentHalfAngle);
                }, targetHalfAngle, m_tweenDuration).SetEase(Ease.OutSine);
            }
        }

        private void SetSectorAngles(float start, float end)
        {
            if (m_image.material != null)
            {
                m_image.material.SetFloat(Shader_AngleStart, start);
                m_image.material.SetFloat(Shader_AngleEnd, end);
            }
        }
    }
}