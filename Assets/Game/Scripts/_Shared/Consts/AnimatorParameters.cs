using UnityEngine;


public class AnimatorParameters
{

    public const float walkSpeed = 0.5f;
    public const float runningSpeed = 1f;
    public const float sprintSpeed = 1.5f;

    public const float transitionSpeed = 0.2f;
    public const float turnTransitionSpeed = 0.1f;

    public const int motionLayer = 0;
    public const int armedLayer = 1;
    public const int combatLayer = 2;
    public const int interractionLayer = 4;
    public const int climbLayer = 5;
    public const int dialogueLayer = 7;
    public const int damageLayer = 8;

    //public const string getUpState= "Getup";
    //public const string getUpFromBellyState = "Getup_From_Belly";
    public const string lookAroundState = "Look_Around_Start";
    public const string turnLeftQuarterState = "Turn_Left_90";
    public const string turnRightQuarterState = "Turn_Right_90";
    public const string turnLeftHalfState = "Turn_Left_180";
    public const string turnRightHalfState = "Turn_Right_180";
    public const string throwWeaponState = "Throw_Weapon";
    public const string emptyDialogueState = "New State";

    public const string lowDamageClip = "Low_Damage";
    public const string midDamageClip = "Mid_Damage";
    public const string highDamageClip = "High_Damage";
    public const string shieldDamageClip = "Shield_Damage";



    public const string itemInteract = "Item_Interact";
    public const string chsetInteract = "Chest_Interact";

    public const string climbUpClip = "Climb_Up";

    public const string getUpClip = "Getup";
    public const string getUpFromBellyClip = "Getup_From_Belly";

    public static int InputHorizontal = Animator.StringToHash("InputHorizontal");
    public static int InputVertical = Animator.StringToHash("InputVertical");
    public static int InputMagnitude = Animator.StringToHash("InputMagnitude");
    public static int IsGrounded = Animator.StringToHash("IsGrounded");
    public static int IsStrafing = Animator.StringToHash("IsStrafing");
    public static int IsSprinting = Animator.StringToHash("IsSprinting");
    public static int GroundDistance = Animator.StringToHash("GroundDistance");
    public static int IsWeaponed = Animator.StringToHash("IsWeaponed");
    public static int IsShieldRaised = Animator.StringToHash("IsShieldRaised");
    public static int IsDamaged = Animator.StringToHash("IsDamaged");
    public static int BalancePenalty = Animator.StringToHash("BalancePenalty");
    public static int IsDead = Animator.StringToHash("IsDead");
    public static int IsDodging = Animator.StringToHash("IsDodging");
    public static int DodgeX = Animator.StringToHash("DodgeX");
    public static int DodgeY = Animator.StringToHash("DodgeY");
    public static int IsPushed = Animator.StringToHash("IsPushed");
    public static int IsTurning = Animator.StringToHash("IsTurning");
    public static int IsDancing = Animator.StringToHash("IsDancing");

}
