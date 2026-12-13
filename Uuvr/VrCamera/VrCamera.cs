#if CPP
using Il2CppSystem.Collections.Generic;
#else
using System.Collections.Generic;
#endif
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.XR;
using Uuvr.VrUi;

namespace Uuvr.VrCamera;

public class VrCamera : UuvrBehaviour
{
    public static readonly HashSet<Camera> VrCameras = new();
    public static readonly HashSet<Camera> IgnoredCameras = new();
    public static VrCamera? HighestDepthVrCamera { get; private set; }

#if MODERN
    private Quaternion _rotationBeforeRender;
#endif
    
    public Camera? ParentCamera { get; private set; }
    public Camera? CameraInUse {
        get {
            return ModConfiguration.Instance.CameraTracking.Value == ModConfiguration.CameraTrackingMode.Child ? _childCamera : ParentCamera;
        }
    }

    private UuvrPoseDriver? _parentCameraPoseDriver;
    private Camera? _childCamera;
    private UuvrPoseDriver? _childCameraPoseDriver;
    private PostProcessLayer? _parentPostProcessLayer;
    private PostProcessLayer? _childPostProcessLayer;
    private LineRenderer _forwardLine;
    // private int _originalCullingMask = -2;

#if CPP
    public VrCamera(System.IntPtr pointer) : base(pointer)
    {
    }
#endif

    protected override void Awake()
    {
        // easy bootstrap for the player lol
        var climber = FindObjectOfType<ClimbingAbilityV2>();
        if (climber != null && VrPlayer.Instance == null)
            VrPlayer.Instance = climber.gameObject.AddComponent<VrPlayer>();
        
        // this is terrible. i dont care
        ModConfiguration.Instance.CameraTracking.Value = 
            VrPlayer.Instance != null ? 
                ModConfiguration.CameraTrackingMode.Absolute : 
                ModConfiguration.CameraTrackingMode.Child;
        // reset uicontainer and vruiquad since vrplayer can move it around
        VrUiManager._uiContainer.transform.localPosition = Vector3.zero;
        VrUiManager._uiContainer.transform.localRotation = Quaternion.identity;
        VrUiManager._vrUiQuad.transform.localPosition = Vector3.forward * 1.6f + Vector3.up * 1.6f; // lorns lure player height
        VrUiManager._vrUiQuad.transform.localRotation = Quaternion.identity;
        
        base.Awake();
        ParentCamera = GetComponent<Camera>();
        VrCameras.Add(ParentCamera);
    }

#if MODERN
    protected override void OnBeginFrameRendering()
    {
        base.OnBeginFrameRendering();

        if (ModConfiguration.Instance.CameraTracking.Value != ModConfiguration.CameraTrackingMode.RelativeTransform) return;
        
        _rotationBeforeRender = transform.rotation;
        transform.rotation = _childCamera.transform.rotation;
    }

    protected override void OnEndFrameRendering()
    {
        if (ModConfiguration.Instance.CameraTracking.Value != ModConfiguration.CameraTrackingMode.RelativeTransform) return;

        transform.rotation = _rotationBeforeRender;
    }
#endif

    private void OnDestroy()
    {
        VrCameras.Remove(ParentCamera);
    }

    private void Start()
    {
        // TODO: setting for disabling post processing, antialiasing, etc.

        var rotationNullifier = Create<VrCameraOffset>(transform);
        _parentCameraPoseDriver = ParentCamera.gameObject.AddComponent<UuvrPoseDriver>();
        // Update sets this too, but thats a frame late. by then it already moved the camera to the headset pose,
        // and nothing puts it back in child mode. broke cutscene cameras
        // _parentCameraPoseDriver.enabled = ModConfiguration.Instance.CameraTracking.Value == ModConfiguration.CameraTrackingMode.Absolute;
        
        _childCameraPoseDriver = Create<UuvrPoseDriver>(rotationNullifier.transform);
        _childCameraPoseDriver.name = "VrChildCamera";
        _childCamera = _childCameraPoseDriver.gameObject.AddComponent<Camera>();
        IgnoredCameras.Add(_childCamera);
        _childCamera.CopyFrom(ParentCamera);
        _parentPostProcessLayer = GetComponent<PostProcessLayer>();
        
        // TODO: add option for this.
        // SetUpForwardLine();
    }

    protected override void OnBeforeRender()
    {
        UpdateRelativeMatrix();
    }

    private void OnPreCull()
    {
        UpdateRelativeMatrix();
    }

    private void OnPreRender()
    {
        UpdateRelativeMatrix();
    }

    private void LateUpdate()
    {
        UpdateRelativeMatrix();
    }

    private void Update()
    {
        // we use separate overlay camera for ui. dont render it in any other camera
        ParentCamera.cullingMask &= ~(1 << LayerHelper.GetVrUiLayer());
        
        if (ModConfiguration.Instance.OverrideDepth.Value)
        {
            ParentCamera.depth = ModConfiguration.Instance.VrCameraDepth.Value;
        }
        
        var cameraTrackingMode = ModConfiguration.Instance.CameraTracking.Value;
        _parentCameraPoseDriver.enabled = cameraTrackingMode == ModConfiguration.CameraTrackingMode.Absolute;
        _childCameraPoseDriver.gameObject.SetActive(cameraTrackingMode != ModConfiguration.CameraTrackingMode.Absolute);

        if (cameraTrackingMode == ModConfiguration.CameraTrackingMode.Child)
        {
            // TODO: culling mask stuff is useful, but was breaking in Smushi.
            // if (_originalCullingMask == -2)
            // {
            //     _originalCullingMask = _parentCamera.cullingMask;
            // }
            // Kind of hacky way to reduce the performance penalty of having two cameras enabled.
            // This way I don't have to mess with the culling mask of the original camera.
            // Actually disabling the camera could cause issues with game scripts that read that value.
            // _parentCamera.cullingMask = 0;
            
            
            // TODO: also disable parent camera's rendering, somehow without affecting the game.
            // Disabling the camera itself is not a good idea, but changing the culling mask could work.
            // I've noticed that changing the target display also seems to work without having to mess with the mask.
            // _childCamera.cullingMask = _originalCullingMask;
            _childCamera.cullingMask = ParentCamera.cullingMask;
            _childCamera.clearFlags = ParentCamera.clearFlags;
            _childCamera.depth = ParentCamera.depth;
            UpdateChildPostProcessing();
        }
        else
        {
            // _parentCamera.cullingMask = _originalCullingMask;
            // _originalCullingMask = -2;
            _childCamera.cullingMask = 0;
            _childCamera.clearFlags = CameraClearFlags.Nothing;
            _childCamera.depth = -100;
        }

        if (HighestDepthVrCamera == null || ParentCamera.depth > HighestDepthVrCamera.CameraInUse.depth)
        {
            HighestDepthVrCamera = this;
        }
    }

    private void UpdateChildPostProcessing()
    {
        if (_parentPostProcessLayer == null) return;

        if (_childPostProcessLayer == null)
        {
            _childPostProcessLayer = _childCamera.gameObject.AddComponent<PostProcessLayer>();
            // this has all the shaders. its private and null when you add the component from code
            var resources = AccessTools.Field(typeof(PostProcessLayer), "m_Resources").GetValue(_parentPostProcessLayer);
            _childPostProcessLayer.Init((PostProcessResources)resources);

            _childPostProcessLayer.volumeTrigger = _parentPostProcessLayer.volumeTrigger;
            _childPostProcessLayer.volumeLayer = _parentPostProcessLayer.volumeLayer;
            _childPostProcessLayer.stopNaNPropagation = _parentPostProcessLayer.stopNaNPropagation;
            _childPostProcessLayer.finalBlitToCameraTarget = _parentPostProcessLayer.finalBlitToCameraTarget;
            _childPostProcessLayer.breakBeforeColorGrading = _parentPostProcessLayer.breakBeforeColorGrading;
            // these are just settings so its fine to share them.
            // dont share temporalAntialiasing, it stores previous frames. the game uses the default settings for it anyway
            _childPostProcessLayer.subpixelMorphologicalAntialiasing = _parentPostProcessLayer.subpixelMorphologicalAntialiasing;
            _childPostProcessLayer.fastApproximateAntialiasing = _parentPostProcessLayer.fastApproximateAntialiasing;
            _childPostProcessLayer.fog = _parentPostProcessLayer.fog;
        }

        // game can change these whenever
        _childPostProcessLayer.enabled = _parentPostProcessLayer.enabled;
        _childPostProcessLayer.antialiasingMode = _parentPostProcessLayer.antialiasingMode;
    }

    private void UpdateRelativeMatrix()
    {
        if (ModConfiguration.Instance.CameraTracking.Value != ModConfiguration.CameraTrackingMode.RelativeMatrix) return;
        
        var eye = ParentCamera.stereoActiveEye == Camera.MonoOrStereoscopicEye.Left ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right;
       
        // A bit confused by this.
        // worldToCameraMatrix by itself almost works perfectly, but it breaks culling.
        // I expected SetStereoViewMatrix by itself to be enough, but it was even more broken (although culling did work).
        // So I'm just doing both I guess.
        ParentCamera.worldToCameraMatrix = _childCamera.GetStereoViewMatrix(eye);

        if (ModConfiguration.Instance.RelativeCameraSetStereoView.Value)
        {
            // Some times setting worldToCameraMatrix is enough, some times not. I'm not sure why, need to learn more.
            // Some times it's actually better not to call SetStereoViewMatrix, since it messes up the shadows. Like in Aragami.
            ParentCamera.SetStereoViewMatrix(eye, ParentCamera.worldToCameraMatrix);
        }
        
        // TODO: reset camera matrices and everything else on disabling VR
    }

    // TODO: add option for rendering original camera forward line.
    // private void SetUpForwardLine()
    // {
    //     _forwardLine = new GameObject("VrCameraForwardLine").AddComponent<LineRenderer>();
    //     _forwardLine.transform.SetParent(transform, false);
    //     _forwardLine.useWorldSpace = false;
    //     _forwardLine.SetPositions(new []{ Vector3.forward * 2f, Vector3.forward * 10f });
    //     _forwardLine.startWidth = 0.1f;
    //     _forwardLine.endWidth = 0f;
    // }
}
