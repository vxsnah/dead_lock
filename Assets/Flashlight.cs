using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Light))]
public class Flashlight : MonoBehaviour
{
    [Header("Звук переключателя")]
    [SerializeField, InspectorName("Включение")] private AudioClip switchOn;
    [SerializeField, InspectorName("Выключение")] private AudioClip switchOff;
    [SerializeField, Range(0f, 1f), InspectorName("Громкость")] private float clickVolume = 0.65f;

    private Light beam;
    private FlashlightModel model;
    private PlayerMovement player;
    private AudioSource speaker;
    private Vector3 mount;
    private CharacterController controller;
    private Vector3 previousPosition;
    private float gaitPhase, sway, sprintBlend;
    private Quaternion raisedRotation;
    private bool equipped;
    private float progress;


    private bool CanUse => player == null || player.isActiveAndEnabled;

    private void Awake()
    {
        beam = GetComponent<Light>();
        mount = transform.localPosition;
        player = GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            controller = player.GetComponent<CharacterController>();
            previousPosition = player.transform.position;
        }
        raisedRotation = transform.localRotation;
        equipped = beam.enabled;
        progress = equipped ? 1f : 0f;
        var prop = new GameObject("Held flashlight and right hand");
        prop.layer = gameObject.layer;
        prop.transform.SetParent(transform, false);
        prop.transform.localPosition = Vector3.back * FlashlightModel.LensZ;
        model = prop.AddComponent<FlashlightModel>();
        model.Build();
        model.SetLit(equipped);
        ApplyPose();
        if (switchOn == null) switchOn = Resources.Load<AudioClip>("PlayerFlashlight/SwitchOn");
        if (switchOff == null) switchOff = Resources.Load<AudioClip>("PlayerFlashlight/SwitchOff");
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;
    }

    private void Update()
    {
        if (!CanUse)
        {
            model.gameObject.SetActive(false);
            beam.enabled = false;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            equipped = !equipped;
            model.SetLit(equipped);
            AudioClip click = equipped ? switchOn : switchOff;
            if (click != null) speaker.PlayOneShot(click, clickVolume);
        }

        float duration = equipped ? 0.38f : 0.32f;
        progress = Mathf.MoveTowards(progress, equipped ? 1f : 0f, Time.deltaTime / duration);
        if (player == null) ApplyPose();
    }

    private void LateUpdate()
    {
        if (player == null || !CanUse) return;
        Vector3 position = player.transform.position;
        float delta = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up).magnitude;
        previousPosition = position;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float speed = controller != null && controller.isGrounded && delta < 1f ? delta / dt : 0f;
        float smoothing = 1f - Mathf.Exp(-10f * dt);
        sway = Mathf.Lerp(sway, Mathf.Clamp01(speed / Mathf.Max(.1f, player.speed)), smoothing);
        sprintBlend = Mathf.Lerp(sprintBlend, Mathf.InverseLerp(player.speed, player.sprintSpeed, speed), smoothing);
        float frequency = Mathf.Lerp(player.walkBobFrequency, player.sprintBobFrequency, sprintBlend);
        gaitPhase = Mathf.Repeat(gaitPhase + dt * Mathf.PI * 2f * frequency * sway, 2f * Mathf.PI);
        ApplyPose();
    }

    private void ApplyPose()
    {
        float lowered = 1f - Mathf.SmoothStep(0f, 1f, progress);
        Quaternion rotation = raisedRotation * Quaternion.Euler(-2f + 48f * lowered, -5f + 6f * lowered, -8f * lowered);
        Vector3 grip = mount + raisedRotation * new Vector3(.173f + .035f * lowered, -.115f - .37f * lowered, .355f - .07f * lowered);
        float weight = sway * (1f - lowered);
        float side = Mathf.Sin(gaitPhase - .35f) * weight;
        float rise = Mathf.Sin(2f*gaitPhase - .6f) * weight;
        grip += raisedRotation * new Vector3(side * Mathf.Lerp(.003f,.008f,sprintBlend),
            rise * Mathf.Lerp(.002f,.006f,sprintBlend), -sprintBlend * weight * .008f);
        rotation *= Quaternion.Euler(rise * (.45f + .5f*sprintBlend), side*.5f, side*(.8f+sprintBlend));
        transform.localRotation = rotation;
        transform.localPosition = grip + rotation * (Vector3.forward * FlashlightModel.LensZ);
        beam.enabled = equipped && CanUse;
        model.gameObject.SetActive(progress > 0f && CanUse);
    }
}