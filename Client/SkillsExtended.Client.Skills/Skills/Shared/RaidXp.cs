using System;
using EFT;
using EFT.HealthSystem;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace SkillsExtended.Skills.Shared;

// A respawn can replace the local body and its health controller while keeping
// the profile's SkillManager. Own both subscriptions for the lifetime of the raid.
internal sealed class RaidXp(IntPtr pointer) : MonoBehaviour(pointer)
{
    private GameWorld _world;
    private SkillManager _skills;
    private ActiveHealthController _health;
    private Il2CppSystem.Action<Mastering> _onMastering;
    private Il2CppSystem.Action<IHealthEffect> _onEffect;

    private void Awake()
    {
        _world = GetComponent<GameWorld>();
        // The same native delegates must be removed on rebinding and teardown.
        _onMastering = (Action<Mastering>)ApplyRifleXp;
        _onEffect = (Action<IHealthEffect>)ApplyMedicalXp;
        Update();
    }

    private void Update()
    {
        var player = _world ? _world.MainPlayer : null;
        Bind(player ? player.Profile?.Skills : null, player ? player.ActiveHealthController : null);
    }

    private void OnDestroy()
    {
        _world = null;
        Bind(null, null);
        _onMastering = null;
        _onEffect = null;
    }

    [HideFromIl2Cpp]
    private void Bind(SkillManager skills, ActiveHealthController health)
    {
        if (_skills != skills)
        {
            if (_skills != null)
                _skills.remove_OnMasteringExperienceChanged(_onMastering);
            _skills = skills;
            if (_skills != null)
                _skills.add_OnMasteringExperienceChanged(_onMastering);
        }

        if (_health != health)
        {
            if (_health != null)
                _health.remove_EffectStartedEvent(_onEffect);
            _health = health;
            if (_health != null)
                _health.add_EffectStartedEvent(_onEffect);
        }
    }

    [HideFromIl2Cpp]
    private void ApplyMedicalXp(IHealthEffect effect)
    {
        var player = _world ? _world.MainPlayer : null;
        if (!player || player.ActiveHealthController != _health || effect == null)
            return;

        var skills = player.Profile?.Skills;
        var extended = skills?.SkillsExtendedManager;
        if (extended == null)
            return;

        var config = SkillsExtendedPlugin.SkillData;
        if (config.FieldMedicine.Enabled
            && (effect.TryCast<ActiveHealthController.Stimulator>() != null
                || effect.TryCast<ActiveHealthController.PainKiller>() != null))
        {
            if (skills.FieldMedicine?.IsEliteLevel == false)
                player.ExecuteSkill(() => extended.FieldMedicineAction.Complete(config.FieldMedicine.XpPerAction));
        }
        else if (config.FirstAid.Enabled && effect.TryCast<ActiveHealthController.MedEffect>() != null
            && skills.FirstAid?.IsEliteLevel == false)
        {
            player.ExecuteSkill(() => extended.FirstAidAction.Complete(config.FirstAid.XpPerAction));
        }
    }

    [HideFromIl2Cpp]
    private void ApplyRifleXp(Mastering mastering)
    {
        // The old body may already be gone, even before the next Update.
        var player = _world ? _world.MainPlayer : null;
        if (!player || _skills == null || player.Profile?.Skills != _skills)
            return;

        var hands = player.HandsController;
        if (!hands || hands.GetItem() is not { } item)
            return;

        var extended = _skills.SkillsExtendedManager;
        if (extended == null)
            return;

        var nato = SkillsExtendedPlugin.SkillData.NatoWeapons;
        var eastern = SkillsExtendedPlugin.SkillData.EasternWeapons;
        var canGainNato = nato.Enabled && _skills.UsecArsystems?.IsEliteLevel == false;
        var canGainEastern = eastern.Enabled && _skills.BearAksystems?.IsEliteLevel == false;
        var template = item.TemplateId;
        if (canGainNato && nato.Weapons.Contains(template))
        {
            if (nato.SkillShareEnabled && canGainEastern)
                player.ExecuteSkill(() => extended.BearRifleAction.Complete(nato.XpPerAction * nato.SkillShareXpRatio));
            player.ExecuteSkill(() => extended.UsecRifleAction.Complete(nato.XpPerAction));
        }
        if (canGainEastern && eastern.Weapons.Contains(template))
        {
            if (eastern.SkillShareEnabled && canGainNato)
                player.ExecuteSkill(() => extended.UsecRifleAction.Complete(eastern.XpPerAction * eastern.SkillShareXpRatio));
            player.ExecuteSkill(() => extended.BearRifleAction.Complete(eastern.XpPerAction));
        }
    }
}
