using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Процедурная анимация маньяка по костям модели. Оси подбирать НЕ нужно:
/// направление «вперёд» определяется автоматически по стопам и пальцам ног,
/// руки сами опускаются из T-позы вдоль тела.
///
/// Вешается на корень маньяка (рядом с NavMeshAgent и ManiacAI).
/// Стоит — поза покоя (руки опущены). Идёт/бежит — шаг, руки, наклон корпуса.
/// </summary>
public class ManiacRunAnimator : MonoBehaviour
{
    [Header("Скорость")]
    public NavMeshAgent agent;
    [Tooltip("Скорость, при которой анимация полностью «бегущая»")]
    public float fullRunSpeed = 4.5f;
    [Tooltip("Длина полного цикла (два шага), метры. Меньше — шаги чаще")]
    public float strideLength = 2.4f;
    public float blendSpeed = 8f;

    [Header("Поза покоя (вместо T-позы)")]
    [Tooltip("1 = руки строго вдоль тела, 0.8 = чуть в стороны")]
    [Range(0f, 1f)] public float armsDown = 0.9f;
    [Tooltip("Лёгкий сгиб локтей в покое")]
    public float idleElbowBend = 15f;

    [Header("Ноги")]
    public float thighSwing = 50f;
    public float kneeBend = 80f;
    public float footPush = 25f;
    [Tooltip("Подпрыгивание корпуса на бегу, метры")]
    public float bobHeight = 0.04f;

    [Header("Руки")]
    public float armSwing = 40f;
    public float runElbowBend = 80f;

    [Header("Корпус")]
    public float leanForward = 15f;
    public float spineTwist = 10f;
    public float headCounterLean = 8f;

    [Header("Если ноги/руки качаются задом наперёд")]
    public bool invertSwing = false;

    [Header("Поворот модели (если бегает боком или задом)")]
    [Tooltip("Скрипт сам разворачивает модель лицом по ходу движения")]
    public bool autoAlignModel = true;
    [Tooltip("Ручная доводка, если после авто-выравнивания всё равно не так: попробуй 90, -90, 180")]
    public float modelYawOffset = 0f;

    private class Bone
    {
        public Transform t;
        public Quaternion rest;
        public Vector3 restPos;
    }

    private Bone hips, spine, chest, head;
    private Bone lUp, lLow, lFoot, lToes, rUp, rLow, rFoot, rToes;
    private Bone lArm, lFore, rArm, rFore;

    private Vector3 facingLocal = Vector3.forward; // «вперёд» модели в системе корня
    private ManiacAI ai;
    private float legHeight;
    private sealed class Footstep
    {
        public Vector3 localHome, planted, start, landing;
        public Quaternion localRest, orientation, startRotation, landingRotation;
        public float progress = 1f;
    }

    private readonly Footstep leftStep = new Footstep(), rightStep = new Footstep();
    private bool feetReady, leftWasLast;
    private float previousYaw, turnSpeed;
    private float phase;
    private float blend;

    private void Awake()
    {
        if (agent == null) agent = GetComponentInParent<NavMeshAgent>();

        if (autoAlignModel) CreatePivot();

        hips  = Find("Hips");
        spine = Find("Spine");
        chest = Find("Chest");
        head  = Find("Head");

        lUp  = Find("Left_UpperLeg");  lLow  = Find("Left_LowerLeg");  lFoot = Find("Left_Foot");  lToes = Find("Left_Toes");
        rUp  = Find("Right_UpperLeg"); rLow  = Find("Right_LowerLeg"); rFoot = Find("Right_Foot"); rToes = Find("Right_Toes");
        lArm = Find("Left_UpperArm");  lFore = Find("Left_LowerArm");
        rArm = Find("Right_UpperArm"); rFore = Find("Right_LowerArm");

        ai = GetComponentInParent<ManiacAI>();
        float footY = lFoot != null ? Vector3.Dot(lFoot.t.position - transform.position, transform.up) : 0.08f;
        legHeight = hips != null ? Mathf.Max(0.1f, Vector3.Dot(hips.t.position - transform.position, transform.up) - footY) : 0.9f;
        DetectFacing();
    }

    private Bone Find(string boneName)
    {
        foreach (var tr in GetComponentsInChildren<Transform>(true))
            if (string.Equals(tr.name, boneName, System.StringComparison.OrdinalIgnoreCase))
                return new Bone { t = tr, rest = tr.localRotation, restPos = tr.localPosition };

        Debug.LogWarning($"[ManiacRunAnimator] Кость '{boneName}' не найдена", this);
        return null;
    }

    private Transform pivot;
    private float autoYaw;

    /// <summary>Кладёт всю модель в дочерний объект, который можно разворачивать,
    /// не мешая NavMeshAgent, который вращает корень.</summary>
    private void CreatePivot()
    {
        var go = new GameObject("ModelPivot");
        pivot = go.transform;
        pivot.SetParent(transform, false);

        var kids = new List<Transform>();
        foreach (Transform ch in transform)
            if (ch != pivot) kids.Add(ch);
        foreach (var k in kids) k.SetParent(pivot, true);
    }

    /// <summary>Куда смотрит модель: берём направление от стопы к пальцам ног.</summary>
    private void DetectFacing()
    {
        Vector3 fwd = Vector3.zero;
        if (lFoot != null && lToes != null) fwd += lToes.t.position - lFoot.t.position;
        if (rFoot != null && rToes != null) fwd += rToes.t.position - rFoot.t.position;
        fwd = Vector3.ProjectOnPlane(fwd, transform.up);

        if (fwd.sqrMagnitude < 1e-6f && lUp != null && rUp != null)
            fwd = Vector3.Cross(rUp.t.position - lUp.t.position, transform.up);

        if (fwd.sqrMagnitude < 1e-6f) fwd = transform.forward;
        fwd.Normalize();

        float err = Vector3.SignedAngle(transform.forward, fwd, transform.up);

        if (autoAlignModel && pivot != null)
        {
            // Разворачиваем модель так, чтобы она смотрела туда же, куда идёт агент
            autoYaw = -err;
            facingLocal = Vector3.forward;
            return;
        }

        facingLocal = transform.InverseTransformDirection(fwd);
        if (Mathf.Abs(err) > 5f)
        {
            Debug.LogWarning($"[ManiacRunAnimator] Модель смотрит не туда, куда идёт маньяк (разница {err:0}°). " +
                             $"Добавь {-err:0}° к Rotation Y у дочернего объекта с моделью.", this);
        }
    }

    [Header("Освещение скримера")]
    [SerializeField, Range(0f, 2f), InspectorName("Яркость лица")] private float faceLightLevel = 0.85f;
    private Light catchFaceLight;
    private Camera catchView;
    private System.Action catchFinished;
    private float catchStart;
    private Vector3 cameraAnchor;
    private Vector3 catchForward;
    private float catchScale;

    public void BeginCatch(Camera view, System.Action finished)
    {
        // Frame the catch from the neutral spine pose.
        if (hips != null) hips.t.localPosition = hips.restPos;
        Pose(spine, Quaternion.identity);
        Pose(chest, Quaternion.identity);
        Pose(head, Quaternion.identity);
        catchView = view;
        catchFinished = finished;
        catchStart = Time.unscaledTime;
        catchForward = transform.TransformDirection(facingLocal).normalized;
        cameraAnchor = head != null ? head.t.position : transform.position + transform.up * 1.6f;
        catchScale = Mathf.Clamp(Vector3.Dot(cameraAnchor - transform.position, transform.up), 0.6f, 4f);
        if (catchFaceLight == null)
        {
            var lamp = new GameObject("Скример — боковой свет");
            lamp.transform.SetParent(transform, false);
            catchFaceLight = lamp.AddComponent<Light>();
            catchFaceLight.type = LightType.Spot;
            catchFaceLight.spotAngle = 66f;
            catchFaceLight.innerSpotAngle = 33f;
            catchFaceLight.color = new Color(0.79f, 0.86f, 1f);
            catchFaceLight.shadows = LightShadows.None;
            catchFaceLight.renderMode = LightRenderMode.ForcePixel;
        }
        catchFaceLight.range = catchScale * 0.49f;
        catchFaceLight.intensity = 0f;
        catchFaceLight.enabled = true;
    }

    private const float CatchDuration = 1.5f;

    // Absolute times keep the poses and camera cuts together across frame rates.
    private static float Beat(float time, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    }

    private void UpdateCatchPose()
    {
        float elapsed = Time.unscaledTime - catchStart;
        float strike = Beat(elapsed, 0.10f, 0.21f);
        Vector3 up = transform.up;
        right = Vector3.Cross(up, catchForward).normalized;
        sign = 1f;

        float spinePitch = Mathf.Lerp(-9f, 24f, strike);
        float chestPitch = Mathf.Lerp(0f, 14f, strike);
        Pose(spine, Quaternion.AngleAxis(spinePitch, right));
        Pose(chest, Quaternion.AngleAxis(chestPitch, right));
        // Counter the torso lean so the face looks straight into the lens at impact.
        float headPitch = Mathf.Lerp(18f, 0f, strike) - spinePitch - chestPitch;
        const float shakeStart = 0.21f;
        float shakeWeight = Beat(elapsed, shakeStart, 0.31f) * (1f - Beat(elapsed, 1.22f, 1.42f));
        float shakePhase = (elapsed - shakeStart) * (2f * Mathf.PI * 4.8f);
        float headYaw = 27f * shakeWeight * Mathf.Sin(shakePhase);
        Pose(head, Quaternion.AngleAxis(headYaw, up) * Quaternion.AngleAxis(headPitch, right));

        PoseArm(lArm, lFore, Mathf.Lerp(7f, 78f, strike), 18f);
        PoseArm(rArm, rFore, Mathf.Lerp(12f, 81f, strike), 16f);

        Vector3 face = head != null ? head.t.position : cameraAnchor;
        Vector3 faceCenter = face - up * (0.015f * catchScale);
        float distance = catchScale * Mathf.Lerp(0.90f, 0.235f, strike);
        Vector3 lens = faceCenter + catchForward * distance;
        catchView.transform.SetPositionAndRotation(lens, Quaternion.LookRotation(-catchForward, up));

        // Graze the cheek from just below the hood. Scale both throw and intensity
        // so the apparent exposure is similar on differently sized characters.
        Vector3 cheek = faceCenter + catchForward * (0.055f * catchScale);
        Vector3 lampPosition = cheek + catchScale * (catchForward * 0.20f - right * 0.145f - up * 0.04f);
        catchFaceLight.transform.SetPositionAndRotation(lampPosition, Quaternion.LookRotation(cheek - lampPosition, up));
        float reveal = Mathf.Lerp(0.40f, 1f, Beat(elapsed, 0f, 0.19f));
        catchFaceLight.intensity = 0.059f * catchScale * catchScale * faceLightLevel * reveal;

        if (elapsed < CatchDuration) return;
        catchFaceLight.enabled = false;
        catchView = null;
        var finished = catchFinished;
        catchFinished = null;
        finished?.Invoke();
    }

    private void OnDisable()
    {
        if (catchFaceLight != null) catchFaceLight.enabled = false;
    }

    private void LateUpdate()
    {
        if (pivot != null)
            pivot.localRotation = Quaternion.Euler(0f, autoYaw + modelYawOffset, 0f);

        if (catchView != null)
        {
            UpdateCatchPose();
            return;
        }

        if (!feetReady && lFoot != null && rFoot != null)
        {
            CaptureFoot(leftStep, lFoot);
            CaptureFoot(rightStep, rFoot);
            previousYaw = transform.eulerAngles.y;
            feetReady = true;
        }

        float yaw = transform.eulerAngles.y;
        float yawRate = Mathf.DeltaAngle(previousYaw, yaw) / Mathf.Max(0.001f, Time.deltaTime);
        previousYaw = yaw;
        float damping = 1f - Mathf.Exp(-Time.deltaTime * 10f);
        turnSpeed = Mathf.Lerp(turnSpeed, Mathf.Clamp(yawRate, -180f, 180f), damping);
        float speed = agent != null ? agent.velocity.magnitude : 0f;

        float walkSpeed = ai != null ? ai.walkSpeed : fullRunSpeed;
        float moving = Mathf.Clamp01(speed / Mathf.Max(0.1f, walkSpeed));
        blend = Mathf.MoveTowards(blend, moving, Time.deltaTime * Mathf.Max(1f, blendSpeed));
        float run = ai != null ? ai.ChaseWeight * blend : 0f;
        float stride = Mathf.Max(0.15f, strideLength * Mathf.Lerp(1f, 0.68f, run));
        phase = Mathf.Repeat(phase + speed * Time.deltaTime / stride, 3f);
        float angle = phase * 2f * Mathf.PI;
        float step = Mathf.Lerp(Mathf.Sin(angle), Mathf.Cos(angle), run) * blend;
        float lift = Mathf.Cos(angle);
        float limp = Beat(phase, 1.16f, 1.26f) * (1f - Beat(phase, 1.26f, 1.48f)) * blend * (1f - run);
        float idle = (1f - blend) * (1f - run);
        float time = Time.time;
        float twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 2.7f)), 18f) * Mathf.Sin(time * 28f) * idle;

        Vector3 up = transform.up;
        Vector3 forward = transform.TransformDirection(facingLocal);
        right = Vector3.Cross(up, forward).normalized;
        sign = invertSwing ? -1f : 1f;

        float support = 0f;
        if (feetReady)
        {
            UpdateFootsteps(speed, run);
            // Shift weight towards the planted side, away from the lifted foot.
            support = Mathf.Sin(leftStep.progress * Mathf.PI) - Mathf.Sin(rightStep.progress * Mathf.PI);
            float separation = Vector3.Dot(leftStep.planted - rightStep.planted, forward);
            step = Mathf.Lerp(Mathf.Clamp(separation / (legHeight * 0.68f), -1f, 1f), step, run);
        }
        if (hips != null)
        {
            hips.t.localRotation = hips.rest;
            hips.t.localPosition = hips.restPos;
            float bob = bobHeight * Mathf.Lerp(0.45f * support * support, Mathf.Abs(lift), run) * blend;
            hips.t.position += right * (0.045f * legHeight * support * (1f - run));
            hips.t.rotation = Quaternion.AngleAxis(-step * 4f * (1f - run), up) * hips.t.rotation;
            hips.t.position += up * (bob - legHeight * (0.045f * run + 0.028f * limp + 0.045f * (1f - run) * blend));
        }

        float pitch = Mathf.Lerp(4f + leanForward * 0.35f * blend, 18f, run);
        Pose(spine, Quaternion.AngleAxis(pitch * 0.70f, right) * Quaternion.AngleAxis(6f * limp + 5f * run, forward));
        Pose(chest, Quaternion.AngleAxis(pitch * 0.30f, right) *
                    Quaternion.AngleAxis(step * spineTwist * 0.6f, up));
        float glance = (Mathf.Sin(time * 1.55f) * 11f + Mathf.Sin(time * 3.13f) * 3f) * idle;
        float lookLead = ai != null && Mathf.Abs(ai.SearchLook) > 0.1f
            ? ai.SearchLook : Mathf.Clamp(turnSpeed * 0.14f, -23f, 23f);
        glance += lookLead * idle - step * spineTwist * 0.6f * run;
        Pose(head, Quaternion.AngleAxis(glance, up) * Quaternion.AngleAxis(4f * idle - 9f * run, forward) *
                   Quaternion.AngleAxis(-Mathf.Lerp(headCounterLean * blend, 17f, run), right));


        float elbow = Mathf.Lerp(idleElbowBend, runElbowBend * 0.48f, blend);
        PoseArm(lArm, lFore, -step * armSwing * 0.58f + 6f * twitch + run * (9f - 18f * step), elbow + 8f * twitch + 26f * run);
        PoseArm(rArm, rFore, step * armSwing * 0.58f - 3f * twitch + run * (12f * step - 8f), elbow - 4f * twitch - 15f * run);
        PoseLeg(lUp, lLow, lFoot, step * thighSwing * 0.72f + 9f * limp,
                Mathf.Max(0f, lift) * kneeBend * blend * 0.64f + 18f * limp,
                Mathf.Max(0f, -step) * footPush);
        PoseLeg(rUp, rLow, rFoot, -step * thighSwing * 0.72f,
                Mathf.Max(0f, -lift) * kneeBend * blend * 0.64f, Mathf.Max(0f, step) * footPush);
        if (feetReady && run < 1f)
        {
            PoseWalkingFoot(leftStep, lUp, lLow, lFoot, -1f, forward, 1f - run);
            PoseWalkingFoot(rightStep, rUp, rLow, rFoot, 1f, forward, 1f - run);
        }
        if (feetReady && run > 0f)
        {
            RunFoot(leftStep, lUp, lLow, lFoot, -1f, phase, stride, run, forward);
            RunFoot(rightStep, rUp, rLow, rFoot, 1f, phase + 0.5f, stride, run, forward);
        }
    }

    private void RunFoot(Footstep rest, Bone thigh, Bone shin, Bone foot, float side,
                         float cycle, float stride, float weight, Vector3 forward)
    {
        if (thigh == null || shin == null) return;
        const float stance = 0.43f;
        float t = Mathf.Repeat(cycle, 1f);
        float swing = Mathf.Clamp01((t - stance) / (1f - stance));
        float travel = t < stance ? stance * 0.5f - t : stance * (Mathf.SmoothStep(0f, 1f, swing) - 0.5f);
        float lift = Mathf.Sin(Mathf.PI * swing);
        Vector3 target = transform.TransformPoint(rest.localHome)
                       + forward * (travel * stride)
                       + transform.up * (legHeight * 0.25f * lift * lift);
        SolveLimb(thigh, shin, foot, target, forward + right * (0.10f * side), weight);
        float toePitch = t < stance ? Mathf.Lerp(-9f, 21f, t / stance) : Mathf.Lerp(21f, -9f, swing);
        Quaternion rotation = Quaternion.AngleAxis(toePitch, right) * transform.rotation * rest.localRest;
        foot.t.rotation = Quaternion.Slerp(foot.t.rotation, rotation, weight);
    }
    private void CaptureFoot(Footstep foot, Bone bone)
    {
        foot.localHome = transform.InverseTransformPoint(bone.t.position);
        foot.localRest = Quaternion.Inverse(transform.rotation) * bone.t.rotation;
        foot.orientation = bone.t.rotation;
        foot.planted = bone.t.position;
    }

    private void UpdateFootsteps(float speed, float run)
    {
        Vector3 leftHome = transform.TransformPoint(leftStep.localHome);
        Vector3 rightHome = transform.TransformPoint(rightStep.localHome);
        if (run >= 1f || Vector3.Distance(leftStep.planted, leftHome) > legHeight * 2f)
        {
            leftStep.orientation = transform.rotation * leftStep.localRest;
            rightStep.orientation = transform.rotation * rightStep.localRest;
            leftStep.planted = leftHome;
            rightStep.planted = rightHome;
            leftStep.progress = rightStep.progress = 1f;
            return;
        }

        float duration = Mathf.Clamp(legHeight * 0.43f / Mathf.Max(0.1f, speed), 0.19f, 0.37f);
        if (leftStep.progress >= 1f && rightStep.progress >= 1f)
        {
            Vector3 velocity = agent != null ? agent.velocity : Vector3.zero;
            Quaternion lead = Quaternion.AngleAxis(turnSpeed * duration * 0.7f, transform.up);
            Vector3 ahead = transform.position + velocity * duration * 0.85f;
            Vector3 leftTarget = ahead + lead * (leftHome - transform.position);
            Vector3 rightTarget = ahead + lead * (rightHome - transform.position);
            float dl = Vector3.Distance(leftStep.planted, leftTarget);
            float dr = Vector3.Distance(rightStep.planted, rightTarget);
            float threshold = legHeight * Mathf.Lerp(0.095f, 0.24f, blend);
            if (Mathf.Max(dl, dr) > threshold)
            {
                bool left = Mathf.Abs(dl - dr) < threshold * 0.35f ? !leftWasLast : dl > dr;
                Footstep next = left ? leftStep : rightStep;
                next.startRotation = next.orientation;
                next.landingRotation = lead * transform.rotation * next.localRest;
                next.start = next.planted;
                next.landing = left ? leftTarget : rightTarget;
                next.progress = 0f;
                leftWasLast = left;
            }
        }
        AdvanceFoot(leftStep, duration);
        AdvanceFoot(rightStep, duration);
    }

    private void AdvanceFoot(Footstep foot, float duration)
    {
        if (foot.progress >= 1f) return;
        foot.progress = Mathf.Min(1f, foot.progress + Time.deltaTime / duration);
        float arc = Mathf.Sin(Mathf.PI * foot.progress);
        float height = Mathf.Min(legHeight * 0.12f, Vector3.Distance(foot.start, foot.landing) * 0.23f);
        float eased = Mathf.SmoothStep(0f, 1f, foot.progress);
        foot.orientation = Quaternion.Slerp(foot.startRotation, foot.landingRotation, eased);
        foot.planted = Vector3.Lerp(foot.start, foot.landing, eased)
                     + transform.up * (height * arc * arc);
    }

    private void PoseWalkingFoot(Footstep contact, Bone thigh, Bone shin, Bone foot, float side,
                                 Vector3 forward, float weight)
    {
        if (thigh == null || shin == null) return;
        SolveLimb(thigh, shin, foot, contact.planted, forward + right * (side * 0.10f), weight);
        float roll = Mathf.Sin(2f * Mathf.PI * contact.progress) * 10f * blend;
        Quaternion flat = Quaternion.AngleAxis(roll, right) * contact.orientation;
        foot.t.rotation = Quaternion.Slerp(foot.t.rotation, flat, weight);
    }

    private static void SolveLimb(Bone upper, Bone lower, Bone end, Vector3 target, Vector3 pole, float weight)
    {
        Vector3 origin = upper.t.position;
        Vector3 axis = (target - origin).normalized;
        float a = Vector3.Distance(origin, lower.t.position);
        float b = Vector3.Distance(lower.t.position, end.t.position);
        if (a < 0.001f || b < 0.001f || axis.sqrMagnitude < 0.5f) return;
        float distance = Mathf.Clamp(Vector3.Distance(origin, target), Mathf.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        Vector3 joint = origin + axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Quaternion oldUpper = upper.t.localRotation;
        Quaternion oldLower = lower.t.localRotation;
        upper.t.rotation = Quaternion.FromToRotation(lower.t.position - origin, joint - origin) * upper.t.rotation;
        lower.t.rotation = Quaternion.FromToRotation(end.t.position - lower.t.position,
            origin + axis * distance - lower.t.position) * lower.t.rotation;
        upper.t.localRotation = Quaternion.Slerp(oldUpper, upper.t.localRotation, weight);
        lower.t.localRotation = Quaternion.Slerp(oldLower, lower.t.localRotation, weight);
    }

    private Vector3 right;
    private float sign = 1f;

    /// <summary>Поворот вперёд (в мировых осях) для свисающей конечности.</summary>
    private Quaternion Swing(float forwardDeg) => Quaternion.AngleAxis(-forwardDeg * sign, right);

    /// <summary>Сбрасывает кость в позу покоя и применяет мировой поворот поверх.</summary>
    private static void Pose(Bone bone, Quaternion worldDelta)
    {
        if (bone == null) return;
        bone.t.localRotation = bone.rest;
        bone.t.rotation = worldDelta * bone.t.rotation;
    }

    private void PoseArm(Bone upper, Bone fore, float swingDeg, float elbowDeg)
    {
        if (upper == null) return;
        upper.t.localRotation = upper.rest;

        // Опускаем руку из T-позы: поворачиваем так, чтобы плечо→локоть смотрело вниз
        Quaternion down = Quaternion.identity;
        if (fore != null)
        {
            Vector3 dir = fore.t.position - upper.t.position;
            if (dir.sqrMagnitude > 1e-8f)
                down = Quaternion.Slerp(Quaternion.identity,
                                        Quaternion.FromToRotation(dir, -transform.up), armsDown);
        }
        upper.t.rotation = Swing(swingDeg) * down * upper.t.rotation;

        Pose(fore, Swing(elbowDeg));
    }

    private void PoseLeg(Bone up, Bone low, Bone foot, float thighDeg, float kneeDeg, float footDeg)
    {
        Pose(up,   Swing(thighDeg));
        Pose(low,  Quaternion.AngleAxis( kneeDeg * sign, right)); // голень назад
        Pose(foot, Quaternion.AngleAxis( footDeg * sign, right)); // носок вниз
    }
}
