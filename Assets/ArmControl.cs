using System;
using System.Collections.Generic;
using NUnit.Framework.Internal;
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
    List<float> segmentLength = new();
    Vector3 positionTarget;
    Quaternion rotationTarget;

    int currentJointIndex;
    List<(int min, int max)> limitList = new() {(-0, 0), (-105, 105), (-130, 130), (-130, 130), (-130, 130)};

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //a
        joints.Add(shoulder_yaw);
        joints.Add(shoulder_pitch);
        joints.Add(elbow);
        joints.Add(wrist_yaw);
        joints.Add(wrist_pitch);

        segmentLength.Add(Vector3.Distance(shoulder_yaw.transform.position, shoulder_pitch.transform.position));
        segmentLength.Add(Vector3.Distance(shoulder_pitch.transform.position, elbow.transform.position));
        segmentLength.Add(Vector3.Distance(elbow.transform.position, wrist_yaw.transform.position));
        segmentLength.Add(Vector3.Distance(wrist_yaw.transform.position, wrist_pitch.transform.position));

        for (int i = 0; i < joints.Count; i++)
        {
            joints[i].jointType = ArticulationJointType.RevoluteJoint;
            ArticulationDrive drive = joints[i].xDrive;
            drive.driveType = ArticulationDriveType.Target;
            if (manual_control)
            {
                drive.driveType = ArticulationDriveType.Velocity;
            }
            if (i != 0)
            {   
                joints[i].twistLock = ArticulationDofLock.LimitedMotion;
                drive.lowerLimit = limitList[i].min;
                drive.upperLimit = limitList[i].max;
            }
            joints[i].xDrive = drive;
        }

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
            AutoDrive();
        } 
        else
        {
            ManualDrive();
        }
    }

    void AutoDrive()
    {
        Vector3 targetPos = target.position;
        Vector3 basePos = shoulder_pitch.transform.position;
        float targetAngleFromBase = Mathf.Atan2(targetPos.y - basePos.y , targetPos.x - basePos.x);
        targetAngleFromBase = - Mathf.Rad2Deg * targetAngleFromBase;

        joints[0].SetDriveTarget(ArticulationDriveAxis.X, targetAngleFromBase);

        float distanceFromPoint = Mathf.Sqrt(Mathf.Pow(targetPos.x - basePos.x, 2) + Mathf.Pow(targetPos.y - basePos.y, 2) + Mathf.Pow(targetPos.z - basePos.z, 2));
        float L1 = segmentLength[1];
        float L2 = (float)(segmentLength[2] + segmentLength[3]);

        float angle_shoulder_pitch = Mathf.Acos((Mathf.Pow(L1, 2) + Mathf.Pow(distanceFromPoint, 2) - Mathf.Pow(L2, 2)) / (2 * L1 * distanceFromPoint));
        angle_shoulder_pitch = NormalizeAngle(Mathf.Rad2Deg * angle_shoulder_pitch);

        float angle_elbow = Mathf.Acos((Mathf.Pow(L1, 2) + Mathf.Pow(L2, 2) - Mathf.Pow(distanceFromPoint, 2)) / (2 * L1 * L2));
        angle_elbow = 180 - NormalizeAngle(Mathf.Rad2Deg * angle_elbow);

        joints[1].SetDriveTarget(ArticulationDriveAxis.X, angle_shoulder_pitch);
        joints[2].SetDriveTarget(ArticulationDriveAxis.X, angle_elbow);

        float L1bis = Mathf.Sqrt(Mathf.Pow(L2,2) + Mathf.Pow(L1,2) - 2*L2*L1*Mathf.Cos(angle_elbow));
    }

    void ManualDrive()
    {
        ArticulationBody currentJoint = joints[currentJointIndex];

        if (Keyboard.current == null) return;

        if (Keyboard.current[changeJointKey].wasPressedThisFrame)
        {
            currentJoint.SetDriveTargetVelocity(ArticulationDriveAxis.X, 0);
            if (currentJointIndex == joints.Count - 1)
            {
                currentJointIndex = 0;
            }
            else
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
