using UnityEngine;

/// <summary>
/// Turret upgrades bought with credits. Destroyed asteroids earn credits, and
/// spending them does not lower the score. Levels last for the current run.
/// </summary>
[RequireComponent(typeof(TurretController))]
public class TurretUpgrades : MonoBehaviour
{
    public class Upgrade
    {
        public readonly string Name;
        public readonly float BaseValue;
        public readonly float Step;     // added per level
        readonly int[] costs;           // one entry per level

        public int Level { get; private set; }
        public int MaxLevel => costs.Length;
        public bool Maxed => Level >= MaxLevel;
        public int Cost => Maxed ? 0 : costs[Level];
        public float Value => BaseValue + Step * Level;
        public float NextValue => Maxed ? Value : Value + Step;

        public Upgrade(string name, float baseValue, float step, params int[] costs)
        {
            Name = name;
            BaseValue = baseValue;
            Step = step;
            this.costs = costs;
        }

        public void LevelUp()
        {
            if (!Maxed) Level++;
        }
    }

    public static TurretUpgrades Instance { get; private set; }

    const int CreditsPerAsteroid = 10;

    public Upgrade[] All { get; private set; }

    public int Credits => AsteroidManager.Instance == null ? 0 :
        AsteroidManager.Instance.AsteroidsDestroyed * CreditsPerAsteroid - spent;

    TurretController turret;
    Upgrade fireRate, damage, shotSpeed;
    int spent;
    GUIStyle creditsStyle;

    void Awake()
    {
        Instance = this;
        turret = GetComponent<TurretController>();

        // level 0 is whatever the turret is already set to
        fireRate = new Upgrade("Fire Rate", turret.fireRate, 1f, 50, 100, 175, 275);
        damage = new Upgrade("Damage", turret.projectileDamage, 0.5f, 75, 150, 250, 400);
        shotSpeed = new Upgrade("Shot Speed", turret.projectileSpeed, 10f, 40, 80, 140);
        All = new[] { fireRate, damage, shotSpeed };
    }

    public bool CanBuy(Upgrade upgrade) => !upgrade.Maxed && Credits >= upgrade.Cost;

    public bool TryBuy(Upgrade upgrade)
    {
        if (!CanBuy(upgrade)) return false;

        spent += upgrade.Cost;
        upgrade.LevelUp();

        turret.fireRate = fireRate.Value;
        turret.projectileDamage = damage.Value;
        turret.projectileSpeed = shotSpeed.Value;
        return true;
    }

    void OnGUI()
    {
        if (PauseMenu.IsPaused) return;

        if (creditsStyle == null)
        {
            creditsStyle = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            creditsStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        }

        // sits under the score line
        GUI.Label(new Rect(16f, 46f, 360f, 36f), $"Credits: {Credits}", creditsStyle);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
