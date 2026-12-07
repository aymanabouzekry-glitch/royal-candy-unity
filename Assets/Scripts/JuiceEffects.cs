// Royal Candy — juice: pooled pop particles, floating score text,
// special-creation flash + ring, striped beams, explosive shockwaves,
// colour-bomb zaps, win confetti and a tiny screen shake for specials.
// No ParticleSystem assets: everything is a pooled UI Image / Text so it
// works with the runtime-built canvas. Particles are tinted per jewel.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class JuiceEffects : MonoBehaviour
    {
        private RectTransform _boardRoot;
        private Canvas _canvas;
        private readonly List<GameObject> _particlePool = new List<GameObject>();
        private Sprite _ringSprite;
        private bool _shaking;

        public void SetBoardRoot(RectTransform boardRoot)
        {
            _boardRoot = boardRoot;
            _canvas = boardRoot != null
                ? boardRoot.GetComponentInParent<Canvas>()
                : FindAnyObjectByType<Canvas>();
        }

        // ---------- Pop burst (pooled, tinted per jewel) ----------

        public void PopBurst(Vector2 boardPos, Sprite sprite, Color tint, int count)
        {
            if (_boardRoot == null) return;
            if (!SaveManager.AnimationsOn) return;
            for (int i = 0; i < count; i++)
            {
                GameObject p = GetParticle();
                p.transform.SetParent(_boardRoot, false);
                var rt = p.GetComponent<RectTransform>();
                rt.anchoredPosition = boardPos;
                rt.sizeDelta = new Vector2(26, 26);
                var img = p.GetComponent<Image>();
                img.sprite = sprite;
                img.color = tint;
                p.SetActive(true);
                float angle = (360f / count) * i + Random.Range(-18f, 18f);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                StartCoroutine(ParticleFly(p, boardPos, dir));
            }
        }

        private GameObject GetParticle()
        {
            foreach (var p in _particlePool)
                if (!p.activeSelf) return p;
            if (_particlePool.Count >= 48)
            {
                foreach (var p in _particlePool)
                    if (!p.activeSelf) return p;
                return _particlePool[0];
            }
            var go = new GameObject("Particle");
            go.AddComponent<Image>().raycastTarget = false;
            go.SetActive(false);
            _particlePool.Add(go);
            return go;
        }

        private IEnumerator ParticleFly(GameObject p, Vector2 start, Vector2 dir)
        {
            var rt = p.GetComponent<RectTransform>();
            var img = p.GetComponent<Image>();
            float t = 0f;
            float dur = 0.45f;
            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                float k = Mathf.Min(1f, t);
                rt.anchoredPosition = start + dir * (70f * k) + new Vector2(0, -30f * k * k);
                float s = 1f - 0.6f * k;
                rt.localScale = new Vector3(s, s, 1f);
                Color c = img.color;
                c.a = 1f - k;
                img.color = c;
                yield return null;
            }
            p.SetActive(false);
            rt.localScale = Vector3.one;
        }

        // ---------- Floating +score text ----------

        public void FloatingText(Vector2 boardPos, string text, Color color, float size = 34f)
        {
            if (_boardRoot == null) return;
            var go = new GameObject("FloatText");
            go.transform.SetParent(_boardRoot, false);
            var txt = go.AddComponent<Text>();
            txt.text = ArabicText.Fix(text);
            txt.fontSize = (int)size;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ??
                Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = boardPos;
            rt.sizeDelta = new Vector2(220, 60);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.07f, 0.02f);
            outline.effectDistance = new Vector2(2f, -2f);
            StartCoroutine(FloatUp(go));
        }

        private IEnumerator FloatUp(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            var txt = go.GetComponent<Text>();
            Vector2 start = rt.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.9f;
                float k = Mathf.Min(1f, t);
                rt.anchoredPosition = start + new Vector2(0, 70f * k);
                float s = 1f + 0.25f * Mathf.Sin(k * Mathf.PI);
                rt.localScale = new Vector3(s, s, 1f);
                Color c = txt.color;
                c.a = 1f - k * k;
                txt.color = c;
                yield return null;
            }
            Destroy(go);
        }

        // ---------- Special creation flash + ring ----------

        public void SpecialFlash(Vector2 boardPos, Color color)
        {
            if (_boardRoot == null) return;
            if (!SaveManager.AnimationsOn) return;
            var go = new GameObject("SpecialRing");
            go.transform.SetParent(_boardRoot, false);
            var img = go.AddComponent<Image>();
            img.sprite = RingSprite();
            img.color = color;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = boardPos;
            rt.sizeDelta = new Vector2(70, 70);
            StartCoroutine(RingExpand(go));
        }

        private Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float band = Mathf.Abs(d - size * 0.42f);
                    px[y * size + x] = band < 6f
                        ? new Color(1f, 0.85f, 0.35f, 1f)
                        : new Color(0, 0, 0, 0);
                }
            tex.SetPixels(px);
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _ringSprite;
        }

        private IEnumerator RingExpand(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            var img = go.GetComponent<Image>();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.4f;
                float k = Mathf.Min(1f, t);
                float s = 0.6f + 1.6f * k;
                rt.localScale = new Vector3(s, s, 1f);
                Color c = img.color;
                c.a = 1f - k;
                img.color = c;
                yield return null;
            }
            Destroy(go);
        }

        // ---------- Striped beam (stretched gold bar) ----------

        public void Beam(Vector2 fromBoardPos, Vector2 toBoardPos, Color color)
        {
            if (_boardRoot == null) return;
            var go = new GameObject("Beam");
            go.transform.SetParent(_boardRoot, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            Vector2 mid = (fromBoardPos + toBoardPos) * 0.5f;
            float len = Vector2.Distance(fromBoardPos, toBoardPos);
            rt.anchoredPosition = mid;
            rt.sizeDelta = new Vector2(len, 22f);
            float angle = Mathf.Atan2(toBoardPos.y - fromBoardPos.y, toBoardPos.x - fromBoardPos.x) * Mathf.Rad2Deg;
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            StartCoroutine(BeamFade(go));
        }

        private IEnumerator BeamFade(GameObject go)
        {
            var img = go.GetComponent<Image>();
            yield return new WaitForSeconds(0.25f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.2f;
                Color c = img.color;
                c.a = 1f - Mathf.Min(1f, t);
                img.color = c;
                yield return null;
            }
            Destroy(go);
        }

        // ---------- Explosive shockwave ----------

        public void Shockwave(Vector2 boardPos)
        {
            SpecialFlash(boardPos, new Color(1f, 0.7f, 0.2f));
            Shake(0.12f, 6f);
        }

        // ---------- Tiny screen shake (specials only) ----------

        public void Shake(float duration, float amplitude)
        {
            if (_boardRoot == null || _shaking || !SaveManager.AnimationsOn) return;
            StartCoroutine(ShakeRoutine(duration, amplitude));
        }

        private IEnumerator ShakeRoutine(float duration, float amplitude)
        {
            _shaking = true;
            Vector2 basePos = _boardRoot.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _boardRoot.anchoredPosition = basePos + new Vector2(
                    Random.Range(-amplitude, amplitude),
                    Random.Range(-amplitude, amplitude));
                yield return null;
            }
            _boardRoot.anchoredPosition = basePos;
            _shaking = false;
        }

        // ---------- Win confetti ----------

        public void Confetti()
        {
            if (_canvas == null) return;
            StartCoroutine(ConfettiRoutine());
        }

        private IEnumerator ConfettiRoutine()
        {
            var canvasRt = _canvas.GetComponent<RectTransform>();
            float halfW = canvasRt.rect.width / 2f;
            float top = canvasRt.rect.height / 2f;
            for (int i = 0; i < 90; i++)
            {
                var go = new GameObject("Confetti");
                go.transform.SetParent(_canvas.transform, false);
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                JewelType jt = (JewelType)Random.Range(0, 6);
                img.sprite = JewelSpriteFactory.GetSprite(jt, SpecialType.None);
                img.color = JewelData.GetColor(jt);
                var rt = go.GetComponent<RectTransform>();
                float size = Random.Range(16f, 34f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), top + Random.Range(0, 120f));
                StartCoroutine(ConfettiFall(go, Random.Range(1.2f, 2.2f)));
                if (i % 6 == 0) yield return new WaitForSeconds(0.03f);
            }
        }

        private IEnumerator ConfettiFall(GameObject go, float duration)
        {
            var rt = go.GetComponent<RectTransform>();
            var img = go.GetComponent<Image>();
            Vector2 start = rt.anchoredPosition;
            float drift = Random.Range(-120f, 120f);
            float spin = Random.Range(-360f, 360f);
            float t = 0f;
            while (t < 1f && go != null)
            {
                t += Time.deltaTime / duration;
                float k = Mathf.Min(1f, t);
                rt.anchoredPosition = start + new Vector2(drift * k, -1400f * k * k);
                rt.localRotation = Quaternion.Euler(0, 0, spin * k);
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
