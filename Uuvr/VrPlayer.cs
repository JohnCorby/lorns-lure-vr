using ECM.Components;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;
using Uuvr.VrUi;

namespace Uuvr;

/// <summary>
/// holds all vr player related data.
/// handles the walking and clinging camera, and the hands.
/// also makes all the new thingies lol
/// </summary>
public class VrPlayer : MonoBehaviour
{
    public static VrPlayer Instance;

    private ClimbingAbilityV2 _climber;
    private Canvas _ui;
    private GameObject _vrPivot;

    public Camera defaultCamera, climbingCamera;

    public bool isClimbingView => climbingCamera.enabled;

    private GameObject origin;
    public VrHand leftHand, rightHand;
    private GameObject leftHandGrappleModel;
    private GrappleHook grappleHook;
    public Transform flarePoint;

    private MouseLook mouseLook;
    private WallMouseLook wallMouseLook;

    private Scanner scanner;

    public bool crouch;

    public static readonly Shader UnlitAlwaysDrawShader = Shader.Find("GUI/Text Shader");

    private void Awake()
    {
        _climber = GetComponent<ClimbingAbilityV2>(); // this should be on ClimbingSystemPrefab/Climber
        _ui = GameObject.Find("UI").GetComponent<Canvas>();

        defaultCamera = _climber.defaultCamera.GetComponent<Camera>();
        climbingCamera = _climber.climbingCamera.GetComponent<Camera>();

        grappleHook = _climber.GetComponent<GrappleHook>();

        // move flare spawn and throw to right hand
        // move grapple to left. make laser for grapple that changes color when u can get it, turn off timing aspect of grapple
        // move picks to hands. for climbing probably just use cubes, oh well
        // move scanner raycast to right hand

        // maybe move everything to right hand lol
        // also grapple trigger is right hand lol that is confusing!

        /*
         * notes:
         * Climber and ClimbingCameraPivot rotates on y axis. Camera and ClimbingPlayerView rotates on x axis
         * Camera_Pivot squashes when crouching to half scale
         * camera is 1.6 units above feet
         * ClimbingAbility.onwall to know which camera is active. or just look at the camera lol
         *
         * try not to move components, because things are referenced a lot by Find and by GetComponent on adjacent things. this might make UI really annoying :(
         *
         * picks are on HiRezPickRightClose (AnimatedHands for climbing but idk about that). left has grapple as a child
         *
         * capsule collider is .6 radius 2 height. primitive cylinder would be .6 * 2
         *
         * UI: might be not be able to move. everything is reference or gameobject.find by name. HideUIToggle has all the things yay
         * TerminalVelocityAlertV2 is for the little bits. some of them dont show up in vr for some reason. what????
         *      V0 V1 V2
         * cursor is the things
         * lag retical for box. can flash using flashui
         * deathimage for text blah
         * flarechargereadyalert
         *
         * layers: UI,
         *      "SpeedrunUI",
         *      "DisableInPictureMode",
         *      "DisableInVideoMode"
         *
         *
         * DemoTransition does fadeout on DeathSceneManagement go
         */

        _vrPivot = new GameObject("VrPivot");
        _vrPivot.transform.SetParent(transform, false);

        leftHand = VrHand.Create(XRNode.LeftHand, _climber.leftPickClose);
        leftHand.transform.SetParent(_vrPivot.transform, false);
        leftHandGrappleModel = leftHand.model.transform.Find("GrappleAttachmentRunning").gameObject;

        rightHand = VrHand.Create(XRNode.RightHand, _climber.rightPickClose);
        rightHand.transform.SetParent(_vrPivot.transform, false);

        // make feet origin for reference
        origin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(origin.GetComponent<Collider>());
        origin.transform.SetParent(_vrPivot.transform, false);
        origin.transform.localScale = new(.1f, .01f, .1f);
        origin.GetComponent<Renderer>().material.color = Color.grey;
        // origin.GetComponent<Renderer>().material.shader = VrPlayer.UnlitAlwaysDrawShader;
        origin.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        mouseLook = GetComponentInChildren<MouseLook>(true);
        wallMouseLook = GetComponentInChildren<WallMouseLook>(true);


        // turn off camera picks. using setactive breaks pause somehow what
        foreach (var renderer in _climber.leftPickClose.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
        foreach (var renderer in _climber.rightPickClose.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;

        // _ui.transform.SetParent(rightHand.transform, false);
        // _ui.renderMode = RenderMode.ScreenSpaceCamera;
        // _ui.planeDistance = 1;

        {
            grappleHook.gunTip.transform.SetParent(leftHand.offset.transform, false);
            grappleHook.gunTip.transform.localPosition = new(0, .12f, .35f);
            grappleHook.gunTip.transform.localRotation = Quaternion.identity;
            grappleHook.grappleSpark.transform.SetParent(grappleHook.gunTip, false);
            grappleHook.grappleSpark.transform.localPosition = Vector3.zero;
            grappleHook.grappleSpark.transform.localRotation = Quaternion.identity;
        }

        {
            flarePoint = new GameObject("flare spawner").transform;
            flarePoint.SetParent(rightHand.offset.transform, false);
            flarePoint.localPosition = new(0, 0, .4f);
            flarePoint.localRotation = Quaternion.identity;

            // VrHand.AddGizmo(flarePoint);
        }

        // TODO: scanner sets cursor color. make it not transparent
        scanner = _climber.GetComponent<Scanner>();
        // scanner.scannableReticleColor.a = 1;
        // scanner.alreadyScannedReticleColor.a = 1;
        // scanner.unreachableReticleColor.a = 1;
        // scanner.climbableReticleColor.a = 1;
        // scanner.unclimbableColor.a = 1;
        // scanner.scanningReticleColor.a = 1;
    }

    #region body follows head

    public float _playSpaceYaw;

    /// <summary>
    /// turn the body to face the same way as the headset, and turn the play space back by the same amount so the view doesnt move.
    /// only ever adds to the rotation, so when the game turns the player (respawn, platforms, etc) the view still turns with it
    /// </summary>
    public void TurnBodyToHead(MouseLook mouseLook, CharacterMovement movement)
    {
        // body has to face the wall for these
        if (isClimbingView || PauseHelper.currentlyPaused) return;

        // just the yaw part of the rotation. unlike eulerAngles this doesnt freak out when looking straight up or down
        var head = InputTracking.GetLocalRotation(XRNode.CenterEye);
        var headYaw = 2 * Mathf.Atan2(head.y, head.w) * Mathf.Rad2Deg;

        // this goofy shit gets the delta turn rate and also stores the opposite of the head yaw in playspaceyaw for use below
        var turn = Mathf.DeltaAngle(0, _playSpaceYaw + headYaw);
        var turnRotation = Quaternion.Euler(0, turn, 0);
        movement.rotation *= turnRotation;
        mouseLook.characterTargetRotation *= turnRotation;
        _playSpaceYaw = Mathf.DeltaAngle(0, _playSpaceYaw - turn);
    }

    /// <summary>
    /// rotate tracked poses by this so the view stays still when the body turns to face the head
    /// </summary>
    public Quaternion GetPoseOffset(Transform camera)
    {
        if (camera == climbingCamera.transform) return Quaternion.Euler(0, _playSpaceYaw, 0);
        if (camera != defaultCamera.transform) return Quaternion.identity;

        // rigidbody is interpolated, so what you see lags behind its real rotation. cancel that out or the view wobbles.
        // big difference means the game just turned the player and physics doesnt know yet, so dont cancel that
        var lag = Mathf.DeltaAngle(transform.eulerAngles.y, _climber.rb.rotation.eulerAngles.y);
        if (Mathf.Abs(lag) > 45) lag = 0;
        return Quaternion.Euler(0, _playSpaceYaw + lag, 0);
    }

    /*
    private void UpdatePivotRotation() =>
        _vrPivot.transform.localRotation = GetPoseOffset(isClimbingView ? climbingCamera.transform : defaultCamera.transform);

    private void OnEnable() => Application.onBeforeRender += UpdatePivotRotation;
    private void OnDisable() => Application.onBeforeRender -= UpdatePivotRotation;
    */

    #endregion

    private void Update()
    {
        // used to try to be smart with pivots. but that broke with headtilt. so whatever, crouching will just scale weird
        _vrPivot.transform.SetParent(isClimbingView ? climbingCamera.transform.parent : defaultCamera.transform.parent, false);
        // UpdatePivotRotation();
        _vrPivot.transform.localRotation = GetPoseOffset(isClimbingView ? climbingCamera.transform : defaultCamera.transform);

        origin.SetActive(_climber.bfpsc.isGrounded);
        origin.transform.eulerAngles = origin.transform.eulerAngles with { y = defaultCamera.transform.eulerAngles.y }; // show that body moves with head

        leftHand.model.SetActive(_climber.leftPickClose.activeSelf);
        rightHand.model.SetActive(_climber.rightPickClose.activeSelf);
        leftHandGrappleModel.SetActive(grappleHook.abilityActive);

        // _ui.worldCamera = isClimbingView ? climbingCamera : defaultCamera;

        // mouseLook.enabled = false;
        // wallMouseLook.enabled = false;

        // _climber.transform.eulerAngles = _climber.transform.eulerAngles with { y = rightHand.offset.transform.localEulerAngles.y };
        // _climber.transform.eulerAngles = _climber.transform.eulerAngles with { y = _climber.transform.eulerAngles.y+1 };

        // move ui with camera when not paused. hand was annoying
        var terminalContainer = scanner.terminalContainer;
        var paused = PauseHelper.currentlyPaused || PauseHelper.cutscenePause || PauseHelper.narrationPause || (terminalContainer?.activeSelf ?? false);
        if (!paused)
        {
            VrUiManager._uiContainer.transform.localPosition = UiOverlayRenderMode._uiSceneCamera.transform.localPosition;
            VrUiManager._uiContainer.transform.localRotation =
                Quaternion.AngleAxis(UiOverlayRenderMode._uiSceneCamera.transform.eulerAngles.y, Vector3.up) *
                Quaternion.AngleAxis(UiOverlayRenderMode._uiSceneCamera.transform.eulerAngles.x, Vector3.right);
        }

        VrUiManager._vrUiQuad.transform.localPosition = VrUiManager._vrUiQuad.transform.localPosition with { y = 0 };

        // for some reason the camera is always at 0 1.6 0. i guess something else is setting it but whatever
        crouch = InputTracking.GetLocalPosition(XRNode.CenterEye).y <= 0.8;
    }
}