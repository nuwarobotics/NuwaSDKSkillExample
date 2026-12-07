using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Motor Move Turn
public static partial class Nuwa
{
    /// <summary>
    /// Types of movable motors
    /// </summary>
    public enum NuwaMotorType
    {
        neck_y = 1,
        neck_z = 2,
        right_shoulder_z = 3,
        right_shoulder_y = 4,
        right_shoulder_x = 5,
        right_bow_y = 6,
        left_shoulder_z = 7,
        left_shoulder_y = 8,
        left_shoulder_x = 9,
        left_bow_y = 10,
    }


    #region Motor
    public static float getMotorPresentPossitionInDegree(int mortorid)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return androidJavaClass.CallStatic<float>("getMotorPresentPossitionInDegree", mortorid);
#elif UNITY_WEBGL
        return -1;
#else
        Debug.Log("Nuwa.getMotorPresentPossitionInDegree(" + mortorid + ");");
        return -1;
#endif
    }

    public static float getMotorPresentPossitionInDegree(NuwaMotorType type)
    {
        return getMotorPresentPossitionInDegree((int)type);
    }

    /// <summary>
    /// Controls a motor
    /// </summary>
    /// <param name="mortorid"></param>
    /// <param name="position"></param>
    /// <param name="speedDegree"></param>
    /// <returns>Whether it succeeded</returns>
    public static bool setMotorPositionInDegree(int mortorid, float position, float speedDegree)
    {
        if (speedDegree <= 10) speedDegree = 10;
#if UNITY_ANDROID && !UNITY_EDITOR
	   return androidJavaClass.CallStatic<bool>("setMotorPositionInDegree", mortorid,  position , speedDegree);
#elif UNITY_WEBGL
        return NuwaWeb.setMotorPresentPossitionInDegree(mortorid,position,speedDegree);
#else
        // Debug.Log("Nuwa.setMotorPositionInDegree(" + mortorid  + " , " + position +" , " + speedDegree + ");");
        return false;
#endif
    }

    public static bool setMotorPositionInDegree(NuwaMotorType type, float position, float speedDegree)
    {
        return setMotorPositionInDegree((int)type, position, speedDegree);
    }
    #endregion

    #region Wheel
    public static void UnlockWheel()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("unlockWheel");
#elif UNITY_WEBGL
        NuwaWeb.UnlockWheel();
#else
        Debug.Log("UnlockWheel();");
#endif
    }

    public static void LockWheel()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("lockWheel");
#elif UNITY_WEBGL
        NuwaWeb.LockWheel();
#else
        Debug.Log("LockWheel();");
#endif
    }
    #endregion Wheel

    #region RobotMove
    public static void SetMove(float move_value = 0)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("setMove" , move_value);
#elif UNITY_WEBGL
        NuwaWeb.SetMove(move_value);
#else
        Debug.Log("SetMove();");
#endif

    }

    public static void MoveForwardInAccelerationEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("moveForwardInAccelerationEx");
#elif UNITY_WEBGL
        NuwaWeb.MoveForwardInAccelerationEx();
#else
        Debug.Log("MoveForwardInAccelerationEx();");
#endif
    }

    public static void MoveBackInAccelerationEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("moveBackInAccelerationEx");
#elif UNITY_WEBGL
        NuwaWeb.MoveBackInAccelerationEx();
#else
        Debug.Log("MoveBackInAccelerationEx()");
#endif

    }

    public static void StopInAcclerationEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("stopInAcclerationEx");
#elif UNITY_WEBGL
        NuwaWeb.StopInAcclerationEx();
#else
        Debug.Log("StopInAcclerationEx();");
#endif

    }

    #endregion RobotMove

    #region RobotTurn
    public static void TurnLeftEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("turnLeftEx");
#elif UNITY_WEBGL
        NuwaWeb.TurnLeftEx();
#else
        Debug.Log("TurnLeftEx();");
#endif

    }

    public static void TurnRightEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("turnRightEx");
#elif UNITY_WEBGL
        NuwaWeb.TurnRightEx();
#else
        Debug.Log("TurnRightEx();");
#endif
    }

    public static void StopTurnEx()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("stopTurnEx");
#elif UNITY_WEBGL
        NuwaWeb.StopTurnEx();
#else
        Debug.Log("StopTurnEx();");
#endif
    }


    public static void SetTurn(float turn_value = 0)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
		androidJavaClass.CallStatic("setTurn" , turn_value);
#elif UNITY_WEBGL
        NuwaWeb.SetTurn(turn_value);
#else
        Debug.Log("SetTurn();");
#endif

    }

    #endregion RobotTurn

}
