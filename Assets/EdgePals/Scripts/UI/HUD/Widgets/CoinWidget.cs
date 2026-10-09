using EdgePals.Data;
using TMPro;
using UnityEngine;

namespace EdgePals.UI
{
    /// <summary>
    /// Paw Coin icon and count. Every coin picked up flies from the pet to the counter along a
    /// little arc (a pooled image; the oldest is reused when a magnet pulls in a whole row),
    /// and the icon bounces when it lands.
    /// </summary>
    public sealed class CoinWidget : HudWidget
    {
        [Tooltip("Coin icon; flyers land here and it bounces.")]
        [SerializeField]
        private RectTransform icon;

        [Tooltip("Coin count.")]
        [SerializeField]
        private TMP_Text countText;

        [Tooltip("Full-screen layer the flying coins move in.")]
        [SerializeField]
        private RectTransform flyLayer;

        [Tooltip("Pooled flying coins, inactive at start.")]
        [SerializeField]
        private RectTransform[] flyers = new RectTransform[0];

        [Tooltip("Seconds a coin takes to reach the counter.")]
        [SerializeField]
        [Range(0.2f, 1.2f)]
        private float flySeconds = 0.55f;

        private struct Flight
        {
            public UiPulse Time;
            public Vector2 From;
        }

        private Flight[] _flights = new Flight[0];
        private int _next;
        private int _shown = -1;
        private UiPulse _bounce;

        public void EditorSetup(RectTransform coinIcon, TMP_Text count, RectTransform layer, RectTransform[] pool)
        {
            icon = coinIcon;
            countText = count;
            flyLayer = layer;
            flyers = pool;
        }

        /// <summary>The count on screen (for tests).</summary>
        public int ShownCount => _shown;

        protected override void OnBind()
        {
            if (_flights.Length != flyers.Length)
            {
                _flights = new Flight[flyers.Length];
            }

            if (Ctx.Director != null)
            {
                Ctx.Director.CollectibleCollected += HandleCollected;
            }

            OnRaceReset();
        }

        protected override void OnUnbind()
        {
            if (Ctx.Director != null)
            {
                Ctx.Director.CollectibleCollected -= HandleCollected;
            }
        }

        public override void OnRaceReset()
        {
            _shown = -1;
            for (int i = 0; i < flyers.Length; i++)
            {
                _flights[i].Time.Stop();
                flyers[i].gameObject.SetActive(false);
            }
        }

        private void HandleCollected(CollectibleDefinition definition, Vector3 worldPosition)
        {
            if (definition == null || definition.CoinValue <= 0 || flyers.Length == 0 || Ctx.Camera == null)
            {
                return;
            }

            Vector3 screen = Ctx.Camera.WorldToScreenPoint(worldPosition);
            if (screen.z <= 0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(flyLayer, screen, null, out Vector2 local))
            {
                return;
            }

            int i = _next;
            _next = (_next + 1) % flyers.Length;
            _flights[i].From = local;
            _flights[i].Time.Start(flySeconds);
            flyers[i].gameObject.SetActive(true);
            flyers[i].anchoredPosition = local;
        }

        private void Update()
        {
            if (!Bound)
            {
                return;
            }

            int coins = Ctx.Director != null ? Ctx.Director.PawCoins : 0;
            if (coins != _shown)
            {
                _shown = coins;
                countText.SetText("{0}", coins);
            }

            float dt = Time.deltaTime;
            Vector2 target = flyLayer.InverseTransformPoint(icon.position);
            for (int i = 0; i < _flights.Length; i++)
            {
                if (!_flights[i].Time.Running)
                {
                    continue;
                }

                _flights[i].Time.Tick(dt);
                float t = UiTween.EaseInOutSine(_flights[i].Time.Progress);
                Vector2 from = _flights[i].From;

                // A small upward arc so the coin visibly "hops" into the counter.
                Vector2 control = (from + target) * 0.5f + new Vector2(0f, 160f);
                Vector2 a = Vector2.Lerp(from, control, t);
                Vector2 b = Vector2.Lerp(control, target, t);
                flyers[i].anchoredPosition = Vector2.Lerp(a, b, t);
                float s = Mathf.Lerp(1.2f, 0.8f, t);
                flyers[i].localScale = new Vector3(s, s, 1f);

                if (!_flights[i].Time.Running)
                {
                    flyers[i].gameObject.SetActive(false);
                    _bounce.Start(0.25f);
                }
            }

            if (_bounce.Running)
            {
                _bounce.Tick(dt);
                float s = UiTween.Bounce(_bounce.Progress, 1.25f);
                icon.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
