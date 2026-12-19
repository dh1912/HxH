using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HunterNenRPG.Core;
using HunterNenRPG.Data;

namespace HunterNenRPG.Battle
{
    public class BattleUnit : MonoBehaviour
    {
        public HeroData Data { get; private set; }
        public bool IsPlayerTeam { get; private set; }
        public int Level { get; private set; }
        public int Stars { get; private set; }

        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public int BaseAtk { get; private set; }
        public int Def { get; private set; }
        public int Speed { get; private set; }

        public int CurrentAura { get; private set; }
        public int MaxAura => 100;
        public int Shield { get; private set; }

        public int AtkBuffTurns { get; private set; }
        public float AtkBuffRatio { get; private set; }
        public int StunTurns { get; private set; }

        // Action Value kiểu Honkai: Star Rail (nhỏ hơn => đến lượt trước)
        public float ActionValue { get; set; }

        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; }

        public bool IsAlive => CurrentHp > 0;
        public int EffectiveAtk => Mathf.RoundToInt(BaseAtk * (AtkBuffTurns > 0 ? 1f + AtkBuffRatio : 1f));

        public Transform AuraRing { get; set; }
        public Transform SelectionRing { get; set; }
        public Transform OrbitalOrb { get; set; }
        public List<Renderer> BodyRenderers { get; } = new List<Renderer>();

        private readonly Dictionary<string, int> _skillCooldowns = new Dictionary<string, int>();
        private Vector3 _baseScale;
        private float _idleOffset;

        public void Initialize(HeroData data, bool isPlayerTeam, int level, int stars, float statMultiplier, Vector3 homePos, Quaternion homeRot)
        {
            Data = data;
            IsPlayerTeam = isPlayerTeam;
            Level = level;
            Stars = stars;

            MaxHp = Mathf.Max(100, Mathf.RoundToInt(data.GetScaledHp(level, stars) * statMultiplier));
            CurrentHp = MaxHp;
            BaseAtk = Mathf.Max(20, Mathf.RoundToInt(data.GetScaledAtk(level, stars) * statMultiplier));
            Def = Mathf.Max(10, Mathf.RoundToInt(data.GetScaledDef(level, stars) * statMultiplier));
            Speed = Mathf.Max(50, data.GetScaledSpeed(stars));

            CurrentAura = isPlayerTeam ? 35 : 20;
            Shield = 0;
            AtkBuffTurns = 0;
            AtkBuffRatio = 0f;
            StunTurns = 0;

            HomePosition = homePos;
            HomeRotation = homeRot;
            transform.position = homePos;
            transform.rotation = homeRot;
            _baseScale = transform.localScale;
            _idleOffset = Random.Range(0f, 6.28f);

            ResetActionValue();
        }

        public void ResetActionValue()
        {
            ActionValue = 10000f / Mathf.Max(1f, Speed);
        }

        public void TickTurnStart()
        {
            var keys = new List<string>(_skillCooldowns.Keys);
            foreach (string k in keys)
            {
                if (_skillCooldowns[k] > 0) _skillCooldowns[k]--;
            }

            if (AtkBuffTurns > 0) AtkBuffTurns--;
        }

        public int GetCooldown(SkillData skill)
        {
            if (skill == null) return 0;
            return _skillCooldowns.TryGetValue(skill.skillId, out int cd) ? cd : 0;
        }

        public void PutOnCooldown(SkillData skill)
        {
            if (skill != null && skill.cooldownTurns > 0)
            {
                _skillCooldowns[skill.skillId] = skill.cooldownTurns;
            }
        }

        public bool CanUseSkill(SkillData skill)
        {
            if (skill == null) return false;
            return CurrentAura >= skill.auraCost && GetCooldown(skill) <= 0;
        }

        public void SpendOrGainAura(SkillData skill)
        {
            if (skill == null) return;
            CurrentAura = Mathf.Clamp(CurrentAura - skill.auraCost + skill.auraGain, 0, MaxAura);
        }

        public int TakeDamage(int rawDamage)
        {
            if (!IsAlive) return 0;
            int remaining = Mathf.Max(1, rawDamage);

            if (Shield > 0)
            {
                int absorbed = Mathf.Min(Shield, remaining);
                Shield -= absorbed;
                remaining -= absorbed;
            }

            CurrentHp = Mathf.Max(0, CurrentHp - remaining);
            if (!IsAlive)
            {
                StartCoroutine(PlayDeathCollapse());
            }
            return rawDamage;
        }

        public int Heal(int amount)
        {
            if (!IsAlive) return 0;
            int actual = Mathf.Min(MaxHp - CurrentHp, Mathf.Max(1, amount));
            CurrentHp += actual;
            return actual;
        }

        public void AddShield(int amount)
        {
            if (!IsAlive) return;
            Shield += Mathf.Max(0, amount);
        }

        public void ApplyAtkBuff(float ratio, int turns)
        {
            AtkBuffRatio = Mathf.Max(AtkBuffRatio, ratio);
            AtkBuffTurns = Mathf.Max(AtkBuffTurns, turns);
        }

        public void ApplyStun(int turns)
        {
            StunTurns = Mathf.Max(StunTurns, turns);
        }

        public void ConsumeStun()
        {
            if (StunTurns > 0) StunTurns--;
        }

        public void SetSelected(bool selected)
        {
            if (SelectionRing != null) SelectionRing.gameObject.SetActive(selected);
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Hiệu ứng thở nhẹ + xoay vòng Niệm
            float pulse = Mathf.Sin(Time.time * 2.4f + _idleOffset);
            transform.localScale = new Vector3(
                _baseScale.x,
                _baseScale.y * (1f + pulse * 0.025f),
                _baseScale.z
            );

            if (AuraRing != null)
            {
                AuraRing.Rotate(Vector3.up, 42f * Time.deltaTime, Space.Self);
            }

            if (OrbitalOrb != null)
            {
                float angle = Time.time * 2.1f + _idleOffset;
                OrbitalOrb.localPosition = new Vector3(Mathf.Cos(angle) * 0.65f, 1.35f + pulse * 0.12f, Mathf.Sin(angle) * 0.65f);
            }
        }

        public IEnumerator PlayAttackLunge(Vector3 targetPos, Color burstColor, bool isUltimate, float speedScale)
        {
            Vector3 attackSpot = Vector3.Lerp(HomePosition, targetPos, 0.72f);
            float moveTime = (isUltimate ? 0.28f : 0.20f) / speedScale;
            float t = 0f;

            while (t < moveTime)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / moveTime);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                transform.position = Vector3.Lerp(HomePosition, attackSpot, ease);
                yield return null;
            }

            // Spawn quả cầu Niệm bùng nổ đơn giản
            SpawnImpactBurst(targetPos + Vector3.up * 1.1f, burstColor, isUltimate ? 2.4f : 1.35f, speedScale);

            yield return new WaitForSeconds((isUltimate ? 0.26f : 0.14f) / speedScale);

            t = 0f;
            while (t < moveTime)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / moveTime);
                transform.position = Vector3.Lerp(attackSpot, HomePosition, u);
                yield return null;
            }

            transform.position = HomePosition;
        }

        public IEnumerator PlayCastPulse(Color burstColor, float speedScale)
        {
            SpawnImpactBurst(transform.position + Vector3.up * 1.0f, burstColor, 1.9f, speedScale);
            yield return new WaitForSeconds(0.32f / speedScale);
        }

        public IEnumerator PlayHitFlash(float speedScale)
        {
            var originalColors = new List<Color>();
            foreach (var r in BodyRenderers)
            {
                if (r != null && r.material.HasProperty("_BaseColor"))
                    originalColors.Add(r.material.GetColor("_BaseColor"));
                else if (r != null && r.material.HasProperty("_Color"))
                    originalColors.Add(r.material.GetColor("_Color"));
                else
                    originalColors.Add(Color.white);

                if (r != null)
                {
                    if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", Color.white);
                    if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", Color.white);
                }
            }

            Vector3 knockPos = HomePosition - transform.forward * 0.25f;
            transform.position = knockPos;
            yield return new WaitForSeconds(0.11f / speedScale);

            for (int i = 0; i < BodyRenderers.Count; i++)
            {
                var r = BodyRenderers[i];
                if (r == null) continue;
                if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", originalColors[i]);
                if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", originalColors[i]);
            }
            if (IsAlive) transform.position = HomePosition;
        }

        private IEnumerator PlayDeathCollapse()
        {
            float t = 0f;
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.35f);
                transform.localScale = Vector3.Lerp(startScale, new Vector3(startScale.x, 0.05f, startScale.z), u);
                transform.position = startPos + Vector3.down * (u * 0.4f);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private void SpawnImpactBurst(Vector3 pos, Color color, float maxRadius, float speedScale)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "NenBurstVFX";
            sphere.transform.position = pos;
            sphere.transform.localScale = Vector3.one * 0.2f;
            Destroy(sphere.GetComponent<Collider>());

            var renderer = sphere.GetComponent<Renderer>();
            renderer.material = ProceduralVisualUtility.CreateSafeLitMaterial(color, true, 2.2f, 0.8f);

            StartCoroutine(AnimateBurst(sphere, maxRadius, speedScale));
        }

        private static IEnumerator AnimateBurst(GameObject go, float maxRadius, float speedScale)
        {
            float duration = 0.28f / speedScale;
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.25f, maxRadius, 1f - Mathf.Pow(1f - u, 2f));
                go.transform.localScale = Vector3.one * s;
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
