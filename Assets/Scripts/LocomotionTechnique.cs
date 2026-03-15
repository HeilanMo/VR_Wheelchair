using System.Numerics;
using System.Timers;
using UnityEngine;
using UnityEngine.XR;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class LocomotionTechnique : MonoBehaviour
{
    // Please implement your locomotion technique in this script. 
    public InputDevice leftController;
    public InputDevice rightController;
    [Range(0, 10)] public float translationGain = 0.5f;
    public GameObject hmd;
    [SerializeField] private float leftTriggerValue;    
    [SerializeField] private float rightTriggerValue;
    [SerializeField] private Vector3 startPos;
    [SerializeField] private Vector3 offset;
    [SerializeField] private bool isIndexTriggerDown;
    [SerializeField] private WheelCollider leftWheelCollider;
    [SerializeField] private Transform centerOfMass;
    private Rigidbody _rigid;
    [SerializeField]
    private Rigidbody leftWheel, rightWheel, leftFrontWheel, rightFrontWheel;

    [SerializeField] private Transform leftWheelVisual, rightWheelVisual;

    [SerializeField] private Transform _rightController, _leftController;
    private Vector2 _controllerSpeeds;
    private Vector2 _lastControllerAngles;
    
    Quaternion _lastLeftRotation;
    Quaternion _lastRightRotation;

    private float _maxControllerSpeed = 5.0f;

    private bool _isInInteractionTask;

    [SerializeField] private GameObject _tShape, _tShapeTarget;
    
    private Vector3 _tShapeTargetPos;
    private Quaternion _tShapeTargetRotation;
    private Vector3 _tShapeTargetScale;

    private int _interactionMode = 0;


    /////////////////////////////////////////////////////////
    // These are for the game mechanism.
    public ParkourCounter parkourCounter;
    public string stage;
    public SelectionTaskMeasure selectionTaskMeasure;
    
    void Start()
    {
        leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        _rigid = GetComponent<Rigidbody>();
        _lastControllerAngles = new Vector2(
            _leftController.localEulerAngles.x,
            _rightController.localEulerAngles.x
        );
        _rigid.automaticCenterOfMass = false;
        _rigid.centerOfMass = centerOfMass.localPosition;
    }

    void Update()
    {
        ////////////////////////////////////////////////////////////////////////////////////////////////////
        // Please implement your LOCOMOTION TECHNIQUE in this script :D.
        // leftTriggerValue = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, leftController); 
        // rightTriggerValue = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, rightController); 
        //
        // if (leftTriggerValue > 0.95f && rightTriggerValue > 0.95f)
        // {
        //     if (!isIndexTriggerDown)
        //     {
        //         isIndexTriggerDown = true;
        //         startPos = (OVRInput.GetLocalControllerPosition(leftController) + OVRInput.GetLocalControllerPosition(rightController)) / 2;
        //     }
        //     offset = hmd.transform.forward.normalized *
        //             (OVRInput.GetLocalControllerPosition(leftController) - startPos +
        //             (OVRInput.GetLocalControllerPosition(rightController) - startPos)).magnitude;
        //     Debug.DrawRay(startPos, offset, Color.red, 0.2f);
        // }
        // else if (leftTriggerValue > 0.95f && rightTriggerValue < 0.95f)
        // {
        //     if (!isIndexTriggerDown)
        //     {
        //         isIndexTriggerDown = true;
        //         startPos = OVRInput.GetLocalControllerPosition(leftController);
        //     }
        //     offset = hmd.transform.forward.normalized *
        //              (OVRInput.GetLocalControllerPosition(leftController) - startPos).magnitude;
        //     Debug.DrawRay(startPos, offset, Color.red, 0.2f);
        // }
        // else if (leftTriggerValue < 0.95f && rightTriggerValue > 0.95f)
        // {
        //     if (!isIndexTriggerDown)
        //     {
        //         isIndexTriggerDown = true;
        //         startPos = OVRInput.GetLocalControllerPosition(rightController);
        //     }
        //    offset = hmd.transform.forward.normalized *
        //             (OVRInput.GetLocalControllerPosition(rightController) - startPos).magnitude;
        //     Debug.DrawRay(startPos, offset, Color.red, 0.2f);
        // }
        // else
        // {
        //     if (isIndexTriggerDown)
        //     {
        //         isIndexTriggerDown = false;
        //         offset = Vector3.zero;
        //     }
        // }
        // transform.position = transform.position + offset * translationGain;

        ////////////////////////////////////////////////////////////////////////////////
        // These are for the game mechanism.
        if (OVRInput.Get(OVRInput.Button.Two) || OVRInput.Get(OVRInput.Button.Four))
        {
            if (parkourCounter.parkourStart)
            {
                transform.position = parkourCounter.currentRespawnPos;
            }
        }
    }

    void FixedUpdate()
    {
        // Berechne die Rotationsdifferenz seit dem letzten Frame
        Quaternion leftRotation = Quaternion.identity;
        Quaternion rightRotation = Quaternion.identity;
        
        if (!leftController.isValid)
            leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        if (leftController.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
        {
            leftRotation = rot;
        }
        if (!rightController.isValid)
            rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (rightController.TryGetFeatureValue(CommonUsages.deviceRotation, out rot))
        {
            rightRotation= rot;
        }
        
        Quaternion leftDeltaRotation = leftRotation * Quaternion.Inverse(_lastLeftRotation);
        Quaternion rightDeltaRotation = rightRotation * Quaternion.Inverse(_lastRightRotation);
    

        leftDeltaRotation.ToAngleAxis(out float leftAngle, out Vector3 leftAxis);
        rightDeltaRotation.ToAngleAxis(out float rightAngle, out Vector3 rightAxis);
        
        float leftDelta = Mathf.Clamp(leftAngle * leftAxis.x, -_maxControllerSpeed, _maxControllerSpeed);
        float rightDelta = Mathf.Clamp(rightAngle * rightAxis.x, -_maxControllerSpeed, _maxControllerSpeed);
    
        _controllerSpeeds = new Vector2(leftDelta, rightDelta);
    
        //Debug.Log($"Left Delta: {leftDelta:F1}°, Right Delta: {rightDelta:F1}°");
        
        _lastLeftRotation = leftRotation;
        _lastRightRotation = rightRotation;
        
        float forwardInput = (leftDelta + rightDelta) * 0.5f;
        float turnInput    = (rightDelta - leftDelta);
        
        //Debug.Log(_controllerSpeeds.x);
        
        
        _rigid.maxAngularVelocity = 10.0f;
        leftWheel.maxAngularVelocity = 5.0f;
        rightWheel.maxAngularVelocity = 5.0f;
        leftWheel.AddForce(Vector3.down * 50.0f, ForceMode.Acceleration);
        rightWheel.AddForce(Vector3.down * 50.0f, ForceMode.Acceleration);
        leftFrontWheel.AddForce(Vector3.down * 50.0f, ForceMode.Acceleration);
        rightFrontWheel.AddForce(Vector3.down * 50.0f, ForceMode.Acceleration);
        // rightFrontWheel.maxAngularVelocity = 5.0f;
        // leftFrontWheel.maxAngularVelocity = 5.0f;

        if (!_isInInteractionTask)
        {
            Vector3 force = transform.forward * (forwardInput * 20.0f);
            _rigid.AddForce(force, ForceMode.Acceleration);
            
            float yawTorque = turnInput * 150.0f;
            _rigid.AddTorque(Vector3.up * -yawTorque, ForceMode.Acceleration);
            
            rightWheelVisual.Rotate(Vector3.left, rightDelta);
            leftWheelVisual.Rotate(Vector3.right, leftDelta);
        }
        else
        {
            if (_interactionMode == 0)
            {
                var pos = _tShape.transform.localPosition;
                if (Mathf.Abs(leftDelta) >= 0.5f && Mathf.Abs(rightDelta) >= 0.5f)
                {
                    pos.z += forwardInput * Time.fixedDeltaTime;
                    pos.z = Mathf.Clamp(pos.z, 1.0f, 3.0f);
                }
                else if (Mathf.Abs(leftDelta) >= 1.0f)
                {
                    pos.y += leftDelta * Time.fixedDeltaTime;
                    pos.y = Mathf.Clamp(pos.y, 0.5f, 2.0f);
                }
                else if (Mathf.Abs(rightDelta) >= 1.0f)
                {
                    pos.x += rightDelta * Time.fixedDeltaTime;
                    pos.x = Mathf.Clamp(pos.x, -1.0f, 1.0f);
                }
                _tShape.transform.localPosition = pos;
                float distance = Vector3.Distance(_tShape.transform.localPosition, _tShapeTargetPos);

                if ( distance < 0.1f)
                {
                    _isInInteractionTask = false;
                    selectionTaskMeasure.EndOneTask();
                    _tShapeTarget.SetActive(false);
                    _tShape.SetActive(false);
                    _interactionMode++;
                }
            }
            else if (_interactionMode == 1)
            {
                if (Mathf.Abs(leftDelta) >= 1.0f && Mathf.Abs(rightDelta) >= 1.0f)
                {
                    _tShape.transform.Rotate(Vector3.forward, forwardInput * Time.fixedDeltaTime * 10.0f);
                }
                else if (Mathf.Abs(leftDelta) >= 1.0f)
                {
                    _tShape.transform.Rotate(Vector3.up, leftDelta * Time.fixedDeltaTime * 10.0f);
                }
                else if (Mathf.Abs(rightDelta) >= 1.0f)
                {
                    _tShape.transform.Rotate(Vector3.right, rightDelta * Time.fixedDeltaTime * 10.0f);
                }

                float angle = Quaternion.Angle(_tShape.transform.localRotation, _tShapeTargetRotation);
                Debug.Log("Angle" + angle);
                if ( angle < 5.0f)
                {
                    _isInInteractionTask = false;
                    selectionTaskMeasure.EndOneTask();
                    _tShapeTarget.SetActive(false);
                    _tShape.SetActive(false);
                    _interactionMode++;

                }
            }
            else if (_interactionMode == 2)
            {
                var scale = _tShape.transform.localScale;
                if (Mathf.Abs(leftDelta) >= 0.5f && Mathf.Abs(rightDelta) >= 0.5f)
                {
                    scale.z += forwardInput * Time.fixedDeltaTime;
                    scale.z = Mathf.Clamp(scale.z, 0.1f, 3.0f);
                }
                else if (Mathf.Abs(leftDelta) >= 1.0f)
                {
                    scale.y += leftDelta * Time.fixedDeltaTime;
                    scale.y = Mathf.Clamp(scale.y, 0.1f, 3.0f);
                }
                else if (Mathf.Abs(rightDelta) >= 1.0f)
                {
                    scale.x += rightDelta * Time.fixedDeltaTime;
                    scale.x = Mathf.Clamp(scale.x, 0.1f, 3.0f);
                }
                _tShape.transform.localScale = scale;
                float distance = Vector3.Distance(_tShape.transform.localScale, _tShapeTargetScale);

                if ( distance < 0.1f)
                {
                    _isInInteractionTask = false;
                    selectionTaskMeasure.EndOneTask();
                    _tShapeTarget.SetActive(false);
                    _tShape.SetActive(false);
                    _interactionMode++;

                }
            }

        }
        

        
    }

    void OnTriggerEnter(Collider other)
    {

        // These are for the game mechanism.
        if (other.CompareTag("banner"))
        {
            stage = other.gameObject.name;
            parkourCounter.isStageChange = true;
        }
        else if (other.CompareTag("objectInteractionTask"))
        {
            other.enabled = false;
            selectionTaskMeasure.isTaskStart = true;
            selectionTaskMeasure.scoreText.text = "";
            selectionTaskMeasure.partSumErr = 0f;
            selectionTaskMeasure.partSumTime = 0f;
            // rotation: facing the user's entering direction
            float tempValueY = other.transform.position.y > 0 ? 12 : 0;
            Vector3 tmpTarget = new(hmd.transform.position.x, tempValueY, hmd.transform.position.z);
            selectionTaskMeasure.taskUI.transform.LookAt(tmpTarget);
            selectionTaskMeasure.taskUI.transform.Rotate(new Vector3(0, 180f, 0));
            //selectionTaskMeasure.taskStartPanel.SetActive(true);
            selectionTaskMeasure.StartOneTask();
            if (_interactionMode == 0)
            {
                float x = Random.Range(-1.0f, 1.0f);
                float y = Random.Range(0.5f, 2.0f);
                float z = Random.Range(1.0f, 3.0f);
                _tShapeTarget.transform.localPosition = new Vector3(x,y,z);
                _tShapeTarget.transform.localRotation = Quaternion.identity;
                _tShapeTarget.transform.localScale = Vector3.one;
                _tShape.transform.localRotation = Quaternion.identity;
                _tShape.transform.localScale = Vector3.one;
                _tShape.transform.localPosition = new Vector3(0, 1, 1);
                _tShapeTargetPos = _tShapeTarget.transform.localPosition;
            }
            else if (_interactionMode == 1)
            {
                _tShape.transform.localPosition = new Vector3(0, 1, 1);
                _tShapeTarget.transform.localPosition = new Vector3(0, 1, 1);
                _tShape.transform.localRotation = Quaternion.identity;
                _tShape.transform.localScale = Vector3.one;
                _tShapeTarget.transform.localRotation = Random.rotation;
                _tShapeTargetRotation = _tShapeTarget.transform.localRotation;
            }
            else if (_interactionMode == 2)
            {
                _tShape.transform.localRotation = Quaternion.identity;
                _tShapeTarget.transform.localRotation = Quaternion.identity;
                float x = Random.Range(0.1f, 3.0f);
                float y = Random.Range(0.1f, 3.0f);
                float z = Random.Range(0.1f, 3.0f);
                _tShapeTargetScale = new Vector3(x, y, z);
                _tShapeTarget.transform.localScale = _tShapeTargetScale;
            }

            // var scale = Random.Range(0.1f, 3.0f);
            // _tShapeTarget.transform.localScale = new Vector3(scale, scale, scale);
            _tShape.SetActive(true);
            _tShapeTarget.SetActive(true);
            _isInInteractionTask = true;
        }
        else if (other.CompareTag("coin"))
        {
            parkourCounter.coinCount += 1;
            GetComponent<AudioSource>().Play();
            other.gameObject.SetActive(false);
        }
        // These are for the game mechanism.
    }
}