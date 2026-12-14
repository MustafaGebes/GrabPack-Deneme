using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

public class LaunchHand : MonoBehaviour
{
    private float batteryHoldTimer;
    [SerializeField] private float batteryDropHoldTime = 0.25f;
    private bool batteryDroppedFromHold;

    // Birakma itkisi: 0 ise nesne oyuncunun onune duser. 800 eski degerdi,
    // 4 kg'lik pile 200 m/sn veriyordu ve nesne uzağa firliyordu.
    public float dropImpulse = 0f;

    private Coroutine returnRoutine;
    private Coroutine moveRoutine;

    public LayerMask raycastLayers;

    public Rigidbody ownerRigidbody;
    public RigidboyPlayerController ownerController;

    private bool mouseHeld = false;
    public Transform limonpos;
    private bool awaitingSecondInput = false;

    private float pressureHoldTimer = 0f;
    public float pressureStartDelay = 0.5f;
    private bool pressureBuilding = false;

    private float mouseDownTime;
    public CableManager cableManager;

    public string Hand = "Left";
    public Transform handTransform;
    public Transform handOrigin;
    public float maxRange = 10f;
    public float speed = 20f;

    private Transform originalParent;
    private bool isReturning = false;
    public bool returned = true;

    public Animator playeranimations;
    public string GrabableLayer;

    public bool CanReturn = true;
    public bool canDrag = false;
    public float pullSpeed = 5f;

    public CablePhysics CableSim;

    public GameObject hitOBJ;
    public Vector3 selftransform;

    public bool holdingbattery = false;
    public GameObject battery;
    public Transform batterypos;

    // Elde tutulan nesne (pil ya da baska Grab-able nesne).
    // Poppy: basilikce elde tutulur, tekrar basilikce birakilir.
    public GameObject carriedObject;
    public bool holdingCarried { get { return carriedObject != null; } }

    public Animator handgrabbing;
    public Barricade br;

    public AudioSource globalAudio;
    public AudioClip firesfx;
    public AudioClip grabsfx;
    public GameObject dragsounds;
    public GameObject pressurebuild;
    public AudioClip pressureRelease;

    private bool lockReturn = false;
    public RotateArms aimOverride;

    public bool isRocketHand = false;
    public bool isPressureHand = false;
    public bool isMagnetHand = false;
    public GameObject magnetsparks;

    public float pressure = 0;

    public GameObject SMOKE;
    public GameObject gauge;
    public Image guageUI;
    public ParticleSystem impact;
    public GameObject Crosshair;

    private bool virtualPressed;
    private bool virtualHeld;
    private bool virtualReleased;

    private bool inputDown;
    private bool inputHeld;
    private bool inputUp;


    private Rigidbody currentDraggedRB;
    private bool applyDragForce;

    public MobileIcons mobileIcons;

    private float oldmass;
    private bool massModified = false;


    void Start()
    {
        originalParent = handTransform.parent;
        selftransform = transform.localScale;

        originalParent = handTransform.parent;
        selftransform = transform.localScale;


    }

    public bool IsHeld()
    {
        return inputHeld;
    }

    public void UIButtonDown()
    {
        virtualPressed = true;
        virtualHeld = true;
    }

    public void UIButtonUp()
    {
        virtualReleased = true;
        virtualHeld = false;
    }

    void Update()
    {
        if (isReturning) return;

        if (ownerController.canSwitch == false) return;

        inputDown = false;
        inputHeld = false;
        inputUp = false;

        bool isLeft = Hand == "Left";
        bool isRight = Hand == "Right";

        if (mobileIcons.isMobile)
        {
            inputDown = virtualPressed;
            inputHeld = virtualHeld;
            inputUp = virtualReleased;
        }
        else
        {
            inputDown = (isLeft && Input.GetMouseButtonDown(0)) ||
                        (isRight && Input.GetMouseButtonDown(1));

            inputHeld = (isLeft && Input.GetMouseButton(0)) ||
                        (isRight && Input.GetMouseButton(1));

            inputUp = (isLeft && Input.GetMouseButtonUp(0)) ||
                      (isRight && Input.GetMouseButtonUp(1));
        }

        virtualPressed = false;
        virtualReleased = false;

        if (inputDown)
        {
            if (returned)
            {
                if (holdingCarried)
                {
                    batteryHoldTimer = Time.time;
                    batteryDroppedFromHold = false;
                }
                else
                {
                    FireHand();
                    awaitingSecondInput = false;
                    return;
                }
            }

            if (!returned && !awaitingSecondInput)
            {
                awaitingSecondInput = true;
                mouseDownTime = Time.time;
                return;
            }
        }

        if (holdingCarried && returned)
        {
            if (inputHeld && !batteryDroppedFromHold)
            {
                if (Time.time - batteryHoldTimer >= batteryDropHoldTime)
                {
                    batteryDroppedFromHold = true;
                    DropBattery();
                }
            }

            if (inputUp)
            {
                if (!batteryDroppedFromHold)
                {
                    // Poppy: elde tutulan nesne icin tekrar tusa basmak birakmak demek
                    DropBattery();
                }

                batteryDroppedFromHold = false;
            }

            return;
        }


        if (inputUp)
        {
            if (!returned && awaitingSecondInput)
            {
                CanReturn = true;
                if (!isPressureHand || isPressureHand && pressure == 0)
                {
                    if (returnRoutine == null)
                    {
                        returnRoutine = StartCoroutine(ReturnHand());
                    }
                }
                awaitingSecondInput = false;
            }
            else if (!returned && !isPressureHand)
            {
                // Poppy Playtime: tus birakilinca el nesneyi birakip geri doner
                CanReturn = true;

                if (moveRoutine == null && returnRoutine == null)
                {
                    returnRoutine = StartCoroutine(ReturnHand());
                }
            }
        }


        if (isPressureHand && inputUp && canDrag)
        {
            Debug.Log(canDrag);
            ReleasePressure();
        }
        HandleDraggingState();


    }

    void ReleasePressure()
    {
        GameObject grabbedObj = handTransform.parent?.gameObject;
        if (grabbedObj == null) return;

        Rigidbody rb = grabbedObj.GetComponent<Rigidbody>();
        if (rb == null) return;

        if (pressure >= 1f)
        {
            Vector3 launchDir = (grabbedObj.transform.position - handOrigin.position).normalized;
            float launchForce = pressure * 50f;

            rb.isKinematic = false;
            rb.AddForce(launchDir * launchForce, ForceMode.Impulse);
            NoiseEmitter.EmitNoise(transform.position, 1.0f, transform);
            impact.Play();
            globalAudio.PlayOneShot(pressureRelease, 2.0f);
        }
        if (pressure > 9)
        {
            Breakable breakable = grabbedObj.GetComponent<Breakable>();
            if (breakable != null)
            {
                breakable.breakObject();
                NoiseEmitter.EmitNoise(transform.position, 1.0f, transform);

            }

        }

        pressure = 0f;
        pressureHoldTimer = 0f;
        pressureBuilding = false;

        SMOKE.SetActive(false);
        gauge.SetActive(false);
        pressurebuild.SetActive(false);
        Crosshair.SetActive(true);

        CanReturn = true;
        canDrag = false;
        if (returnRoutine == null)
        {
            returnRoutine = StartCoroutine(ReturnHand());
        }
    }

    void HandleDraggingState()
    {
        if (CanReturn || !canDrag || isReturning)
        {
            applyDragForce = false;
            dragsounds.SetActive(false);
            return;
        }

        if (!inputHeld)
        {
            applyDragForce = false;
            dragsounds.SetActive(false);
            return;
        }

        GameObject grabbed = handTransform.parent?.gameObject;
        if (grabbed == null) return;

        Rigidbody rb = grabbed.GetComponent<Rigidbody>();
        if (rb == null) return;

        currentDraggedRB = rb;
        applyDragForce = true;

        if (!isPressureHand)
        {
            dragsounds.SetActive(true);
        }
        else
        {
            pressureHoldTimer += Time.deltaTime;

            if (pressureHoldTimer >= pressureStartDelay)
            {
                SMOKE.SetActive(true);
                gauge.SetActive(true);
                pressurebuild.SetActive(true);
                Crosshair.SetActive(false);

                pressure += Time.deltaTime * 4f;
                pressure = Mathf.Min(pressure, 10f);
                guageUI.fillAmount = pressure / 10f;
            }
        }
    }

    void FixedUpdate()
    {
        if (!applyDragForce || currentDraggedRB == null)
            return;

        // Uyuyan cisim kuvveti uygulamaz; cekme baslarken uyandirilir.
        if (currentDraggedRB.IsSleeping()) currentDraggedRB.WakeUp();

        if (!isPressureHand)
        {
            Vector3 targetPos = handOrigin.position;
            Vector3 direction = targetPos - currentDraggedRB.position;

            magnetHand magnethand;
            bool hasMagnet = gameObject.TryGetComponent(out magnethand);

            if (!isMagnetHand || (hasMagnet && magnethand.postiveforce))
            {
                // Poppy: nesne yatay olarak oyuncunun eline dogru cekilir.
                // Asagi bakan kuvvet nesneyi yere bastirip surtunmeyi artirdigi icin
                // cekme tamamen yatayda tutulur.
                Vector3 flat = new Vector3(direction.x, 0f, direction.z);
                float flatDistance = flat.magnitude;

                // Buyuk nesneler oyuncunun onunde birakilir; oyuncuya degip itilmez.
                // Pay 0.7 m idi ve nesne oyuncuya yakinlikta yakalandiginda cekme
                // kuvveti tamamen sifirlandigi icin nesne hic gelmiyordu.
                float stopDistance = 0.25f;
                Collider grabbed = currentDraggedRB.GetComponent<Collider>();
                if (grabbed != null)
                {
                    Vector3 extents = grabbed.bounds.extents;
                    stopDistance += Mathf.Max(extents.x, extents.z);
                }

                float approach = Mathf.Max(0f, flatDistance - stopDistance);
                float desiredSpeed = Mathf.Min(pullSpeed * 2f, approach * 2.5f);
                Vector3 desiredVelocity = flatDistance > 0.001f ? flat / flatDistance * desiredSpeed : Vector3.zero;

                Vector3 force = (desiredVelocity - currentDraggedRB.linearVelocity) * currentDraggedRB.mass * 25f;
                force.y = 0f;

                currentDraggedRB.AddForce(force, ForceMode.Force);
            }

            if (isMagnetHand && hasMagnet && !magnethand.postiveforce)
            {
                if (!massModified)
                {
                    oldmass = currentDraggedRB.mass;
                    currentDraggedRB.mass = 15.0f;
                    massModified = true;
                }

                Vector3 force = -direction.normalized * (pullSpeed * 600f)
                                - currentDraggedRB.linearVelocity * 8f;

                currentDraggedRB.AddForce(force, ForceMode.Force);
            }

            if (isMagnetHand && hasMagnet && magnethand.postiveforce)
            {
                if (!massModified)
                {
                    oldmass = currentDraggedRB.mass;
                    currentDraggedRB.mass = 15.0f;
                    massModified = true;
                }
            }

        }
    }

    public void EnableDrag()
    {
        canDrag = true;
    }

    // Elde tutulabilen nesne mi? Pil katmani ya da CarryItem isaretli nesneler.
    public static bool IsHandHeldItem(GameObject obj)
    {
        if (obj == null) return false;
        if (obj.GetComponent<CarryItem>() != null) return true;
        return LayerMask.LayerToName(obj.layer) == "Battery";
    }

    public void DropBattery()
    {
        GameObject target = carriedObject != null ? carriedObject : battery;
        if (target == null) return;

        Collider col = target.GetComponent<Collider>();

        holdingbattery = false;
        carriedObject = null;
        battery = null;
        target.transform.parent = null;

        Rigidbody batteryRB = target.GetComponent<Rigidbody>();
        if (batteryRB != null)
        {
            batteryRB.isKinematic = false;
        }

        if (isMagnetHand)
        {
            magnetsparks.SetActive(false);
        }

        if (Hand == "Left")
        {
            if (batteryRB != null) batteryRB.AddForce(-transform.up * dropImpulse, ForceMode.Impulse);
            aimOverride.leftActive = false;
        }
        if (Hand == "Right")
        {
            if (batteryRB != null) batteryRB.AddForce(transform.up * dropImpulse, ForceMode.Impulse);
            aimOverride.rightActive = false;
        }

        //CableSim.isActive = false;
        handgrabbing.SetBool("grabbing", false);

        if (col != null) col.enabled = true;


        return;

    }

    public void FireHand()
    {


        if (Hand == "Right")
        {
            playeranimations.SetTrigger("fireright");

        }
        if (Hand == "Left")
        {
            playeranimations.SetTrigger("fireleft");

        }

        globalAudio.PlayOneShot(firesfx, 0.7f);
        NoiseEmitter.EmitNoise(transform.position, 0.7f, transform);

        CableSim.isActive = true;
        float remaining = cableManager.GetRemainingLength();
        maxRange = remaining;

        if (Hand == "Right")
        {
            aimOverride.rightActive = true;
        }
        if (Hand == "Left")
        {
            aimOverride.leftActive = true;
        }

        if (isMagnetHand)
        {
            magnetsparks.SetActive(true);
        }

        if (holdingbattery)
        {
            //BoxCollider col = battery.GetComponent<BoxCollider>();
            //col.enabled = true;
        }
        CanReturn = true;

        //cableRenderer.enabled = true;


        if (isReturning) return;
        playeranimations.SetTrigger("shoot");
        handTransform.parent = null;
        returned = false;

        Vector3 targetPoint;
        Vector3 finalTargetPosition = Vector3.zero;
        Quaternion finalTargetRotation = handTransform.rotation;

        Camera cam = Camera.main;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));




        if (Physics.Raycast(ray, out RaycastHit hit, maxRange, raycastLayers))
        {
            targetPoint = hit.point;
            finalTargetPosition = targetPoint;
            finalTargetRotation = handTransform.rotation;

            if (Hand == "Right")
            {
                aimOverride.rightHitPoint = targetPoint;
            }
            if (Hand == "Left")
            {
                aimOverride.leftHitPoint = targetPoint;
            }

            if (Hand == "Right")
            {
                Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, -hit.normal);
                Quaternion targetRot = Quaternion.LookRotation(projectedForward, -hit.normal);
                handTransform.rotation = targetRot;
                finalTargetRotation = targetRot;
            }
            if (Hand == "Left")
            {
                Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, hit.normal);
                Quaternion targetRot = Quaternion.LookRotation(projectedForward, hit.normal);
                handTransform.rotation = targetRot;
                finalTargetRotation = targetRot;
            }

            if (!holdingCarried)
            {
                if (hit.collider.gameObject.tag == (GrabableLayer))
                {


                    CanReturn = false;

                    hitOBJ = hit.collider.gameObject;

                    SnapHand snap = hitOBJ.GetComponent<SnapHand>();

                    if (snap != null)
                    {
                        Transform snapTarget = snap.GetSnapTarget(Hand);

                        if (snapTarget != null)
                        {
                            finalTargetPosition = snapTarget.position;
                            finalTargetRotation = snapTarget.rotation;
                        }
                    }
                    else
                    {
                        if (Hand == "Right")
                        {
                            Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, -hit.normal);
                            finalTargetRotation = Quaternion.LookRotation(projectedForward, -hit.normal);
                        }
                        if (Hand == "Left")
                        {
                            Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, hit.normal);
                            finalTargetRotation = Quaternion.LookRotation(projectedForward, hit.normal);
                        }
                    }


                    if (LayerMask.LayerToName(hitOBJ.layer) == "Battery")
                    {
                        holdingbattery = true;
                        handgrabbing.SetBool("grabbing", true);
                    }

                    if (hitOBJ.GetComponent<HandScanner>() != null)
                    {
                        handgrabbing.SetBool("grabbing", false);
                    }

                    // Poppy: el hangi nesneye degip oynarsa parmaklar kapanir.
                    // Once yalnizca Rigidbody'li nesnelerde kapaniyordu.
                    if (!isPressureHand)
                    {
                        handgrabbing.SetBool("grabbing", true);
                    }

                    if (hitOBJ.GetComponent<Rigidbody>() != null)
                    {
                        if (hitOBJ.GetComponent<Barricade>() != null)
                        {
                            br = hitOBJ.GetComponent<Barricade>();
                        }

                        Invoke("EnableDrag", 0.5f);
                        pressure = 0f;
                        pressureHoldTimer = 0f;
                        pressureBuilding = false;
                    }

                    if (LayerMask.LayerToName(hitOBJ.layer) == "Grabanimation" ||
                        LayerMask.LayerToName(hitOBJ.layer) == "Minecart" ||
                        LayerMask.LayerToName(hitOBJ.layer) == "KeyCard")
                    {
                        handgrabbing.SetBool("grabbing", true);
                    }
                }
            }
            
        }
        else
        {
            targetPoint = ray.origin + ray.direction * maxRange;
            finalTargetPosition = targetPoint;
        }
        Vector3 impactPoint = hit.point;

        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
        }

        moveRoutine = StartCoroutine(MoveHand(finalTargetPosition, finalTargetRotation));
    }
    private IEnumerator MoveHand(Vector3 targetPos, Quaternion targetRot)
    {
        Vector3 start = handTransform.position;
        float distance = Vector3.Distance(start, targetPos);
        float duration = distance / speed;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            handTransform.position = Vector3.Lerp(start, targetPos, elapsedTime / duration);
            handTransform.rotation = Quaternion.Slerp(handTransform.rotation, targetRot, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        handTransform.position = targetPos;
        if (hitOBJ != null)
        {
            handTransform.SetParent(hitOBJ.transform, true);
            if (LayerMask.LayerToName(hitOBJ.layer) == "Battery")
            {

                if (hitOBJ.GetComponent<gear>() != null)
                {
                    if (hitOBJ.transform.childCount == 2)
                    {
                        battery = hitOBJ;
                    }
                }
                else
                {
                    if (hitOBJ.transform.childCount == 1)
                    {
                        battery = hitOBJ;
                    }
                }


                //handTransform.parent = hitOBJ.transform;
                //hitOBJ.transform.parent = handTransform;




            }

            if (hitOBJ.GetComponent<Rigidbody>() != null && IsHandHeldItem(hitOBJ))
            {
                // Poppy: pil gibi elle tutulan nesne ele alinir, elde tutulur.
                // Kutu gibi blok nesneler elde tutulmaz; cekilir ve birakildiginda yerde kalir.
                carriedObject = hitOBJ;
            }

            lockReturn = true;
            StartCoroutine(UnlockReturn());        }

        yield return new WaitForSeconds(0.3f);

        if (CanReturn)
        {
            if (returnRoutine == null)
            {
                returnRoutine = StartCoroutine(ReturnHand());
            }
        }

        moveRoutine = null;
    }

    private IEnumerator UnlockReturn()
    {
        yield return new WaitForSeconds(0.1f);
        lockReturn = false;
    }

    public void return1()
    {
        if (lockReturn) return;

        CanReturn = true;
        if (returnRoutine == null)
        {
            returnRoutine = StartCoroutine(ReturnHand());
        }
    }

    private IEnumerator ReturnHand()
    {
        if (isMagnetHand && currentDraggedRB != null && massModified)
        {
            currentDraggedRB.mass = oldmass;
            massModified = false;
        }

        handTransform.parent = null;

        // Poppy: yakalanan nesne elle tutulur, basilikce tutulunca birakilir
        if (carriedObject != null)
        {
            GameObject held = carriedObject;
            bool isBattery = held == battery;

            Transform slot = batterypos;

            if (isBattery)
            {
                limon Limon = held.GetComponent<limon>();
                if (Limon != null) slot = limonpos;
            }

            Rigidbody rb = held.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                // Pil eskiden oldugu gibi aninda ele gecer, digerleri el ile gelir
                if (isBattery && slot != null)
                {
                    held.transform.position = slot.position;
                    held.transform.rotation = slot.rotation;
                }

                held.transform.parent = handTransform;

                Collider col = held.GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        handgrabbing.SetBool("grabbing", true);

        //dragsounds.SetActive(false);
        pressure = 0;
        globalAudio.PlayOneShot(grabsfx, 0.7f);

        br = null;
        Transform batterychild = transform.Find("Battery");
        if (batterychild == null)
        {
            batterychild = transform.Find("Gear");

        }
        if (batterychild == null)
        {
            // Elde pil varsa (yerine yerlestirildi) basili tutunca birakilabilsin
            if (carriedObject != null && carriedObject.transform.parent == handTransform)
            {
                holdingbattery = true;
            }
            else
            {
                holdingbattery = false;
                battery = null;
            }
        }
        else
        {
            holdingbattery = carriedObject != null && carriedObject.transform.parent == handTransform;
        }


        isReturning = true;
        if (!isPressureHand)
        {
            canDrag = false;

        }
        hitOBJ = null;
        Vector3 startPosition = handTransform.position;
        Quaternion startRotation = handTransform.rotation;

        float duration = Vector3.Distance(startPosition, handOrigin.position) / speed;
        float elapsedTime = 0f;

        while (CableSim.GetCablePoints().Count > 1)
        {
            List<Vector3> points = CableSim.GetCablePoints();

            if (points.Count <= 2)
                break;

            Vector3 targetPoint = points[points.Count - 2];

            while (Vector3.Distance(handTransform.position, targetPoint) > 0.05f)
            {
                handTransform.position = Vector3.MoveTowards(
                    handTransform.position,
                    targetPoint,
                    speed * Time.deltaTime
                );

                yield return null;
            }

            CableSim.RemoveLastWrapPoint();
        }

        while (Vector3.Distance(handTransform.position, handOrigin.position) > 1f)
        {
            handTransform.position = Vector3.MoveTowards(
                handTransform.position,
                handOrigin.position,
                speed * Time.deltaTime
            );

            yield return null;
        }

        if (batterychild == null)
        {
            handgrabbing.SetBool("grabbing", false);

        }

        handTransform.position = handOrigin.position;
        handTransform.rotation = handOrigin.rotation;
        handTransform.parent = originalParent;

        // Nesne elin avucuna oturur
        if (carriedObject != null && carriedObject != battery)
        {
            Transform slot = batterypos;
            if (slot != null)
            {
                carriedObject.transform.position = slot.position;
                carriedObject.transform.rotation = slot.rotation;
            }
        }

        isReturning = false;
        returned = true;
        // playeranimations.SetTrigger("return");
        canDrag = false;
        // cableRenderer.enabled = false;
        CableSim.InitializeCable();
        CableSim.isActive = false;
        gameObject.transform.localScale = selftransform;


        if (Hand == "Right")
        {
            aimOverride.rightActive = false;
            playeranimations.SetTrigger("returnright");
        }
        if (Hand == "Left")
        {
            aimOverride.leftActive = false;
            playeranimations.SetTrigger("returnleft");

        }
        if (isMagnetHand)
        {
            magnetsparks.SetActive(false);
        }
        returnRoutine = null;
    }
    void LateUpdate()
    {
        if (CanReturn || !canDrag || isReturning)
        {
            dragsounds.SetActive(false);
        }
    }

    public void ForceImmediateReturn()
    {
        if (isMagnetHand && currentDraggedRB != null && massModified)
        {
            currentDraggedRB.mass = oldmass;
            massModified = false;
        }

        pressure = 0;
        StopAllCoroutines();
        CableSim.isActive = false;
        isReturning = false;
        returned = true;
        canDrag = false;
        hitOBJ = null;
        handgrabbing.SetBool("grabbing", false);
        CanReturn = true;
        handTransform.parent = originalParent;
        handTransform.position = handOrigin.position;
        handTransform.rotation = handOrigin.rotation;
        if (isMagnetHand)
        {
            magnetsparks.SetActive(false);

        }
        //cableRenderer.enabled = false;
        CableSim.InitializeCable();

        if (Hand == "Right")
        {
            aimOverride.rightActive = false;
        }
        if (Hand == "Left")
        {
            aimOverride.leftActive = false;
        }
    }



}


