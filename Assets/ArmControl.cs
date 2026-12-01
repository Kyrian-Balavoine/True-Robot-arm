using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class ArmControl : MonoBehaviour
{
    [Header("Arm Joints")]
    public ArticulationBody shoulder_yaw;
    public ArticulationBody shoulder_pitch;
    public ArticulationBody elbow;
    public ArticulationBody wrist_yaw;
    public ArticulationBody wrist_pitch;

    [Header("Target")]
    public Transform target;

    [Header("Settings")]
    public float articulationSpeed = 100;
    public Boolean manual_control;
    public Key forwardKey = Key.W;
    public Key backwardKey = Key.S;
    public Key changeJointKey = Key.A;

    List<ArticulationBody> joints = new();
    Vector3 positionTarget;
    Quaternion rotationTarget;

    int currentJointIndex;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //a
        joints.Add(shoulder_yaw);
        joints.Add(shoulder_pitch);
        joints.Add(elbow);
        joints.Add(wrist_yaw);
        joints.Add(wrist_pitch);

        for (int i = 0; i < joints.Count; i++)
        {
            joints[i].jointType = ArticulationJointType.RevoluteJoint;
            ArticulationDrive drive = joints[i].xDrive;
            drive.driveType = ArticulationDriveType.Target;
            if (manual_control)
            {
                drive.driveType = ArticulationDriveType.Velocity;
            }
            joints[i].xDrive = drive;
        }

        positionTarget = new Vector3(target.position.x, target.position.y, target.position.z);
        rotationTarget = Quaternion.Euler(target.rotation.x, target.rotation.y, target.rotation.z);

        target.SetPositionAndRotation(positionTarget, rotationTarget);

        currentJointIndex = 0;
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }

    // Update is called once per frame
    void Update()
    {
        if (!manual_control)
        {
            
            for (int i = joints.Count - 1; i >= 0; i--)
            {
                ArticulationBody currentJoint = joints[i];

                Vector3 toEnd = joints[joints.Count - 1].transform.position - currentJoint.transform.position;
                Vector3 toTarget = target.position - currentJoint.transform.position;

                Quaternion rotationCorrection = Quaternion.FromToRotation(toEnd, toTarget);
                Vector3 correctionAngles = rotationCorrection.eulerAngles;

                print("distance to target" + correctionAngles.ToString());
                print("rotation delta" + rotationCorrection.ToString());

                correctionAngles.x = NormalizeAngle(correctionAngles.x);
                correctionAngles.y = NormalizeAngle(correctionAngles.y);
                correctionAngles.z = NormalizeAngle(correctionAngles.z);

                ArticulationDrive drive = currentJoint.xDrive;
                drive.target += correctionAngles.x;
                drive.target = Mathf.Clamp(drive.target, drive.lowerLimit, drive.upperLimit);
                drive.driveType = ArticulationDriveType.Target;
                currentJoint.xDrive = drive;
            }
        } else
        {
            ArticulationBody currentJoint = joints[currentJointIndex];

            if (Keyboard.current == null) return;

            if (Keyboard.current[changeJointKey].wasPressedThisFrame)
            {
                currentJoint.SetDriveTargetVelocity(ArticulationDriveAxis.X, 0);
                if (currentJointIndex == joints.Count - 1)
                {
                    currentJointIndex = 0;
                } else
                {
                    currentJointIndex++;
                }
            }

            else if (Keyboard.current[forwardKey].isPressed)
            {
                currentJoint.SetDriveTargetVelocity(ArticulationDriveAxis.X, articulationSpeed);
            }
            else if (Keyboard.current[backwardKey].isPressed)
            {
                currentJoint.SetDriveTargetVelocity(ArticulationDriveAxis.X, -articulationSpeed);
            }
            else
            {
                currentJoint.SetDriveTargetVelocity(ArticulationDriveAxis.X, 0);
            }
        }
    }
}
