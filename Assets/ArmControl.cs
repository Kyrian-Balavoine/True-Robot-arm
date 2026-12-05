using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework.Internal;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class ArmControl : MonoBehaviour
{
    [Header("Arm Joints")]
    public ArticulationBody shoulder_yaw;
    public ArticulationBody shoulder_pitch;
    public ArticulationBody elbow;
    public ArticulationBody wrist_yaw;
    public ArticulationBody wrist_pitch;

    [Header("Gripper")]
    public ArticulationBody left_claw;
    public ArticulationBody right_claw;

    [Header("Target")]
    public Transform target;

    [Header("Settings")]
    public float articulationSpeed = 100;
    public Boolean manual_control;
    public Key forwardKey = Key.W;
    public Key backwardKey = Key.S;
    public Key changeJointKey = Key.A;

    [Header("Gripper Settings")]
    public float clawSpeed = 100f;
    public float clawLowerLimit = -27f;
    public float clawUpperLimit = 27f;
    public float clawDamping = 20f;

    List<ArticulationBody> joints = new();
    List<float> segmentLength = new();
    Vector3 positionTarget;
    Quaternion rotationTarget;
    float armLength;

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
        segmentLength.Add(2);

        armLength = segmentLength.Sum();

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

        left_claw = GameObject.Find("Arm_Left_Claw").GetComponent<ArticulationBody>();
        right_claw = GameObject.Find("Arm_Right_Claw").GetComponent<ArticulationBody>();
        ConfigureClaw(left_claw);
        ConfigureClaw(right_claw);

        currentJointIndex = 0;
    }

    void ConfigureClaw(ArticulationBody claw)
    {
        claw.jointType = ArticulationJointType.RevoluteJoint;
        claw.twistLock = ArticulationDofLock.LimitedMotion;

        ArticulationDrive drive = claw.xDrive;
        drive.lowerLimit = clawLowerLimit;
        drive.upperLimit = clawUpperLimit;
        drive.damping = clawDamping;
        drive.driveType = ArticulationDriveType.Velocity;
        claw.xDrive = drive;
    }

    void SetActiveControlVelocity(float velocity)
    {
        if (currentJointIndex == joints.Count)
        {
            left_claw.SetDriveTargetVelocity(ArticulationDriveAxis.X, velocity);
            right_claw.SetDriveTargetVelocity(ArticulationDriveAxis.X, velocity);
            return;
        }

        joints[currentJointIndex].SetDriveTargetVelocity(ArticulationDriveAxis.X, velocity);
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }

    // Update is called once per frame
    void FixedUpdate()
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

        // rotating the whole arm toward the target
        float targetAngle = Mathf.Rad2Deg * Mathf.Atan2(targetPos.z - basePos.z , targetPos.x - basePos.x);
        float currentAngle = shoulder_yaw.transform.eulerAngles.y;
        float deltaAngle = Mathf.DeltaAngle(currentAngle, targetAngle);
        shoulder_yaw.SetDriveTarget(ArticulationDriveAxis.X, currentAngle + deltaAngle + 90);
        print((targetAngle, currentAngle, deltaAngle));

        float distanceFromPoint = Mathf.Sqrt(Mathf.Pow(targetPos.x - basePos.x, 2) + Mathf.Pow(targetPos.y - basePos.y, 2) + Mathf.Pow(targetPos.z - basePos.z, 2));

        if (distanceFromPoint > segmentLength[1] + segmentLength[2] + segmentLength[3])
        {
            float angle_shoulder_pitch = Mathf.Atan2(targetPos.z - basePos.z, targetPos.y - basePos.y);
            angle_shoulder_pitch = NormalizeAngle(Mathf.Rad2Deg * angle_shoulder_pitch);
            joints[1].SetDriveTarget(ArticulationDriveAxis.X, angle_shoulder_pitch);
            joints[2].SetDriveTarget(ArticulationDriveAxis.X, 0);
            joints[3].SetDriveTarget(ArticulationDriveAxis.X, 0);
            // print(angle_shoulder_pitch);
        }
        else
        {
            float L1 = segmentLength[1]; // from shoulder to elbow
            float L2 = (float)(segmentLength[2] + segmentLength[3]); // from elbow to wrist pitch
            float theta = - Mathf.Rad2Deg * Mathf.Atan2(targetPos.z - basePos.z, targetPos.y - basePos.y);

            float angle_shoulder_pitch = Mathf.Rad2Deg * Mathf.Acos((Mathf.Pow(L1, 2) + Mathf.Pow(distanceFromPoint, 2) - Mathf.Pow(L2, 2)) / (2 * L1 * distanceFromPoint));
            // angle_shoulder_pitch = NormalizeAngle(angle_shoulder_pitch);

            // print(angle_shoulder_pitch);

            float angle_elbow = - (180 - Mathf.Rad2Deg * Mathf.Acos((Mathf.Pow(L1, 2) + Mathf.Pow(L2, 2) - Mathf.Pow(distanceFromPoint, 2)) / (2 * L1 * L2)));
            // angle_elbow = 180 - NormalizeAngle(angle_elbow);

            print(angle_elbow);

            joints[1].SetDriveTarget(ArticulationDriveAxis.X, angle_shoulder_pitch + theta);
            joints[2].SetDriveTarget(ArticulationDriveAxis.X, angle_elbow);

            Vector3 wristPitchPos = wrist_pitch.transform.position;
            float L1bis = Mathf.Sqrt(Mathf.Pow(wristPitchPos.x - basePos.x , 2) + Mathf.Pow(wristPitchPos.y - basePos.y, 2) + Mathf.Pow(wristPitchPos.z - basePos.z, 2)); // from shoulder to wrist pitch
        }
    }

    void ManualDrive()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current[changeJointKey].wasPressedThisFrame)
        {
            SetActiveControlVelocity(0f);

            if (currentJointIndex >= joints.Count)
            {
                currentJointIndex = 0;
            }
            else
            {
                currentJointIndex++;
            }

            if (currentJointIndex == joints.Count)
            {
                Debug.Log("Manual control selected: Gripper (Left & Right Claw)");
            }
            else
            {
                Debug.Log("Manual control selected: " + joints[currentJointIndex].name);
            }
            return;
        }

        float speed = articulationSpeed;
        if (currentJointIndex == joints.Count)
        {
            speed = clawSpeed;
        }

        if (Keyboard.current[forwardKey].isPressed)
        {
            SetActiveControlVelocity(speed);
        }
        else if (Keyboard.current[backwardKey].isPressed)
        {
            SetActiveControlVelocity(-speed);
        }
        else
        {
            SetActiveControlVelocity(0f);
        }
    }
}
