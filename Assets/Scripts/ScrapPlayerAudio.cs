using System;
using UnityEngine;

/// <summary>Movement-driven foley and sheltered/exposed ambience for the playable robot.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class ScrapPlayerAudio : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float footstepVolume = .32f;
    [SerializeField, Range(0f, 1f)] private float outdoorVolume = .12f;
    [SerializeField, Range(0f, 1f)] private float indoorVolume = .035f;

    private ScrapFirstPersonPlayer player;
    private ScrapRobotModules modules;
    private CharacterController controller;
    private AudioSource steps;
    private AudioSource wind;
    private AudioSource roomDetails;
    private AudioLowPassFilter windFilter;
    private AudioClip[] concrete, grass, wood, metal, metalSteps;
    private AudioClip[] lastBank;
    private int lastClip = -1;
    private Vector3 previousPosition;
    private float distanceSinceStep;
    private float environmentTimer;
    private float detailTimer;
    private bool sheltered;
    public bool IsSheltered => sheltered;
    private bool groundedLastFrame;
    private bool sourcesPaused;
    private float airborneSeconds;
    private readonly RaycastHit[] groundHits = new RaycastHit[24];
    private readonly RaycastHit[] roofHits = new RaycastHit[24];

    private void Awake()
    {
        player = GetComponent<ScrapFirstPersonPlayer>();
        controller = GetComponent<CharacterController>();
        modules = GetComponent<ScrapRobotModules>();
        concrete = Resources.LoadAll<AudioClip>("ScrapAudio/Concrete");
        grass = Resources.LoadAll<AudioClip>("ScrapAudio/Grass");
        wood = Resources.LoadAll<AudioClip>("ScrapAudio/Wood");
        metal = Resources.LoadAll<AudioClip>("ScrapAudio/Metal");
        metalSteps = Resources.LoadAll<AudioClip>("ScrapAudio/MetalSteps");
        steps = CreateSource("Pasos", 0f);
        wind = CreateSource("Viento del entorno", 0f);
        wind.loop = true;
        wind.clip = Resources.Load<AudioClip>("ScrapAudio/Wind");
        wind.volume = 0f;
        windFilter = wind.gameObject.AddComponent<AudioLowPassFilter>();
        roomDetails = CreateSource("Detalle metalico cercano", 1f);
        roomDetails.minDistance = 2f;
        roomDetails.maxDistance = 14f;
        roomDetails.rolloffMode = AudioRolloffMode.Linear;
        detailTimer = UnityEngine.Random.Range(18f, 35f);
    }

    private AudioSource CreateSource(string label, float spatialBlend)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatialBlend;
        source.dopplerLevel = 0f;
        return source;
    }

    private void OnEnable()
    {
        previousPosition = transform.position;
        distanceSinceStep = 0f;
        groundedLastFrame = false;
        airborneSeconds = 0f;
        environmentTimer = 0f;
        sourcesPaused = false;
        if (wind && wind.clip) wind.Play();
    }

    private void LateUpdate()
    {
        Vector3 displacement = transform.position - previousPosition;
        previousPosition = transform.position;
        displacement.y = 0f;
        bool paused = !player || !player.isActiveAndEnabled || Time.timeScale <= 0f || !Application.isFocused;
        if (paused != sourcesPaused)
        {
            sourcesPaused = paused;
            if (paused) { steps.Pause(); wind.Pause(); roomDetails.Pause(); }
            else { steps.UnPause(); wind.UnPause(); roomDetails.UnPause(); }
        }
        if (paused) { distanceSinceStep = 0f; return; }

        environmentTimer -= Time.deltaTime;
        if (environmentTimer <= 0f)
        {
            environmentTimer = .4f;
            sheltered = HasRoof();
        }
        wind.volume = Mathf.MoveTowards(wind.volume, sheltered ? indoorVolume : outdoorVolume, Time.deltaTime * .045f);
        windFilter.cutoffFrequency = Mathf.Lerp(windFilter.cutoffFrequency, sheltered ? 700f : 6500f, 1f - Mathf.Exp(-Time.deltaTime * 2f));

        detailTimer -= Time.deltaTime;
        if (detailTimer <= 0f)
        {
            detailTimer = UnityEngine.Random.Range(22f, 45f);
            if (sheltered && metal.Length > 0)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 5f;
                roomDetails.transform.position = transform.position + new Vector3(offset.x, 1.8f, offset.y);
                roomDetails.pitch = UnityEngine.Random.Range(.55f, .75f);
                roomDetails.PlayOneShot(metal[UnityEngine.Random.Range(0, metal.Length)], .065f);
            }
        }

        bool grounded = controller.enabled && controller.isGrounded;
        bool blocked = modules && modules.BlocksGameplayInput;
        if (!grounded) airborneSeconds += Time.deltaTime;
        if (grounded && !groundedLastFrame && airborneSeconds > .2f && !blocked)
        {
            PlayStep(1.25f);
            ScrapCombatFeedback.Sound("landing",transform.position,true,.16f);
            GetComponent<ScrapAbilityPresentation>()?.Land(airborneSeconds);
        }
        if(!grounded && groundedLastFrame && !blocked && controller.velocity.y>1f && !(GetComponent<ScrapAbilityPresentation>()?.LastJumpBoosted ?? false))
            ScrapCombatFeedback.Sound("jump",transform.position,true,.1f);
        if (grounded) airborneSeconds = 0f;
        groundedLastFrame = grounded;
        // Ignore teleports, standing still, blocked input and movement in the air.
        if (!grounded || blocked || displacement.magnitude < .001f || displacement.magnitude > 2f)
        {
            distanceSinceStep = 0f;
            return;
        }
        distanceSinceStep += displacement.magnitude;
        float stride = player.IsCrouched ? .8f : 1.35f;
        if (distanceSinceStep >= stride)
        {
            distanceSinceStep %= stride;
            PlayStep(player.IsCrouched ? .45f : 1f);
        }
    }

    private bool HasRoof()
    {
        Vector3 origin = controller.bounds.center;
        int count = Physics.RaycastNonAlloc(origin, Vector3.up, roofHits, 14f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hit = roofHits[i].transform;
            if (hit.IsChildOf(transform)) continue;
            // Tree canopies should keep their outdoor ambience.
            string label = hit.name.ToLowerInvariant();
            if (label.Contains("copa") || label.Contains("hoja") || label.Contains("tree") || label.Contains("arbol")) continue;
            return true;
        }
        return false;
    }

    private AudioClip[] SurfaceClips()
    {
        Vector3 origin = new Vector3(controller.bounds.center.x, controller.bounds.min.y + .3f, controller.bounds.center.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 1.1f, ~0, QueryTriggerInteraction.Ignore);
        Collider floor = null;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (hit.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
            floor = hit.collider;
            nearest = hit.distance;
        }
        if (!floor) return concrete;
        if (floor is TerrainCollider) return grass;
        var renderer = floor.GetComponent<Renderer>();
        if (!renderer) renderer = floor.GetComponentInChildren<Renderer>();
        // Unity objects require their overloaded null check before native property access.
        var material = renderer ? renderer.sharedMaterial : null;
        string materialName = material ? material.name : string.Empty;
        string label = (floor.name + " " + materialName).ToLowerInvariant();
        if (label.Contains("metal") || label.Contains("rejilla") || label.Contains("steel") || label.Contains("chapa")) return metalSteps;
        if (label.Contains("wood") || label.Contains("madera") || label.Contains("tablon") || label.Contains("pallet")) return wood;
        if (label.Contains("grass") || label.Contains("hierba") || label.Contains("tierra")) return grass;
        return concrete;
    }

    private void PlayStep(float strength)
    {
        AudioClip[] bank = SurfaceClips();
        if (bank.Length == 0) bank = concrete;
        if (bank.Length == 0) return;
        int index = UnityEngine.Random.Range(0, bank.Length);
        if (bank == lastBank && index == lastClip && bank.Length > 1)
            index = (index + 1) % bank.Length;
        lastBank = bank;
        lastClip = index;
        steps.pitch = UnityEngine.Random.Range(.90f, 1.08f);
        steps.PlayOneShot(bank[index], footstepVolume * strength);
    }

    private void OnDisable()
    {
        if (steps) steps.Stop();
        if (wind) wind.Stop();
        if (roomDetails) roomDetails.Stop();
    }

    private void OnDestroy()
    {
        if (steps) Destroy(steps.gameObject);
        if (wind) Destroy(wind.gameObject);
        if (roomDetails) Destroy(roomDetails.gameObject);
    }
}
