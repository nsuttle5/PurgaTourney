using UnityEditor;
using UnityEngine;

/// <summary>
/// Shows only the WeaponData settings that matter for the chosen weapon type,
/// grouped into collapsible sections. Hidden values are kept, just not shown.
/// MUST live in a folder named "Editor".
/// </summary>
[CustomEditor(typeof(WeaponData))]
public class WeaponDataEditor : Editor
{
    const string StatePrefix = "WeaponDataEditor.";

    static readonly string[] PatternAll =
    {
        "projectilesPerVolley", "arcAngle", "lateralSpacing", "volleyAngleOffset",
        "rotationPerVolley", "angleJitter", "burstCount", "burstDelay", "spawnForwardOffset"
    };
    static readonly string[] PatternMelee =
        { "projectilesPerVolley", "arcAngle", "volleyAngleOffset", "burstCount", "burstDelay", "spawnForwardOffset" };
    static readonly string[] PatternDeployable =
        { "projectilesPerVolley", "arcAngle", "lateralSpacing", "angleJitter", "burstCount", "burstDelay", "spawnForwardOffset" };
    static readonly string[] PatternOrbital =
        { "projectilesPerVolley", "arcAngle", "volleyAngleOffset" };
    static readonly string[] PatternNone = new string[0];

    SerializedProperty P(string name) => serializedObject.FindProperty(name);
    void Field(string name) => EditorGUILayout.PropertyField(P(name), true);

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawIdentity();

        var type = (WeaponType)P("weaponType").enumValueIndex;
        EnforceFixedValues(type);

        bool usesAim = type != WeaponType.Orbital && type != WeaponType.Aura;
        bool usesSpeed = type == WeaponType.Projectile || type == WeaponType.Magic;
        bool usesSpin = type != WeaponType.Aura;
        bool freeMovement = type == WeaponType.Projectile || type == WeaponType.Magic;

        // ---- Timing & aiming ----
        if (Begin("timing", "Timing & Aiming"))
        {
            Field("fireInterval");
            if (usesAim)
            {
                Field("aimMode");
                if (P("aimMode").enumValueIndex == (int)AimMode.NearestEnemy) Field("targetRange");
            }
        }
        End();

        // ---- Pattern ----
        string[] pattern = PatternFor(type);
        if (pattern.Length > 0)
        {
            if (Begin("pattern", "Volley Pattern"))
                foreach (var f in pattern) Field(f);
            End();
        }

        // ---- Emitted object visuals ----
        if (Begin("visual", VisualTitle(type)))
        {
            Field("projectilePrefab");
            Field("muzzleEffectPrefab");
            Field("hitEffectPrefab");
            Field("tintProjectile");
            if (P("tintProjectile").boolValue) Field("colorOverLifetime");
        }
        End();

        // ---- Damage & size ----
        if (Begin("stats", "Damage, Size & Lifetime"))
        {
            Field("damage");
            Field("knockback");
            Field("size");
            Field("sizeOverLifetime");
            Field("lifetime");
            if (usesSpeed)
            {
                Field("speed");
                Field("speedOverLifetime");
            }
            if (usesSpin)
            {
                Field("spinSpeed");
                Field("spinAxis");
            }
        }
        End();

        // ---- Hit behaviour ----
        if (Begin("hit", "Hit Behaviour"))
        {
            Field("pierce");
            Field("rehitInterval");
        }
        End();

        // ---- Movement ----
        if (Begin("movement", "Movement"))
        {
            if (freeMovement)
            {
                Field("movement");
                switch ((MovementType)P("movement").enumValueIndex)
                {
                    case MovementType.Homing: Field("homingTurnRate"); Field("homingRange"); break;
                    case MovementType.Sine: Field("sineAmplitude"); Field("sineFrequency"); break;
                    case MovementType.Boomerang: Field("boomerangTurnPoint"); break;
                    case MovementType.Orbit: Field("orbitRadius"); Field("orbitAngularSpeed"); break;
                }
            }
            else if (type == WeaponType.Orbital)
            {
                Field("orbitRadius");
                Field("orbitAngularSpeed");
            }
            else if (type == WeaponType.Aura)
            {
                EditorGUILayout.HelpBox("Always centred on the player.", MessageType.None);
            }
            else
            {
                EditorGUILayout.HelpBox("Stays where it spawns.", MessageType.None);
            }
        }
        End();

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox("Settings that don't apply to this weapon type are hidden. Their values are kept if you switch types back.", MessageType.None);

        serializedObject.ApplyModifiedProperties();
    }

    void DrawIdentity()
    {
        Field("displayName");
        Field("icon");
        Field("weaponType");
        Field("element");
        Field("weaponModelPrefab");

        var type = (WeaponType)P("weaponType").enumValueIndex;
        EditorGUILayout.HelpBox(TypeDescription(type), MessageType.Info);

        if (GUILayout.Button("Apply Type Preset..."))
        {
            if (EditorUtility.DisplayDialog("Apply type preset?",
                $"This overwrites the pattern, movement, timing and size settings with typical {type} values.\n\nDamage, prefabs, effects, icon and element are kept.",
                "Apply", "Cancel"))
            {
                serializedObject.ApplyModifiedProperties();
                ((WeaponData)target).ApplyTypePreset();
                serializedObject.Update();
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.Space(4);
    }

    /// <summary>Types with fixed behaviour keep their movement locked so it can't be set wrongly.</summary>
    void EnforceFixedValues(WeaponType type)
    {
        var movement = P("movement");
        switch (type)
        {
            case WeaponType.Melee:
            case WeaponType.Deployable:
                SetEnum(movement, (int)MovementType.Stationary);
                break;
            case WeaponType.Orbital:
                SetEnum(movement, (int)MovementType.Orbit);
                break;
            case WeaponType.Aura:
                SetEnum(movement, (int)MovementType.Orbit);
                P("orbitRadius").floatValue = 0f;
                P("orbitAngularSpeed").floatValue = 0f;
                break;
        }
    }

    static void SetEnum(SerializedProperty p, int index)
    {
        if (p.enumValueIndex != index) p.enumValueIndex = index;
    }

    static string[] PatternFor(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Projectile:
            case WeaponType.Magic: return PatternAll;
            case WeaponType.Melee: return PatternMelee;
            case WeaponType.Deployable: return PatternDeployable;
            case WeaponType.Orbital: return PatternOrbital;
            default: return PatternNone;
        }
    }

    static string VisualTitle(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Melee: return "Swing / Hitbox Visual";
            case WeaponType.Magic: return "Spell Visual";
            case WeaponType.Deployable: return "Deployed Object Visual";
            case WeaponType.Orbital: return "Orbiting Object Visual";
            case WeaponType.Aura: return "Aura Visual";
            default: return "Projectile Visual";
        }
    }

    static string TypeDescription(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Melee: return "Melee: a short-lived hitbox that appears in front of the slot and sweeps through enemies.";
            case WeaponType.Magic: return "Magic: spell-like shots that can home in on enemies, wobble or return.";
            case WeaponType.Deployable: return "Deployable: placed in the world and left behind (mines, turrets, damage zones).";
            case WeaponType.Orbital: return "Orbital: objects that circle the player and damage enemies they touch.";
            case WeaponType.Aura: return "Aura: a persistent area centred on the player that damages anything inside it.";
            default: return "Projectile: shots that travel away from the slot.";
        }
    }

    // ---- Collapsible section helpers (open/closed state is remembered per session) ----

    bool Begin(string key, string title)
    {
        bool open = SessionState.GetBool(StatePrefix + key, true);
        open = EditorGUILayout.BeginFoldoutHeaderGroup(open, title);
        SessionState.SetBool(StatePrefix + key, open);
        return open;
    }

    void End() => EditorGUILayout.EndFoldoutHeaderGroup();
}
