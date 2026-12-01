using UnityEngine;
using UnityEngine.InputSystem;

public class RobotArmHingeJoint : MonoBehaviour
{
    [Header("Settings")]
    public ArticulationBody articulation;

    public float angleLowerLimit = -90;
    public float angleUpperLimit = 90;
    public float articulationSpeed = 100;
    public bool ballJoint;

    public Key forwardKey = Key.W;
    public Key backwardKey = Key.S;

    void ArticulationSetup ()
    {
        if (ballJoint)
        {    
            articulation.jointType = ArticulationJointType.SphericalJoint;
        } else
        {
            articulation.jointType = ArticulationJointType.RevoluteJoint;
        }

        ArticulationDrive drive = articulation.xDrive;
        drive.driveType = ArticulationDriveType.Velocity;
        drive.lowerLimit = angleLowerLimit;
        drive.upperLimit = angleUpperLimit;

        articulation.xDrive = drive;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ArticulationSetup();
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current[forwardKey].isPressed)
        {
            articulation.SetDriveTargetVelocity(ArticulationDriveAxis.X, articulationSpeed);
        }
        else if (Keyboard.current[backwardKey].isPressed)
        {
            articulation.SetDriveTargetVelocity(ArticulationDriveAxis.X, -articulationSpeed);
        }
        else
        {
            articulation.SetDriveTargetVelocity(ArticulationDriveAxis.X, 0);
        }
    }
}
