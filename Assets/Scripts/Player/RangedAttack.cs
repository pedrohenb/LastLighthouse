using UnityEngine;

public class RangedAttack : PlayerAttack
{
    KeeperAnimationDriver animDriver;

    void Awake()
    {
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<AttackData>();
            data.attackType = AttackType.Ranged;
            data.damage = 5f;
            data.range = 7f;
            data.cooldown = 1.2f;
            data.projectileSpeed = 6f;
            data.arcHeight = 3f;
            data.beamBonusDamage = 3f;
        }
    }

    KeeperAnimationDriver GetAnimDriver()
    {
        if (animDriver != null) return animDriver;
        animDriver = GetComponentInChildren<KeeperAnimationDriver>();
        if (animDriver == null)
        {
            var pc = PlayerController.Instance;
            if (pc != null) animDriver = pc.GetComponentInChildren<KeeperAnimationDriver>();
        }
        return animDriver;
    }

    protected override void Execute(PlayerController pc, EnemyBase target)
    {
        if (target == null || !target.IsAlive) return;

        float dmg = data.damage;
        if (target.IsIlluminated) dmg += data.beamBonusDamage;

        var driver = GetAnimDriver();
        if (driver != null) driver.TriggerRecoil();

        var arrow = CreateArrowVisual();
        arrow.transform.position = pc.transform.position + Vector3.up * 0.8f;

        var proj = arrow.AddComponent<ArrowProjectile>();
        proj.Init(target.transform, data.projectileSpeed, dmg, data.arcHeight);
    }

    GameObject CreateArrowVisual()
    {
        if (data.projectilePrefab != null)
        {
            var go = Instantiate(data.projectilePrefab);
            go.name = "Arrow";
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            return go;
        }

        var arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arrow.name = "Arrow";
        arrow.transform.localScale = new Vector3(0.05f, 0.05f, 0.35f);
        arrow.GetComponent<Collider>().enabled = false;
        var rend = arrow.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        rend.material.color = new Color(0.9f, 0.8f, 0.3f);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return arrow;
    }
}
