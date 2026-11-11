using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 9.5 camera visual shake. Restore the camera's rest position in
    /// early Update BEFORE player input, physics rays or shooting; apply tiny
    /// translation only DURING URP camera rendering, then restores immediately.
    /// This does not modify the actual aim/recoil, damage or hitboxes.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class HellCombatCameraShake : MonoBehaviour
    {
        private Camera view;
        private HellWeaponController weapon;
        private HellPlayerHealth health;
        private Vector3 rest;
        private float remaining, duration, strength;
        private bool displaced;

        public void Initialize(HellPlayerMotor motor, HellWeaponController firearm,
                               HellPlayerHealth hp)
        {
            Unbind();
            view = motor != null ? motor.View : null;
            rest = view != null ? view.transform.localPosition : Vector3.zero;
            weapon = firearm;
            health = hp;
            if (weapon != null) weapon.ShotFired += OnShot;
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
            ResetForRun();
        }

        private void OnShot(HellShotResult shot)
        {
            // HTML shake: revolver is restrained, shotgun is visibly stronger.
            Kick(shot.Weapon == HellWeaponKind.Shotgun ? .040f : .012f,
                 shot.Weapon == HellWeaponKind.Shotgun ? .17f : .085f);
        }

        private void OnDamaged(float damage, bool guarded)
        {
            Kick(guarded ? .006f : .027f, guarded ? .075f : .14f);
        }

        private void OnDied() { ResetForRun(); }

        private void Kick(float amount, float seconds)
        {
            if (view == null) return;
            strength = Mathf.Max(strength, amount);
            remaining = duration = Mathf.Max(remaining, seconds);
        }

        public void ResetForRun()
        {
            Restore();
            if (view!=null)
            {
                rest=new Vector3(0,HellRuntimeProportions.Profile.EyeHeight,0);
                view.transform.localPosition=rest;
            }
            remaining = duration = strength = 0f;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginCameraRendering;
            RenderPipelineManager.endCameraRendering += EndCameraRendering;
        }

        private void Update()
        {
            Restore();
            if (remaining > 0f)
            {
                remaining = Mathf.Max(0f, remaining - Time.deltaTime);
                if (remaining <= 0f) strength = 0f;
            }
        }

        private void BeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (view == null || camera != view || remaining <= 0f) return;
            float fade = duration > 0f ? remaining / duration : 0f;
            float t = Time.time;
            float jitterX = Mathf.Sin(t * 123.73f) * .72f +
                            Mathf.Sin(t * 231.17f) * .28f;
            float jitterY = Mathf.Cos(t * 157.49f) * .66f +
                            Mathf.Sin(t * 202.63f) * .34f;
            // Camera shake is camera-local position only. No transform
            // rotation: the FPS bullet trajectory stays exactly unchanged.
            view.transform.localPosition = rest +
                new Vector3(jitterX, jitterY, 0f) * strength * fade;
            displaced = true;
        }

        private void EndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == view) Restore();
        }

        private void Restore()
        {
            if (view != null && displaced)
                view.transform.localPosition = rest;
            displaced = false;
        }

        private void Unbind()
        {
            if (weapon != null) weapon.ShotFired -= OnShot;
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= EndCameraRendering;
            ResetForRun();
        }

        private void OnDestroy()
        {
            Restore();
            Unbind();
        }
    }
}
