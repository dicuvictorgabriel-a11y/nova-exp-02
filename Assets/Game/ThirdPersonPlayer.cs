using System.Collections.Generic;
using Nova;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>
    /// Third-person player: camera-relative movement with a CharacterController, sprint, jump with coyote time and
    /// buffering, a Jab-Cross punch combo with real hit windows, and animation through <see cref="HumanoidAnimator"/>.
    /// Xbox controller first (left stick move, A jump, left stick click or LB sprint, X punch), then keyboard
    /// (WASD, Space, Shift, F / left mouse).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonPlayer : MonoBehaviour, INovaState
    {
        [NovaTunable("movement", 0f, 10f, 0.1f, Label = "Walk speed")] public float walkSpeed = 2.2f;
        [NovaTunable("movement", 0f, 14f, 0.1f, Label = "Run speed")] public float runSpeed = 4.6f;
        [NovaTunable("movement", 0f, 20f, 0.1f, Label = "Sprint speed")] public float sprintSpeed = 7.2f;
        [NovaTunable("movement", 1f, 80f, 0.5f, Label = "Acceleration")] public float acceleration = 24f;
        [NovaTunable("movement", 1f, 80f, 0.5f, Label = "Deceleration")] public float deceleration = 30f;
        [NovaTunable("movement", 90f, 1440f, 10f, Label = "Turn speed fast (deg/s)")] public float turnSpeed = 720f;
        [NovaTunable("movement", 90f, 1440f, 10f, Label = "Turn speed slow (deg/s)")] public float turnSpeedSlow = 960f;
        [NovaTunable("movement", 0f, 20f, 0.5f, Label = "Turn lean max")] public float leanMax = 11f;
        [NovaTunable("movement", 1f, 20f, 0.5f, Label = "Lean response")] public float leanResponse = 9f;
        [NovaTunable("movement", 0f, 0.5f, 0.01f, Label = "Lean hold")] public float leanHold = 0.3f;
        [NovaTunable("jump", 0f, 4f, 0.05f, Label = "Jump height")] public float jumpHeight = 1.25f;
        [NovaTunable("jump", -60f, -5f, 0.5f, Label = "Gravity")] public float gravity = -22f;
        [NovaTunable("jump", 0f, 0.4f, 0.01f, Label = "Coyote time")] public float coyoteTime = 0.12f;
        [NovaTunable("jump", 0f, 0.4f, 0.01f, Label = "Jump buffer")] public float jumpBuffer = 0.12f;
        [NovaTunable("jump", 0.1f, 1f, 0.05f, Label = "Jump cut")] public float jumpCut = 0.45f;
        [NovaTunable("landing", 0f, 0.4f, 0.01f, Label = "Landing dip")] public float landingDip = 0.16f;
        [NovaTunable("landing", 1f, 30f, 0.5f, Label = "Dip recover")] public float landingRecovery = 14f;
        [NovaTunable("landing", 0f, 1f, 0.01f, Label = "Minimum air time for landing")] public float landingMinAirTime = 0.15f;
        [NovaTunable("roll", 0.1f, 2f, 0.05f, Label = "Roll seconds")] public float rollSeconds = 0.48f;
        [NovaTunable("roll", 1f, 14f, 0.5f, Label = "Roll speed")] public float rollSpeed = 7f;
        [NovaTunable("roll", 0f, 2f, 0.05f, Label = "Roll cooldown")] public float rollCooldown = 0.35f;
        [NovaTunable("combat", 0.03f, 0.4f, 0.01f, Label = "Jab startup")] public float jabStartup = 0.10f;
        [NovaTunable("combat", 0.03f, 0.4f, 0.01f, Label = "Jab active")] public float jabActive = 0.09f;
        [NovaTunable("combat", 0.05f, 0.6f, 0.01f, Label = "Jab recovery")] public float jabRecovery = 0.20f;
        [NovaTunable("combat", 0.03f, 0.4f, 0.01f, Label = "Cross startup")] public float crossStartup = 0.13f;
        [NovaTunable("combat", 0.03f, 0.4f, 0.01f, Label = "Cross active")] public float crossActive = 0.10f;
        [NovaTunable("combat", 0.05f, 0.7f, 0.01f, Label = "Cross recovery")] public float crossRecovery = 0.30f;
        [NovaTunable("combat", 0.1f, 1f, 0.02f, Label = "Combo window")] public float comboWindow = 0.45f;
        [NovaTunable("combat", 0f, 0.3f, 0.005f, Label = "Hit-stop")] public float hitStopSeconds = 0.075f;
        [NovaTunable("combat", 0.5f, 3f, 0.05f, Label = "Hit radius")] public float hitRadius = 0.58f;
        [NovaTunable("combat", 0.2f, 2f, 0.05f, Label = "Hit reach")] public float hitReach = 0.85f;
        [NovaTunable("feedback", 0f, 2f, 0.05f, Label = "Camera impulse")] public float impulseStrength = 0.42f;
        [NovaTunable("feedback", 0f, 1f, 0.05f, Label = "Rumble low")] public float rumbleLow = 0.32f;
        [NovaTunable("feedback", 0f, 1f, 0.05f, Label = "Rumble high")] public float rumbleHigh = 0.58f;
        [NovaTunable("feedback", 0.02f, 0.4f, 0.01f, Label = "Rumble seconds")] public float rumbleSeconds = 0.13f;

        public Transform cameraTransform;
        public PlayerCamera CameraRig;
        public HumanoidAnimator Anim { get; set; }
        public bool Grounded { get; private set; }
        public float Speed { get; private set; }
        public int Jumps { get; private set; }
        public int Punches { get; private set; }
        public int HitsLanded { get; private set; }
        public int Impulses { get; private set; }
        public float LastInputToHitMs { get; private set; }
        public float LastHitStopMs { get; private set; }
        public string AttackPhase { get; private set; } = "Idle";
        public string CurrentAttack { get; private set; } = "";
        public bool Attacking => Time.time < attackEnd;
        public bool Sprinting => sprint && Speed > runSpeed * 0.8f;
        public bool Rolling => Time.time < rollEnd;
        public int Rolls { get; private set; }
        public float TurnLean => currentLean;
        public float TurnRate => Mathf.Lerp(turnSpeedSlow, turnSpeed, Mathf.InverseLerp(0f, runSpeed, Speed));
        public float LandingDip => currentDip;
        public float LastLandingSpeed { get; private set; }
        public bool InputBlocked { get; set; }

        CharacterController body;
        CinemachineImpulseSource impulse;
        Vector3 velocity;
        Vector2 move;
        bool driven, sprint, jumpQueued, punchQueued, comboQueued, rollQueued;
        bool jumpHeld, jumpCutArmed, apiJumpHeld;
        float lastGrounded = -10f, lastJumpPress = -10f;
        float airTime;
        float attackStart, attackEnd, lastAttackEnd = -10f, attackRequestedAt;
        float rumbleUntil;
        float rollEnd, rollCooldownEnd, rollStart;
        Vector3 rollDirection;
        float currentLean, currentDip, leanTarget, leanHoldUntil, dipHoldUntil;
        float stepAccumulator;
        Vector3 animRestPosition;
        Quaternion animRestRotation = Quaternion.identity;
        bool animRestCaptured, wasGrounded;
        int comboIndex;
        bool lastWasJab;
        readonly HashSet<int> hitTargets = new HashSet<int>();
        Vector3 spawn, afterMove, lastLookDir;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            spawn = afterMove = transform.position;
            impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulse.ImpulseDefinition.ImpulseDuration = 0.16f;
            impulse.ImpulseDefinition.ImpulseChannel = 1;
        }

        void Update()
        {
            if ((transform.position - afterMove).sqrMagnitude > 1e-6f) { Physics.SyncTransforms(); velocity = Vector3.zero; }
            if (!driven && !InputBlocked) ReadInput();
            if (jumpQueued) { lastJumpPress = Time.time; jumpQueued = false; jumpHeld = true; }
            if (punchQueued) { punchQueued = false; PunchPressed(); }

            Transform cam = cameraTransform != null ? cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 wish = fwd * move.y + right * move.x;
            float amount = Mathf.Clamp01(wish.magnitude);
            if (rollQueued) { rollQueued = false; TryRoll(wish); }

            float target = amount < 0.05f ? 0f : (sprint ? sprintSpeed : Mathf.Lerp(walkSpeed, runSpeed, Mathf.InverseLerp(0.5f, 1f, amount)));
            if (Attacking) target *= 0.35f;

            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 desired = amount > 0.05f ? wish.normalized * target : Vector3.zero;
            if (Rolling)
            {
                float rollT = Mathf.Clamp01((Time.time - rollStart) / Mathf.Max(0.05f, rollSeconds));
                desired = rollDirection * (rollSpeed * Mathf.Lerp(1f, 0.35f, rollT));
                flat = Vector3.MoveTowards(flat, desired, acceleration * 1.6f * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(rollDirection, Vector3.up), turnSpeedSlow * Time.deltaTime);
                currentLean = Mathf.MoveTowards(currentLean, 0f, 60f * Time.deltaTime);
            }
            else
            {
                float rate = amount > 0.05f ? acceleration : deceleration;
                flat = Vector3.MoveTowards(flat, desired, rate * Time.deltaTime);
                if (amount > 0.05f)
                {
                    Vector3 lookDir = wish.normalized;
                    float signed = Vector3.SignedAngle(transform.forward, lookDir, Vector3.up);
                    bool newDirection = lastLookDir == Vector3.zero || Vector3.Angle(lastLookDir, lookDir) > 1f;
                    if (newDirection)
                    {
                        lastLookDir = lookDir;
                        if (Mathf.Abs(signed) > 0.5f)
                        {
                            float speedFactor = Mathf.Max(0.25f, Mathf.InverseLerp(0f, runSpeed, Speed));
                            float leanAngle = Mathf.Clamp(signed / 45f, -1f, 1f);
                            leanTarget = Mathf.Clamp(-leanAngle * leanMax * speedFactor, -leanMax, leanMax);
                            leanHoldUntil = Time.time + leanHold;
                        }
                        else
                        {
                            leanTarget = 0f;
                            leanHoldUntil = 0f;
                        }
                    }
                    if (Time.time >= leanHoldUntil && !newDirection) leanTarget = 0f;
                    float turn = Mathf.Lerp(turnSpeedSlow, turnSpeed, Mathf.InverseLerp(0f, runSpeed, Speed));
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(lookDir, Vector3.up), turn * Time.deltaTime);
                    currentLean = Mathf.Lerp(currentLean, leanTarget, 1f - Mathf.Exp(-leanResponse * Time.deltaTime));
                }
                else
                {
                    leanTarget = 0f;
                    currentLean = Mathf.Lerp(currentLean, 0f, 1f - Mathf.Exp(-leanResponse * Time.deltaTime));
                }
            }

            Grounded = body.isGrounded;
            float air;
            if (Grounded)
            {
                air = airTime;
                airTime = 0f;
            }
            else air = airTime += Time.deltaTime;
            if (Grounded) lastGrounded = Time.time;
            if (Grounded && !wasGrounded)
            {
                LastLandingSpeed = Mathf.Max(0f, -velocity.y);
                if (LastLandingSpeed > 0.5f || air > 0.05f)
                    GameAudio.Land(transform.position, LastLandingSpeed);
                if (LastLandingSpeed > 1.5f)
                {
                    float airFactor = Mathf.Clamp01(air / Mathf.Max(0.01f, landingMinAirTime));
                    currentDip = landingDip * Mathf.Clamp01(LastLandingSpeed / 8f) * Mathf.Max(0.35f, airFactor);
                    dipHoldUntil = Time.time + 0.12f;
                }
                if (LastLandingSpeed > 2f) NovaMetrics.Count("player.land");
            }
            if (Grounded && velocity.y < 0f) velocity.y = -2f;
            if (Time.time - lastJumpPress <= jumpBuffer && Time.time - lastGrounded <= coyoteTime)
            {
                velocity.y = Mathf.Sqrt(2f * jumpHeight * -gravity);
                lastJumpPress = lastGrounded = -10f;
                jumpCutArmed = true;
                Jumps++;
                NovaMetrics.Count("player.jump");
                GameAudio.Jump(transform.position);
                if (Anim != null) Anim.Play(0.05f, true, "Jump_Start", "Jump");
            }
            if (jumpCutArmed && !jumpHeld && velocity.y > 0f)
            {
                velocity.y *= jumpCut;
                jumpCutArmed = false;
            }
            if (Grounded && velocity.y <= 0f) jumpCutArmed = false;
            velocity.y += gravity * Time.deltaTime;
            velocity.x = flat.x;
            velocity.z = flat.z;
            body.Move(velocity * Time.deltaTime);
            afterMove = transform.position;
            Speed = new Vector3(body.velocity.x, 0f, body.velocity.z).magnitude;
            UpdateFootsteps(Time.deltaTime);

            UpdateCombat();
            if (CameraRig != null) CameraRig.SetSprinting(Sprinting);
            if (rumbleUntil > 0f && Time.unscaledTime >= rumbleUntil) StopRumble();

            Animate(air);
            if (Time.time >= dipHoldUntil)
                currentDip = Mathf.Lerp(currentDip, 0f, 1f - Mathf.Exp(-landingRecovery * Time.deltaTime));
            wasGrounded = Grounded;
            if (transform.position.y < -20f) Respawn();
        }

        void TryRoll(Vector3 wish)
        {
            if (!Grounded || Attacking || Rolling || Time.time < rollCooldownEnd) return;
            rollDirection = wish.sqrMagnitude > 0.01f ? wish.normalized : transform.forward;
            rollStart = Time.time;
            rollEnd = rollStart + rollSeconds;
            rollCooldownEnd = rollEnd + rollCooldown;
            stepAccumulator = 0f;
            Rolls++;
            NovaMetrics.Count("player.roll");
            if (Anim != null) Anim.Play(0.06f, true, "Roll", "Roll_RM");
            GameAudio.Whoosh(transform.position, 0.75f);
        }

        void UpdateFootsteps(float dt)
        {
            if (!Grounded || Rolling || Speed < 0.25f)
            {
                stepAccumulator = Mathf.Min(stepAccumulator, 0.4f);
                return;
            }
            float stride = Mathf.Lerp(0.9f, 1.7f, Mathf.InverseLerp(walkSpeed, sprintSpeed, Speed));
            stepAccumulator += Speed * dt;
            if (stepAccumulator >= stride)
            {
                stepAccumulator -= stride;
                GameAudio.Footstep(transform.position, Speed);
                NovaMetrics.Count("audio.footstep");
            }
        }

        void PunchPressed()
        {
            if (Attacking)
            {
                if (AttackPhase != "Startup")
                {
                    if (!comboQueued) attackRequestedAt = Time.time;
                    comboQueued = true;
                }
                return;
            }
            attackRequestedAt = Time.time;
            int next = Time.time - lastAttackEnd <= comboWindow && lastWasJab ? 1 : 0;
            StartAttack(next);
        }

        void StartAttack(int index)
        {
            comboIndex = index;
            attackStart = Time.time;
            float startup = index == 0 ? jabStartup : crossStartup;
            float active = index == 0 ? jabActive : crossActive;
            float recovery = index == 0 ? jabRecovery : crossRecovery;
            attackEnd = attackStart + startup + active + recovery;
            CurrentAttack = index == 0 ? "Jab" : "Cross";
            AttackPhase = "Startup";
            hitTargets.Clear();
            comboQueued = false;
            Punches++;
            NovaMetrics.Count("player.punch");
            GameAudio.Whoosh(transform.position, index == 0 ? 0.55f : 0.85f);
            if (Anim != null) Anim.Play(0.05f, true, index == 0 ? "Punch_Jab" : "Punch_Cross", "Punch");
        }

        void UpdateCombat()
        {
            if (!Attacking)
            {
                bool justEnded = AttackPhase != "Idle";
                if (justEnded)
                {
                    AttackPhase = "Idle";
                    lastAttackEnd = Time.time;
                    lastWasJab = comboIndex == 0;
                }
                if (justEnded && comboQueued && comboIndex == 0) StartAttack(1);
                else comboQueued = false;
                return;
            }
            float startup = comboIndex == 0 ? jabStartup : crossStartup;
            float active = comboIndex == 0 ? jabActive : crossActive;
            float t = Time.time - attackStart;
            if (t < startup) AttackPhase = "Startup";
            else if (t < startup + active)
            {
                AttackPhase = "Active";
                DoHit();
            }
            else AttackPhase = "Recovery";

            if (t >= startup + active + (comboIndex == 0 ? jabRecovery : crossRecovery))
            {
                lastAttackEnd = Time.time;
                lastWasJab = comboIndex == 0;
                AttackPhase = "Idle";
                if (comboQueued && comboIndex == 0) StartAttack(1);
                else comboQueued = false;
            }
        }

        void DoHit()
        {
            Vector3 center = transform.position + Vector3.up * 1.15f + transform.forward * hitReach;
            var cols = Physics.OverlapSphere(center, hitRadius, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                var dummy = cols[i].GetComponentInParent<Dummy>();
                if (dummy == null) continue;
                int id = dummy.GetInstanceID();
                if (hitTargets.Contains(id)) continue;
                hitTargets.Add(id);
                float damage = comboIndex == 0 ? 12f : 21f;
                float force = comboIndex == 0 ? 240f : 430f;
                if (dummy.TakeHit(center, transform.forward, damage, force, comboIndex == 1))
                {
                    HitsLanded++;
                    NovaMetrics.Count("combat.hit");
                    float heavy = comboIndex == 1 ? 1f : 0.65f;
                    LastInputToHitMs = (Time.time - attackRequestedAt) * 1000f;
                    LastHitStopMs = hitStopSeconds * heavy * 1000f;
                    NovaMetrics.Sample("combat.input_to_hit_ms", LastInputToHitMs);
                    NovaMetrics.Sample("combat.hitstop_ms", LastHitStopMs);
                    if (Playground.Active != null) Playground.Active.HitStop(hitStopSeconds * heavy);
                    if (impulse != null) { impulse.GenerateImpulseWithForce(impulseStrength * heavy); Impulses++; }
                    Rumble(rumbleLow * heavy, rumbleHigh * heavy, rumbleSeconds * heavy);
                    GameAudio.Hit(center, comboIndex == 1);
                }
            }
        }

        void Rumble(float low, float high, float seconds)
        {
            var pad = Gamepad.current;
            if (pad == null) return;
            pad.SetMotorSpeeds(low, high);
            rumbleUntil = Time.unscaledTime + seconds;
        }

        public void StopRumble()
        {
            rumbleUntil = 0f;
            var pad = Gamepad.current;
            if (pad != null) pad.SetMotorSpeeds(0f, 0f);
        }

        void Animate(float air)
        {
            if (Anim == null) return;
            if (!animRestCaptured)
            {
                animRestPosition = Anim.transform.localPosition;
                animRestRotation = Anim.transform.localRotation;
                animRestCaptured = true;
            }

            if (Rolling) { wasGrounded = Grounded; ApplyPose(); return; }
            if (Attacking) { wasGrounded = Grounded; ApplyPose(); return; }
            if (air > landingMinAirTime)
            {
                if (velocity.y > 0f) Anim.Play(0.08f, true, "Jump_Start", "Jump");
                else if (Anim.Current != "Jump_Land" || Anim.Finished) Anim.Play(0.12f, true, "Jump_Land", "Land");
            }
            else if (!wasGrounded && LastLandingSpeed > 3f)
            {
                Anim.Play(0.05f, true, "Jump_Land", "Land");
            }
            else if (Anim.Current.EndsWith("Jump_Land") && !Anim.Finished && Speed < 0.5f) { }
            else Anim.SetLocomotion(Speed, walkSpeed, runSpeed, sprintSpeed, 0.2f);

            wasGrounded = Grounded;
            ApplyPose();
        }

        void ApplyPose()
        {
            if (Anim == null || Anim.transform == transform) return;
            Anim.transform.localPosition = animRestPosition + Vector3.down * currentDip;
            Anim.transform.localRotation = animRestRotation * Quaternion.Euler(0f, 0f, currentLean);
        }

        void ReadInput()
        {
            var v = Vector2.zero;
            bool run = false, held = false;
            var pad = Gamepad.current;
            if (pad != null)
            {
                v = pad.leftStick.ReadValue();
                run |= pad.leftStickButton.isPressed || pad.leftShoulder.isPressed;
                jumpQueued |= pad.buttonSouth.wasPressedThisFrame;
                held |= pad.buttonSouth.isPressed;
                punchQueued |= pad.buttonWest.wasPressedThisFrame;
                rollQueued |= pad.buttonEast.wasPressedThisFrame;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                run |= kb.leftShiftKey.isPressed;
                jumpQueued |= kb.spaceKey.wasPressedThisFrame;
                held |= kb.spaceKey.isPressed;
                punchQueued |= kb.fKey.wasPressedThisFrame;
                rollQueued |= kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null) punchQueued |= mouse.leftButton.wasPressedThisFrame;
            jumpHeld = held || apiJumpHeld;
            move = Vector2.ClampMagnitude(v, 1f);
            sprint = run;
        }

        /// <summary>Drives the player from code (tests, demos) instead of the controller.</summary>
        public void Drive(Vector2 input, bool sprinting = false)
        {
            driven = true;
            move = Vector2.ClampMagnitude(input, 1f);
            sprint = sprinting;
        }

        /// <summary>Gives control back to the controller / keyboard.</summary>
        public void Release()
        {
            driven = false;
            lastLookDir = Vector3.zero;
            move = Vector2.zero;
            sprint = false;
            jumpHeld = apiJumpHeld = false;
            rollQueued = false;
        }

        public void Jump() { jumpQueued = true; jumpHeld = apiJumpHeld = true; }
        public void ReleaseJump() { jumpHeld = apiJumpHeld = false; }
        public void Punch() { punchQueued = true; }
        public void Roll() { rollQueued = true; }

        public void Respawn()
        {
            body.enabled = false;
            transform.position = spawn;
            body.enabled = true;
            afterMove = transform.position;
            lastLookDir = Vector3.zero;
            velocity = Vector3.zero;
            airTime = 0f;
            wasGrounded = false;
            LastLandingSpeed = 0f;
            jumpQueued = false;
            AttackPhase = "Idle";
            attackEnd = 0f;
            lastAttackEnd = -10f;
            lastWasJab = false;
            comboQueued = false;
            rollQueued = false;
            jumpCutArmed = false;
            jumpHeld = apiJumpHeld = false;
            rollEnd = rollCooldownEnd = 0f;
            currentLean = currentDip = leanTarget = 0f;
            leanHoldUntil = dipHoldUntil = 0f;
            stepAccumulator = 0f;
            Jumps = 0;
            Punches = 0;
            Rolls = 0;
            HitsLanded = 0;
            Impulses = 0;
            LastInputToHitMs = 0f;
            LastHitStopMs = 0f;
            StopRumble();
            if (Anim != null) Anim.SetLocomotion(0f, walkSpeed, runSpeed, sprintSpeed, 0.05f);
        }

        public void ResetTuning()
        {
            walkSpeed = 2.2f;
            runSpeed = 4.6f;
            sprintSpeed = 7.2f;
            acceleration = 24f;
            deceleration = 30f;
            turnSpeed = 720f;
            turnSpeedSlow = 960f;
            leanMax = 11f;
            leanResponse = 9f;
            leanHold = 0.3f;
            jumpHeight = 1.25f;
            gravity = -22f;
            coyoteTime = 0.12f;
            jumpBuffer = 0.12f;
            jumpCut = 0.45f;
            landingDip = 0.16f;
            landingRecovery = 14f;
            landingMinAirTime = 0.15f;
            rollSeconds = 0.48f;
            rollSpeed = 7f;
            rollCooldown = 0.35f;
            jabStartup = 0.10f;
            jabActive = 0.09f;
            jabRecovery = 0.20f;
            crossStartup = 0.13f;
            crossActive = 0.10f;
            crossRecovery = 0.30f;
            comboWindow = 0.45f;
            hitStopSeconds = 0.075f;
            hitRadius = 0.58f;
            hitReach = 0.85f;
            impulseStrength = 0.42f;
            rumbleLow = 0.32f;
            rumbleHigh = 0.58f;
            rumbleSeconds = 0.13f;
        }

        public void NovaState(NovaJson json)
        {
            json.Num("speed", Speed);
            json.Bool("grounded", Grounded);
            json.Int("jumps", Jumps);
            json.Int("hits", HitsLanded);
            json.Int("rolls", Rolls);
            json.Bool("rolling", Rolling);
            json.Num("lean", TurnLean);
            json.Num("landing_dip", LandingDip);
            json.Text("attack", AttackPhase);
            json.Text("animation", Anim != null ? Anim.Current : "");
        }
    }
}
