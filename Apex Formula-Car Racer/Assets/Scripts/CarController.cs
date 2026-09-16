using System;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    private Rigidbody rb;

    [Header("UI")]
    public TMP_Text speedUI;

    public WheelCollider frontLeftC, frontRightC, backLeftC, backRightC;
    public Transform frontLeftT, frontRightT, backLeftT, backRightT;

    [Header("Control Mode")]
    public bool isAIControlled = false;

    [Header("Car Settings")]
    public float carMass = 1500f;
    public Vector3 centerOfMassOffset = new(0, -0.5f, 0);
    public float motorForce = 5000f;
    public float brakeForce = 10000f;
    public float nitroForce = 2000f; // Nitro usually needs high force
    public float antiRoll = 5000f; // Prevents flipping
    public float downforce = 500f; // Pushes car into the ground at high speeds
    public float driftAssistForce = 5f; // Artificially rotates the car during a drift
    public float engineBrakingForce = 800f; // Engine resistance when coasting (gentle deceleration)

    [Header("Curves")]
    public AnimationCurve steerCurve;
    public AnimationCurve torqueCurve;

    public Vector2 moveInput;
    public bool isBraking;
    public bool isNitro;
    private float currentSpeed;

    [Header("Layer-Based Speed")]
    public float roadMaxSpeed = 300f; // Max speed on road
    public float offRoadMaxSpeed = 150f; // Max speed on offroad
    private string currentLayerName = "Unknown";
    private int roadLayer;
    private int offRoadLayer;

    private InputAction moveAction;
    private InputAction brakeAction;
    private InputAction nitroAction;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
    void Start()
    {
        rb.mass = carMass;
        rb.centerOfMass = centerOfMassOffset;

        moveAction = InputSystem.actions.FindAction("Move");
        brakeAction = InputSystem.actions.FindAction("Brake");
        nitroAction = InputSystem.actions.FindAction("Nitro");

        // Initialize layer detection
        roadLayer = LayerMask.NameToLayer("Road");
        offRoadLayer = LayerMask.NameToLayer("OffRoad");
    }
    private void OnEnable() => InputSystem.actions.FindActionMap("Drive").Enable();
    private void OnDisable() => InputSystem.actions.FindActionMap("Drive").Disable();
    private void Update()
    {
        if (!isAIControlled)
        {
            GetInput();
        }

        UpdateUI();
    }
    private void FixedUpdate()
    {
        HandleMotor();
        HandleSteering();
        ApplyNitro();
        ApplyEngineBraking();
        ApplyAntiRollBar(frontLeftC, frontRightC);
        ApplyAntiRollBar(backLeftC, backRightC);
        AdjustDriftFriction();
        ApplyDownforce();
        DetectSurfaceLayer();
    }
    private void GetInput()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        isBraking = brakeAction.IsPressed();
        isNitro = nitroAction.IsPressed();
    }
    public void SetInput(float steering, float acceleration, bool brake, bool nitro)
    {
        //Allow AI to drive (Call this from your AI Script)
        if (!isAIControlled) return; // Safety check

        moveInput = new Vector2(steering, acceleration);
        isBraking = brake;
        isNitro = nitro;
    }
    private void HandleMotor()
    {
        // Get current max speed based on surface layer
        float currentMaxSpeed = (currentLayerName == "Road") ? roadMaxSpeed : offRoadMaxSpeed;

        // Torque based on speed curve
        float torque = torqueCurve.Evaluate(currentSpeed) * motorForce;
        float motor = moveInput.y * torque;

        // Apply drive to rear wheels (RWD)
        backLeftC.motorTorque = isBraking ? 0 : motor;
        backRightC.motorTorque = isBraking ? 0 : motor;

        // Apply braking
        float brake = isBraking ? brakeForce : 0;
        ApplyBrakes(brake);
    }
    private void ApplyBrakes(float force)
    {
        frontLeftC.brakeTorque = force * 0.5f; // Front brakes less for drifting
        frontRightC.brakeTorque = force * 0.5f;
        backLeftC.brakeTorque = force;
        backRightC.brakeTorque = force;
    }
    private void HandleSteering()
    {
        // Steer angle decreases as speed increases
        float maxSteer = steerCurve.Evaluate(currentSpeed);
        float steering = moveInput.x * maxSteer;

        frontLeftC.steerAngle = steering;
        frontRightC.steerAngle = steering;
    }
    private void ApplyNitro()
    {
        if (isNitro)
        {
            // Use Force instead of Impulse for smooth acceleration
            rb.AddForce(transform.forward * nitroForce, ForceMode.Force);
        }
    }
    private void ApplyEngineBraking()
    {
        if (moveInput.y == 0 && !isBraking && rb.linearVelocity.magnitude > 0.1f)
        {
            // Apply brake torque to all wheels based on current speed
            float engineBrakeTorque = Mathf.Clamp(rb.linearVelocity.magnitude * engineBrakingForce, 0, brakeForce * 0.3f);
            
            backLeftC.brakeTorque = engineBrakeTorque;
            backRightC.brakeTorque = engineBrakeTorque;
            frontLeftC.brakeTorque = engineBrakeTorque * 0.5f;
            frontRightC.brakeTorque = engineBrakeTorque * 0.5f;
        }
    }
    private void ApplyAntiRollBar(WheelCollider leftW, WheelCollider rightW)
    {
        WheelHit hit;
        float travelL = 1.0f;
        float travelR = 1.0f;

        if (leftW.GetGroundHit(out hit))
            travelL = (-leftW.transform.InverseTransformPoint(hit.point).y - leftW.radius) / leftW.suspensionDistance;

        if (rightW.GetGroundHit(out hit))
            travelR = (-rightW.transform.InverseTransformPoint(hit.point).y - rightW.radius) / rightW.suspensionDistance;

        float antiRollForce = (travelL - travelR) * antiRoll;

        if (leftW.isGrounded) rb.AddForceAtPosition(leftW.transform.up * -antiRollForce, leftW.transform.position);
        if (rightW.isGrounded) rb.AddForceAtPosition(rightW.transform.up * antiRollForce, rightW.transform.position);
    }
    private void AdjustDriftFriction()
    {
        WheelFrictionCurve rearFriction = backLeftC.sidewaysFriction;
        WheelFrictionCurve frontFriction = frontLeftC.sidewaysFriction;

        // If braking and turning hard enough to drift
        if (isBraking && Mathf.Abs(moveInput.x) > 0.1f)
        {
            rearFriction.stiffness = 0.5f; // Let the back slide
            frontFriction.stiffness = 2.0f; // Make the front GRIP harder to pull through the turn

            // Arcade Drift Assist: Artificially rotate the car's Rigidbody in the direction of the turn
            float steerDirection = Mathf.Sign(moveInput.x);
            Debug.Log(steerDirection); 
            //rb.AddTorque(Vector3.up * driftAssistForce * steerDirection, ForceMode.VelocityChange);
        }
        else
        {
            rearFriction.stiffness = 1.5f; // Normal rear grip
            frontFriction.stiffness = 1.5f; // Normal front grip
        }

        // Apply friction to all wheels
        backLeftC.sidewaysFriction = rearFriction;
        backRightC.sidewaysFriction = rearFriction;
        frontLeftC.sidewaysFriction = frontFriction;
        frontRightC.sidewaysFriction = frontFriction;
    }
    private void ApplyDownforce()
    {
        // The faster you go, the harder the car is pushed into the track
        rb.AddForce(-transform.up * downforce * rb.linearVelocity.magnitude);
    }
    private void UpdateUI()
    {
        float Speed = rb.linearVelocity.magnitude * 3.6f;
        
        if (Mathf.Abs(Speed - currentSpeed) > 1f)
        {
            currentSpeed = Speed;
            if (speedUI != null)
            {
                speedUI.text = $"Speed : {math.round(currentSpeed)} Km/h";
            }
        }
    }
    private void LateUpdate() => UpdateWheels();
    private void UpdateWheels()
    {
        UpdateWheelPos(frontLeftC, frontLeftT);
        UpdateWheelPos(frontRightC, frontRightT);
        UpdateWheelPos(backLeftC, backLeftT);
        UpdateWheelPos(backRightC, backRightT);
    }
    void UpdateWheelPos(WheelCollider collider, Transform t)
    {
        collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        t.SetPositionAndRotation(pos, rot);
    }

    private void DetectSurfaceLayer()
    {
        // Use rear wheel colliders to detect ground surface layer
        WheelHit wheelHit;
        string detectedLayer = "Unknown";

        // Check rear left wheel first
        if (backLeftC.GetGroundHit(out wheelHit))
        {
            GameObject groundObject = wheelHit.collider.gameObject;
            detectedLayer = LayerMask.LayerToName(groundObject.layer);
            
            // Update current layer only if it's Road or OffRoad
            if (detectedLayer == "Road" || detectedLayer == "OffRoad")
            {
                currentLayerName = detectedLayer;
                Debug.Log($"[Car Surface] Rear Left Wheel - Layer: {detectedLayer} | Max Speed: {((currentLayerName == "Road") ? roadMaxSpeed : offRoadMaxSpeed)} km/h");
                return;
            }
        }

        // Check rear right wheel if left didn't detect valid layer
        if (backRightC.GetGroundHit(out wheelHit))
        {
            GameObject groundObject = wheelHit.collider.gameObject;
            detectedLayer = LayerMask.LayerToName(groundObject.layer);
            
            // Update current layer only if it's Road or OffRoad
            if (detectedLayer == "Road" || detectedLayer == "OffRoad")
            {
                currentLayerName = detectedLayer;
                Debug.Log($"[Car Surface] Rear Right Wheel - Layer: {detectedLayer} | Max Speed: {((currentLayerName == "Road") ? roadMaxSpeed : offRoadMaxSpeed)} km/h");
                return;
            }
        }

        // Debug output if no valid layer detected
        if (detectedLayer != "Road" && detectedLayer != "OffRoad")
        {
            Debug.Log($"[Car Surface] No Road/OffRoad surface detected under rear wheels");
        }
    }

    
}