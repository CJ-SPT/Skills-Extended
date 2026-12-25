using System;
using System.Reflection;
using EFT;
using EFT.HealthSystem;
using UnityEngine;

namespace SkillsExtended.Skills.Shared;

// A respawn can replace the local body and its health controller while keeping
// the profile's SkillManager. Own both subscriptions for the lifetime of the raid.
internal sealed class RaidXp : MonoBehaviour
{
    // These nested effect types have different visibility across 4.1 assemblies.
    private const BindingFlags Effects = BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Type Stimulator = typeof(ActiveHealthController).GetNestedType("Stimulator", Effects);
    private static readonly Type PainKiller = typeof(ActiveHealthController).GetNestedType("PainKiller", Effects);
    private static readonly Type MedEffect = typeof(ActiveHealthController).GetNestedType("MedEffect", Effects);

    private GameWorld _world;
    private SkillManager _skills;
    private ActiveHealthController _health;

    private void Awake()
    {
        _world = GetComponent<GameWorld>();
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
    }

    private void Bind(SkillManager skills, ActiveHealthController health)
    {
        if (_skills != skills)
        {
            if (_skills != null)
                _skills.OnMasteringExperienceChanged -= ApplyRifleXp;
            _skills = skills;
            if (_skills != null)
                _skills.OnMasteringExperienceChanged += ApplyRifleXp;
        }

        if (_health != health)
        {
            if (_health != null)
                _health.EffectStartedEvent -= ApplyMedicalXp;
            _health = health;
            if (_health != null)
                _health.EffectStartedEvent += ApplyMedicalXp;
        }
    }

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
            && (Stimulator?.IsInstanceOfType(effect) == true
                || PainKiller?.IsInstanceOfType(effect) == true))
        {
            if (skills.FieldMedicine?.IsEliteLevel == false)
                player.ExecuteSkill(() => extended.FieldMedicineAction.Complete(config.FieldMedicine.XpPerAction));
        }
        else if (config.FirstAid.Enabled && MedEffect?.IsInstanceOfType(effect) == true
            && skills.FirstAid?.IsEliteLevel == false)
        {
            player.ExecuteSkill(() => extended.FirstAidAction.Complete(config.FirstAid.XpPerAction));
        }
    }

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
