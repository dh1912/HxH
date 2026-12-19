using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HunterNenRPG.Core;
using HunterNenRPG.Data;

namespace HunterNenRPG.Battle
{
    public struct FloatingTextEvent
    {
        public Vector3 worldPosition;
        public string text;
        public Color color;
    }

    /// <summary>
    /// Điều phối toàn bộ trận chiến 3D theo lượt (Turn-based Action Value kiểu Honkai: Star Rail).
    /// Hỗ trợ chọn mục tiêu, 3 kỹ năng/tướng, Auto-Battle, tăng tốc 2x và tính tương khắc hệ Niệm.
    /// </summary>
    public class TurnBasedBattleManager : MonoBehaviour
    {
        public BattleState State { get; private set; } = BattleState.Preparing;
        public BattleUnit ActiveUnit { get; private set; }
        public BattleUnit SelectedEnemy { get; private set; }

        public List<BattleUnit> PlayerUnits { get; } = new List<BattleUnit>();
        public List<BattleUnit> EnemyUnits { get; } = new List<BattleUnit>();
        public List<BattleUnit> AllUnits { get; } = new List<BattleUnit>();

        public bool AutoBattle { get; set; }
        public bool DoubleSpeed { get; set; }
        public string LastCombatLog { get; private set; } = "";

        public event Action OnBattleUpdated;
        public event Action<FloatingTextEvent> OnFloatingText;
        public event Action<bool, StageData> OnBattleEnded;

        private GameManager _gm;
        private StageData _stage;
        private BattleCameraController _cam;
        private Transform _arenaUnitsRoot;
        private bool _battleRunning;

        public void Setup(GameManager gm, BattleCameraController cam, Transform arenaUnitsRoot)
        {
            _gm = gm;
            _cam = cam;
            _arenaUnitsRoot = arenaUnitsRoot;
        }

        public void StartStage(StageData stage)
        {
            StopAllCoroutines();
            ClearArena();

            _stage = stage;
            State = BattleState.Preparing;
            AutoBattle = false;
            LastCombatLog = $"Bắt đầu: {stage.stageName}";

            // Spawn đội người chơi (bên trái, quay mặt sang phải)
            var squad = _gm.SaveData.selectedSquadIds;
            for (int i = 0; i < squad.Count; i++)
            {
                var data = _gm.GetHeroData(squad[i]);
                var owned = _gm.GetOwnedHero(squad[i]);
                if (data == null || owned == null) continue;

                Vector3 pos = GetFormationPosition(i, squad.Count, true);
                Quaternion rot = Quaternion.LookRotation(Vector3.right);
                var unit = BattleVisualFactory.SpawnBattleUnit(data, true, owned.level, owned.stars, 1.0f, pos, rot, _arenaUnitsRoot);
                PlayerUnits.Add(unit);
                AllUnits.Add(unit);
            }

            // Spawn đội địch (bên phải, quay mặt sang trái)
            int enemyCount = stage.enemies.Count;
            for (int i = 0; i < enemyCount; i++)
            {
                var entry = stage.enemies[i];
                if (entry.enemyHero == null) continue;

                Vector3 pos = GetFormationPosition(i, enemyCount, false);
                Quaternion rot = Quaternion.LookRotation(Vector3.left);
                var unit = BattleVisualFactory.SpawnBattleUnit(entry.enemyHero, false, entry.level, entry.stars, entry.statMultiplier, pos, rot, _arenaUnitsRoot);
                EnemyUnits.Add(unit);
                AllUnits.Add(unit);
            }

            SelectedEnemy = EnemyUnits.FirstOrDefault(u => u.IsAlive);
            UpdateSelectionRings();

            _cam.SetBattleOverview();
            _battleRunning = true;
            OnBattleUpdated?.Invoke();
            StartCoroutine(AdvanceToNextTurn());
        }

        public void ClearArena()
        {
            StopAllCoroutines();
            _battleRunning = false;

            if (_arenaUnitsRoot != null)
            {
                for (int i = _arenaUnitsRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(_arenaUnitsRoot.GetChild(i).gameObject);
                }
            }

            PlayerUnits.Clear();
            EnemyUnits.Clear();
            AllUnits.Clear();
            ActiveUnit = null;
            SelectedEnemy = null;
        }

        public void SelectEnemy(BattleUnit enemy)
        {
            if (enemy == null || enemy.IsPlayerTeam || !enemy.IsAlive) return;
            SelectedEnemy = enemy;
            UpdateSelectionRings();
            OnBattleUpdated?.Invoke();
        }

        public List<BattleUnit> GetTurnOrderPreview(int count = 5)
        {
            return AllUnits
                .Where(u => u.IsAlive)
                .OrderBy(u => u.ActionValue)
                .Take(count)
                .ToList();
        }

        public void ToggleAutoBattle()
        {
            AutoBattle = !AutoBattle;
            if (AutoBattle && State == BattleState.WaitingForPlayer && ActiveUnit != null && ActiveUnit.IsPlayerTeam)
            {
                var chosenSkill = PickBestSkillForUnit(ActiveUnit);
                StartCoroutine(ExecuteSkillRoutine(ActiveUnit, chosenSkill));
            }
            else
            {
                OnBattleUpdated?.Invoke();
            }
        }

        public void UsePlayerSkill(int skillIndex)
        {
            if (State != BattleState.WaitingForPlayer || ActiveUnit == null || !ActiveUnit.IsPlayerTeam) return;
            if (skillIndex < 0 || skillIndex >= ActiveUnit.Data.skills.Count) return;

            var skill = ActiveUnit.Data.skills[skillIndex];
            if (!ActiveUnit.CanUseSkill(skill)) return;

            StartCoroutine(ExecuteSkillRoutine(ActiveUnit, skill));
        }

        private IEnumerator AdvanceToNextTurn()
        {
            float speedScale = DoubleSpeed ? 2.0f : 1.0f;

            while (_battleRunning)
            {
                if (CheckBattleEnd()) yield break;

                var alive = AllUnits.Where(u => u.IsAlive).ToList();
                if (alive.Count == 0) yield break;

                // Chọn unit có ActionValue nhỏ nhất đến lượt
                alive.Sort((a, b) => a.ActionValue.CompareTo(b.ActionValue));
                BattleUnit next = alive[0];
                float delta = next.ActionValue;
                foreach (var u in alive) u.ActionValue -= delta;

                ActiveUnit = next;
                ActiveUnit.TickTurnStart();

                if (SelectedEnemy == null || !SelectedEnemy.IsAlive)
                {
                    SelectedEnemy = EnemyUnits.FirstOrDefault(u => u.IsAlive);
                }
                UpdateSelectionRings();

                // Kiểm tra Choáng
                if (ActiveUnit.StunTurns > 0)
                {
                    ActiveUnit.ConsumeStun();
                    LastCombatLog = $"{ActiveUnit.Data.displayName} đang bị choáng, bỏ qua lượt!";
                    OnFloatingText?.Invoke(new FloatingTextEvent
                    {
                        worldPosition = ActiveUnit.transform.position + Vector3.up * 2.4f,
                        text = "CHOÁNG!",
                        color = new Color(1f, 0.9f, 0.25f)
                    });
                    ActiveUnit.ResetActionValue();
                    OnBattleUpdated?.Invoke();
                    yield return new WaitForSeconds(0.55f / speedScale);
                    continue;
                }

                if (ActiveUnit.IsPlayerTeam)
                {
                    if (AutoBattle)
                    {
                        var chosenSkill = PickBestSkillForUnit(ActiveUnit);
                        yield return StartCoroutine(ExecuteSkillRoutine(ActiveUnit, chosenSkill));
                    }
                    else
                    {
                        State = BattleState.WaitingForPlayer;
                        LastCombatLog = $"Lượt của {ActiveUnit.Data.displayName} — Chọn kỹ năng!";
                        _cam.SetBattleOverview();
                        OnBattleUpdated?.Invoke();
                        yield break; // Chờ input từ UI
                    }
                }
                else
                {
                    var chosenSkill = PickBestSkillForUnit(ActiveUnit);
                    yield return StartCoroutine(ExecuteSkillRoutine(ActiveUnit, chosenSkill));
                }

                speedScale = DoubleSpeed ? 2.0f : 1.0f;
            }
        }

        private IEnumerator ExecuteSkillRoutine(BattleUnit caster, SkillData skill)
        {
            State = BattleState.ExecutingAction;
            float speedScale = DoubleSpeed ? 2.0f : 1.0f;

            caster.SpendOrGainAura(skill);
            caster.PutOnCooldown(skill);

            List<BattleUnit> targets = ResolveTargets(caster, skill);
            bool isOffensive = skill.powerMultiplier > 0f;
            bool isUltimate = skill.kind == SkillKind.Ultimate;

            LastCombatLog = $"{caster.Data.displayName} dùng [{skill.displayName}]!";
            OnBattleUpdated?.Invoke();

            if (isUltimate)
            {
                _cam.FocusUnit(caster.transform.position, true);
                OnFloatingText?.Invoke(new FloatingTextEvent
                {
                    worldPosition = caster.transform.position + Vector3.up * 2.8f,
                    text = $"★ {skill.displayName.ToUpper()} ★",
                    color = skill.effectColor
                });
                yield return new WaitForSeconds(0.32f / speedScale);
            }

            if (isOffensive && targets.Count > 0)
            {
                Vector3 focusTarget = targets.Aggregate(Vector3.zero, (acc, u) => acc + u.transform.position) / targets.Count;
                yield return StartCoroutine(caster.PlayAttackLunge(focusTarget, skill.effectColor, isUltimate, speedScale));
            }
            else
            {
                yield return StartCoroutine(caster.PlayCastPulse(skill.effectColor, speedScale));
            }

            foreach (var target in targets)
            {
                if (!target.IsAlive) continue;

                if (skill.powerMultiplier > 0f)
                {
                    float nenMult = NenTypeChart.GetDamageMultiplier(caster.Data.nenType, target.Data.nenType);
                    bool isCrit = UnityEngine.Random.value < (isUltimate ? 0.30f : 0.16f);
                    float critMult = isCrit ? 1.45f : 1.0f;
                    float variance = UnityEngine.Random.Range(0.92f, 1.08f);

                    float defReduction = skill.isTrueDamage ? 1.0f : (100f / (100f + target.Def * 0.85f));
                    int damage = Mathf.Max(15, Mathf.RoundToInt(caster.EffectiveAtk * skill.powerMultiplier * nenMult * critMult * defReduction * variance));
                    target.TakeDamage(damage);

                    if (isCrit || isUltimate) _cam.TriggerShake(0.18f, isUltimate ? 0.24f : 0.14f);
                    if (target.IsAlive) StartCoroutine(target.PlayHitFlash(speedScale));

                    string badge = nenMult > 1.05f ? " KHẮC!" : (nenMult < 0.95f ? " GIẢM" : "");
                    OnFloatingText?.Invoke(new FloatingTextEvent
                    {
                        worldPosition = target.transform.position + Vector3.up * 2.3f,
                        text = isCrit ? $"CHÍ MẠNG -{damage}{badge}" : $"-{damage}{badge}",
                        color = isCrit ? new Color(1f, 0.84f, 0.18f) : new Color(1f, 0.42f, 0.35f)
                    });

                    if (target.IsAlive && skill.stunChancePercent > 0 && UnityEngine.Random.Range(0, 100) < skill.stunChancePercent)
                    {
                        target.ApplyStun(1);
                        OnFloatingText?.Invoke(new FloatingTextEvent
                        {
                            worldPosition = target.transform.position + Vector3.up * 2.9f,
                            text = "BỊ CHOÁNG!",
                            color = new Color(1f, 0.95f, 0.35f)
                        });
                    }
                }

                if (skill.healMultiplier > 0f && target.IsAlive)
                {
                    int healAmount = Mathf.RoundToInt(caster.EffectiveAtk * skill.healMultiplier);
                    int healed = target.Heal(healAmount);
                    OnFloatingText?.Invoke(new FloatingTextEvent
                    {
                        worldPosition = target.transform.position + Vector3.up * 2.35f,
                        text = $"+{healed} HP",
                        color = new Color(0.32f, 1f, 0.56f)
                    });
                }

                if (skill.shieldRatio > 0f && target.IsAlive)
                {
                    int shieldAmt = Mathf.RoundToInt(target.MaxHp * skill.shieldRatio);
                    target.AddShield(shieldAmt);
                    OnFloatingText?.Invoke(new FloatingTextEvent
                    {
                        worldPosition = target.transform.position + Vector3.up * 2.75f,
                        text = $"+{shieldAmt} KHIÊN",
                        color = new Color(0.45f, 0.85f, 1f)
                    });
                }

                if (skill.atkBuffPercent > 0f && target.IsAlive)
                {
                    target.ApplyAtkBuff(skill.atkBuffPercent, 2);
                    OnFloatingText?.Invoke(new FloatingTextEvent
                    {
                        worldPosition = target.transform.position + Vector3.up * 3.1f,
                        text = $"+{Mathf.RoundToInt(skill.atkBuffPercent * 100)}% ATK",
                        color = new Color(1f, 0.72f, 0.25f)
                    });
                }
            }

            caster.ResetActionValue();
            _cam.SetBattleOverview();
            OnBattleUpdated?.Invoke();
            yield return new WaitForSeconds(0.28f / speedScale);

            if (!CheckBattleEnd())
            {
                StartCoroutine(AdvanceToNextTurn());
            }
        }

        private List<BattleUnit> ResolveTargets(BattleUnit caster, SkillData skill)
        {
            var allies = (caster.IsPlayerTeam ? PlayerUnits : EnemyUnits).Where(u => u.IsAlive).ToList();
            var enemies = (caster.IsPlayerTeam ? EnemyUnits : PlayerUnits).Where(u => u.IsAlive).ToList();

            switch (skill.targetType)
            {
                case TargetType.Self:
                    return new List<BattleUnit> { caster };
                case TargetType.SingleAlly:
                    return new List<BattleUnit> { allies.OrderBy(u => (float)u.CurrentHp / u.MaxHp).First() };
                case TargetType.AllAllies:
                    return allies;
                case TargetType.AllEnemies:
                    return enemies;
                case TargetType.SingleEnemy:
                default:
                    if (caster.IsPlayerTeam && SelectedEnemy != null && SelectedEnemy.IsAlive)
                    {
                        return new List<BattleUnit> { SelectedEnemy };
                    }
                    // AI ưu tiên đánh mục tiêu yếu máu hơn một chút
                    var weakest = enemies.OrderBy(u => (float)u.CurrentHp / u.MaxHp).FirstOrDefault();
                    return weakest != null ? new List<BattleUnit> { weakest } : new List<BattleUnit>();
            }
        }

        private SkillData PickBestSkillForUnit(BattleUnit unit)
        {
            var skills = unit.Data.skills;
            // Ưu tiên Ultimate nếu đủ Aura
            var ult = skills.FirstOrDefault(s => s.kind == SkillKind.Ultimate && unit.CanUseSkill(s));
            if (ult != null) return ult;

            // Ưu tiên NenSkill nếu sẵn sàng
            var nen = skills.FirstOrDefault(s => s.kind == SkillKind.NenSkill && unit.CanUseSkill(s));
            if (nen != null) return nen;

            return skills[0];
        }

        private bool CheckBattleEnd()
        {
            bool anyAlly = PlayerUnits.Any(u => u.IsAlive);
            bool anyEnemy = EnemyUnits.Any(u => u.IsAlive);

            if (!anyEnemy)
            {
                _battleRunning = false;
                State = BattleState.Victory;
                LastCombatLog = "CHIẾN THẮNG!";
                _gm.CompleteStage(_stage);
                OnBattleUpdated?.Invoke();
                OnBattleEnded?.Invoke(true, _stage);
                return true;
            }

            if (!anyAlly)
            {
                _battleRunning = false;
                State = BattleState.Defeat;
                LastCombatLog = "THẤT BẠI!";
                OnBattleUpdated?.Invoke();
                OnBattleEnded?.Invoke(false, _stage);
                return true;
            }

            return false;
        }

        private void UpdateSelectionRings()
        {
            foreach (var u in AllUnits)
            {
                bool show = (u == ActiveUnit && u.IsAlive) || (u == SelectedEnemy && u.IsAlive);
                u.SetSelected(show);
            }
        }

        private static Vector3 GetFormationPosition(int index, int count, bool isPlayer)
        {
            float xBase = isPlayer ? -3.8f : 3.8f;
            float zSpread = 2.55f;
            float zCenter = (count - 1) * 0.5f;
            float z = (index - zCenter) * zSpread;
            float xOffset = (index % 2 == 0) ? 0f : (isPlayer ? -1.35f : 1.35f);
            return new Vector3(xBase + xOffset, 0f, z);
        }
    }
}
