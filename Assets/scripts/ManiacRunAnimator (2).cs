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

    private void LateUpdate()
    {
        if (pivot != null)
            pivot.localRotation = Quaternion.Euler(0f, autoYaw + modelYawOffset, 0f);

        float speed = agent != null ? agent.velocity.magnitude : 0f;
        blend = Mathf.Lerp(blend, Mathf.Clamp01(speed / Mathf.Max(0.01f, fullRunSpeed)), Time.deltaTime * blendSpeed);
        float b = blend;

        phase += speed / strideLength * Mathf.PI * 2f * Time.deltaTime;
        if (phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;

        float s = Mathf.Sin(phase);
        float c = Mathf.Cos(phase);

        Vector3 up = transform.up;
        Vector3 fwd = transform.TransformDirection(facingLocal);
        right = Vector3.Cross(up, fwd);
        sign = invertSwing ? -1f : 1f;

        // ── Корпус (сверху вниз по иерархии) ──
        if (hips != null)
        {
            hips.t.localRotation = hips.rest;
            hips.t.localPosition = hips.restPos;
            hips.t.position += up * (Mathf.Abs(c) * bobHeight * b);
        }
        Pose(spine, Quaternion.AngleAxis(leanForward * 0.6f * b * sign, right) *
                    Quaternion.AngleAxis(s * spineTwist * b, up));
        Pose(chest, Quaternion.AngleAxis(leanForward * 0.4f * b * sign, right) *
                    Quaternion.AngleAxis(s * spineTwist * b, up));
        Pose(head,  Quaternion.AngleAxis(-headCounterLean * b * sign, right));

        // ── Руки: в противофазе к ногам ──
        float elbow = Mathf.Lerp(idleElbowBend, runElbowBend, b);
        float lArmSwing = -s * armSwing * b;
        float rArmSwing =  s * armSwing * b;
        PoseArm(lArm, lFore, lArmSwing, elbow + Mathf.Max(0f, -s) * 15f * b);
        PoseArm(rArm, rFore, rArmSwing, elbow + Mathf.Max(0f,  s) * 15f * b);

        // ── Ноги: колено сгибается, когда нога идёт вперёд ──
        PoseLeg(lUp, lLow, lFoot,  s * thighSwing * b, Mathf.Max(0f,  c) * kneeBend * b, Mathf.Max(0f, -s) * footPush * b);
        PoseLeg(rUp, rLow, rFoot, -s * thighSwing * b, Mathf.Max(0f, -c) * kneeBend * b, Mathf.Max(0f,  s) * footPush * b);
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
