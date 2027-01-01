using UnityEngine;
using UnityEngine.SceneManagement;

// Una imagen sin lógica ni colisiones puede sobrevivir a la retirada del enemigo.
internal sealed class EnemyDeathVisual
{
    internal readonly BaseCharacter Owner;
    private readonly SpriteRenderer source, body;
    private readonly BattleSpriteSampler hurt, dead;
    private readonly EnemyDeathMode mode;
    private readonly float hit, hold, fade;
    private readonly Color color;
    private readonly Sprite fallback;
    private float elapsed;
    private bool done;
    internal bool FinishAfterVictory => mode != EnemyDeathMode.UntilVictory && Pending;
    internal bool Pending => !done && body && (mode == EnemyDeathMode.Fade || elapsed < hit + hold);

    internal EnemyDeathVisual(BaseCharacter owner, SpriteRenderer renderer, BattleVisualProfile profile)
    {
        Owner = owner;
        source = renderer;
        mode = profile ? profile.enemyDeathMode : EnemyDeathMode.Fade;
        var animator = owner.GetComponent<CharacterAnimator>();
        Vector2 facing = animator ? animator.FacingDirection : Vector2.down;
        var hitClip = profile ? profile.hurt?.ForDirection(facing) : null;
        hit = hitClip ? Mathf.Max(0, profile.deathHitDuration) : 0;
        hold = profile ? Mathf.Max(0, profile.deathHoldDuration) : .12f;
        fade = Mathf.Max(0, profile ? profile.deathFadeDuration : owner.characterData.visualFallbacks.fadeSeconds);
        hurt = new BattleSpriteSampler(hitClip);
        dead = new BattleSpriteSampler(profile ? profile.defeat?.ForDirection(facing) : null);
        var go = new GameObject("Defeat " + owner.name, typeof(SpriteRenderer));
        SceneManager.MoveGameObjectToScene(go, owner.gameObject.scene);
        go.layer = source.gameObject.layer;
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        body = go.GetComponent<SpriteRenderer>();
        body.sharedMaterial = source.sharedMaterial;
        body.sortingLayerID = source.sortingLayerID;
        body.sortingOrder = source.sortingOrder;
        body.flipX = source.flipX;
        body.flipY = source.flipY;
        color = source.color;
        fallback = source.sprite;
        BattleSpriteVisibility.Hide(source);
        Tick(0);
    }

    internal void Tick(float delta)
    {
        if (done || !body) return;
        elapsed += delta;
        if (elapsed < hit)
            body.sprite = hurt.Sample(elapsed / hit, fallback);
        else
            body.sprite = dead.Sample(Mathf.Clamp01((elapsed - hit) / Mathf.Max(.01f, hold)), fallback);
        float t = elapsed - hit - hold;
        var tint = color;
        if (mode == EnemyDeathMode.Fade && t >= 0)
            tint.a *= fade > 0 ? 1 - Mathf.Clamp01(t / fade) : 0;
        body.color = tint;
        if (t >= (mode == EnemyDeathMode.Fade ? fade : 0)) done = true;
    }

    internal void Release(bool victory)
    {
        BattleSpriteVisibility.Release(source);
        hurt.Dispose();
        dead.Dispose();
        if (body && !(victory && mode == EnemyDeathMode.UntilSceneUnload))
            Object.Destroy(body.gameObject);
    }
}
