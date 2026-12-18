using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using NullSave;
using Rewired;
using Rewired.Integration.UnityUI;
using Valve.VR;

namespace Uuvr;

[HarmonyPatch]
public class UuvrInput : UuvrBehaviour
{
    private enum XboxButton
    {
        DpadUp = 0x0001,
        DpadDown = 0x0002,
        DpadLeft = 0x0004,
        DpadRight = 0x0008,
        Start = 0x0010,
        Back = 0x0020,
        LeftThumb = 0x0040,
        RightThumb = 0x0080,
        LeftShoulder = 0x0100,
        RightShoulder = 0x0200,
        A = 0x1000,
        B = 0x2000,
        X = 0x4000,
        Y = 0x8000,
    }

    private void Awake()
    {
        // SteamVR.Initialize();
    }

    private static bool _initialized = false;

    private void Start()
    {
        // uuvr gets destroyed and recreated for some reason. we only wanna init steamvr once tho
        if (_initialized) return;
        _initialized = true;

        // openvr initializes after Awake. need to init steamvr after that
        SteamVR.Initialize();
    }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetButtonState")]
    private static extern void XInputSetButtonState(ushort wButton, bool bPressed);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetTriggerState")]
    private static extern void XInputSetTriggerState(bool bLeft, byte bValue);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetThumbState")]
    private static extern void XInputSetThumbState(bool bLeft, short sX, short sY);

    private static void SetButtonState(XboxButton button, bool pressed)
    {
        XInputSetButtonState((ushort)button, pressed);
    }

    /*
    private void Update()
    {
        var actions = SteamVR_Actions.Xbox;
        // SetButtonState(XboxButton.DpadUp ,actions.DpadUp.state);
        // SetButtonState(XboxButton.DpadDown ,actions.DpadDown.state);
        // SetButtonState(XboxButton.DpadLeft ,actions.DpadLeft.state);
        // SetButtonState(XboxButton.DpadRight ,actions.DpadRight.state);
        SetButtonState(XboxButton.Start, actions.Start.state);
        SetButtonState(XboxButton.Back, actions.Select.state);
        SetButtonState(XboxButton.LeftThumb, actions.StickLeftClick.state);
        SetButtonState(XboxButton.RightThumb, actions.StickRightClick.state);
        SetButtonState(XboxButton.LeftShoulder, actions.LB.state);
        SetButtonState(XboxButton.RightShoulder, actions.RB.state);
        SetButtonState(XboxButton.A, actions.A.state);
        SetButtonState(XboxButton.B, actions.B.state);
        SetButtonState(XboxButton.X, actions.X.state);
        SetButtonState(XboxButton.Y, actions.Y.state);

        XInputSetTriggerState(true, (byte) (actions.LT.axis * 255));
        XInputSetTriggerState(false, (byte) (actions.RT.axis * 255));

        XInputSetThumbState(true, (short) (actions.StickLeft.axis.x * short.MaxValue), (short) (actions.StickLeft.axis.y * short.MaxValue));
        XInputSetThumbState(false, (short) (actions.StickRight.axis.x * short.MaxValue), (short) (actions.StickRight.axis.y * short.MaxValue));
    }
*/

    public static SteamVR_Input_ActionSet_game Actions => SteamVR_Actions.game;


    #region patches

    // terrible but works well and is rebindable

    private const int UIHorizontal = 20;
    private const int UIVertical = 21;
    private const int UISubmit = 22;
    private const int UICancel = 23;

    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.GetButton))]
    private static void Input_GetButton(string buttonName, ref bool __result)
    {
        __result |= buttonName switch
        {
            "Jump" => Actions.Jump.state,
            "SlowDown" => Actions.SlowDown.state,
            "Interact" => Actions.Interact.state,
            // "Zoom" => Actions.Y.state,
            "Dash" => Actions.Dash.state,
            "TryAgain" => Actions.TryAgain.state,
            "Crouch" => VrPlayer.Instance.crouch,
            "Hints" => Actions.Hints.state,
            // "PictureMode" => Actions.DUp.state,
            // "VideoMode" => Actions.DLeft.state,

            "Cling" => Actions.Cling.state,
            "Grapple" => Actions.Grapple.state,
            "Scan" => Actions.Scan.state,
            "Flare" => Actions.Flare.state,

            "DropCheckpoint" => Actions.DropCheckpoint.state,
            "UseBattery" => Actions.UseBattery.state,

            "Submit" => Actions.Submit.state,
            "Cancel" => Actions.Cancel.state,
            "UIScanClose" => Actions.UIScanClose.state,
            "ScrollTerminalUp" => Actions.ScrollTerminalUp.state,
            "ScrollTerminalDown" => Actions.ScrollTerminalDown.state,

            "UISubmit" => Actions.UISubmit.state,
            "UICancel" => Actions.UICancel.state,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.GetButtonDown))]
    private static void Input_GetButtonDown(string buttonName, ref bool __result)
    {
        __result |= buttonName switch
        {
            "Jump" => Actions.Jump.stateDown,
            "SlowDown" => Actions.SlowDown.stateDown,
            "Interact" => Actions.Interact.stateDown,
            // "Zoom" => Actions.Y.stateDown,
            "Dash" => Actions.Dash.stateDown,
            "TryAgain" => Actions.TryAgain.stateDown,
            "Crouch" => Actions.Crouch.stateDown,
            "Hints" => Actions.Hints.stateDown,
            // "PictureMode" => Actions.DUp.stateDown,
            // "VideoMode" => Actions.DLeft.stateDown,

            "Cling" => Actions.Cling.stateDown,
            "Grapple" => Actions.Grapple.stateDown,
            "Scan" => Actions.Scan.stateDown,
            "Flare" => Actions.Flare.stateDown,

            "DropCheckpoint" => Actions.DropCheckpoint.stateDown,
            "UseBattery" => Actions.UseBattery.stateDown,

            "Submit" => Actions.Submit.stateDown,
            "Cancel" => Actions.Cancel.stateDown,
            "UIScanClose" => Actions.UIScanClose.stateDown,
            "ScrollTerminalUp" => Actions.ScrollTerminalUp.stateDown,
            "ScrollTerminalDown" => Actions.ScrollTerminalDown.stateDown,

            "UISubmit" => Actions.UISubmit.stateDown,
            "UICancel" => Actions.UICancel.stateDown,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.GetButtonUp), typeof(string))]
    private static void Input_GetButtonUp(string buttonName, ref bool __result)
    {
        __result |= buttonName switch
        {
            "Jump" => Actions.Jump.stateUp,
            "SlowDown" => Actions.SlowDown.stateUp,
            "Interact" => Actions.Interact.stateUp,
            // "Zoom" => Actions.Y.stateUp,
            "Dash" => Actions.Dash.stateUp,
            "TryAgain" => Actions.TryAgain.stateUp,
            "Crouch" => Actions.Crouch.stateUp,
            "Hints" => Actions.Hints.stateUp,
            // "PictureMode" => Actions.DUp.stateUp,
            // "VideoMode" => Actions.DLeft.stateUp,

            "Cling" => Actions.Cling.stateUp,
            "Grapple" => Actions.Grapple.stateUp,
            "Scan" => Actions.Scan.stateUp,
            "Flare" => Actions.Flare.stateUp,

            "DropCheckpoint" => Actions.DropCheckpoint.stateUp,
            "UseBattery" => Actions.UseBattery.stateUp,

            "Submit" => Actions.Submit.stateUp,
            "Cancel" => Actions.Cancel.stateUp,
            "UIScanClose" => Actions.UIScanClose.stateUp,
            "ScrollTerminalUp" => Actions.ScrollTerminalUp.stateUp,
            "ScrollTerminalDown" => Actions.ScrollTerminalDown.stateUp,

            "UISubmit" => Actions.UISubmit.stateUp,
            "UICancel" => Actions.UICancel.stateUp,
            _ => false,
        };
    }

    /// <summary>
    /// rewired has no last active controller until you touch a mouse, keyboard or gamepad, and it can't see vr controllers.
    /// MouseLook and WallMouseLook don't check for null, so they'd throw every frame and you couldn't turn. say mouse instead
    /// </summary>
    [HarmonyPatch]
    private static class ControllerHelper_GetLastActiveControlleri
    {
        // there's also a generic version with no parameters, so the normal attribute can't tell them apart
        private static MethodBase TargetMethod() => typeof(Player.ControllerHelper).GetMethods()
            .Single(x => x.Name == nameof(Player.ControllerHelper.GetLastActiveController) && !x.IsGenericMethod && x.GetParameters().Length == 0);

        private static void Postfix(Player.ControllerHelper __instance, ref Controller __result)
        {
            __result ??= __instance.Mouse;
        }
    }

    // makes the game's default sensitivity (5) feel like 2, which is good for vr. the slider still works on top of this
    private const float StickSensitivity = 2f / 5f;

    /// <summary>
    /// the game treats look input as mouse movement since last frame, but held stick gives the same value every frame.
    /// so scale by frame time so turning is the same speed at any fps 
    /// </summary>
    private static float GetLookScale()
    {
        // unscaled so slowmo doesnt slow down turning. capped so a lag spike doesnt spin you around
        var deltaTime = UnityEngine.Mathf.Min(UnityEngine.Time.unscaledDeltaTime, UnityEngine.Time.maximumDeltaTime);
        // 90 is my headset rate so dt * 90 should be one. again, this makes it feel like 5 is 2
        var scale = deltaTime * 90 * StickSensitivity; 

        // MouseLook and WallMouseLook multiply by 4 if the last thing used was a gamepad. undo that
        var lastController = Settings.player?.controllers.GetLastActiveController();
        if (lastController != null && lastController is not (Mouse or Keyboard)) scale /= 4;

        return scale;
    }

    /// <summary>
    /// used by AnimateOnTrigger for the splash screen
    /// </summary>
    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.anyKeyDown), MethodType.Getter)]
    private static void Input_anyKeyDown(ref bool __result)
    {
        if (__result || !SteamVR_Input.initialized) return;
        foreach (var action in SteamVR_Input.actionsBoolean)
        {
            if (action.stateDown)
            {
                __result = true;
                return;
            }
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.GetAxis))]
    private static void Input_GetAxis(string axisName, ref float __result)
    {
        if (__result != 0) return;
        __result = axisName switch
        {
            "Mouse X" => Actions.MouseX_MouseY.axis.x * GetLookScale(),
            "Mouse Y" => Actions.MouseX_MouseY.axis.y * GetLookScale(),
            "Horizontal" => Actions.Horizontal_Vertical.axis.x,
            "Vertical" => Actions.Horizontal_Vertical.axis.y,

            "UIHorizontal" => Actions.UIHorizontal_UIVertical.axis.x,
            "UIVertical" => Actions.UIHorizontal_UIVertical.axis.y,
            _ => 0f,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Input), nameof(Input.GetAxisRaw))]
    private static void Input_GetAxisRaw(string axisName, ref float __result)
    {
        if (__result != 0) return;
        __result = axisName switch
        {
            "Mouse X" => Actions.MouseX_MouseY.axis.x,
            "Mouse Y" => Actions.MouseX_MouseY.axis.y,
            "Horizontal" => Actions.Horizontal_Vertical.axis.x,
            "Vertical" => Actions.Horizontal_Vertical.axis.y,

            "UIHorizontal" => Actions.UIHorizontal_UIVertical.axis.x,
            "UIVertical" => Actions.UIHorizontal_UIVertical.axis.y,
            _ => 0f,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RewiredStandaloneInputModule), nameof(RewiredStandaloneInputModule.GetButton))]
    private static void RewiredStandaloneInputModule_GetButton(int actionId, ref bool __result)
    {
        __result |= actionId switch
        {
            UIHorizontal => Actions.UIHorizontal_UIVertical.axis.x > .5f,
            UIVertical => Actions.UIHorizontal_UIVertical.axis.y > .5f,
            _ => false,
        };
        __result |= actionId switch
        {
            UISubmit => Actions.UISubmit.state,
            UICancel => Actions.UICancel.state,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RewiredStandaloneInputModule), nameof(RewiredStandaloneInputModule.GetButtonDown))]
    private static void RewiredStandaloneInputModule_GetButtonDown(int actionId, ref bool __result)
    {
        __result |= actionId switch
        {
            UIHorizontal => Actions.UIHorizontal_UIVertical.axis.x > .5f && Actions.UIHorizontal_UIVertical.lastAxis.x <= .5f,
            UIVertical => Actions.UIHorizontal_UIVertical.axis.y > .5f && Actions.UIHorizontal_UIVertical.lastAxis.y <= .5f,
            _ => false,
        };
        __result |= actionId switch
        {
            UISubmit => Actions.UISubmit.stateDown,
            UICancel => Actions.UICancel.stateDown,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RewiredStandaloneInputModule), nameof(RewiredStandaloneInputModule.GetNegativeButton))]
    private static void RewiredStandaloneInputModule_GetNegativeButton(int actionId, ref bool __result)
    {
        __result |= actionId switch
        {
            UIHorizontal => Actions.UIHorizontal_UIVertical.axis.x < -.5f,
            UIVertical => Actions.UIHorizontal_UIVertical.axis.y < -.5f,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RewiredStandaloneInputModule), nameof(RewiredStandaloneInputModule.GetNegativeButtonDown))]
    private static void RewiredStandaloneInputModule_GetNegativeButtonDown(int actionId, ref bool __result)
    {
        __result |= actionId switch
        {
            UIHorizontal => Actions.UIHorizontal_UIVertical.axis.x < -.5f && Actions.UIHorizontal_UIVertical.lastAxis.x >= -.5f,
            UIVertical => Actions.UIHorizontal_UIVertical.axis.y < -.5f && Actions.UIHorizontal_UIVertical.lastAxis.y >= -.5f,
            _ => false,
        };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(RewiredStandaloneInputModule), nameof(RewiredStandaloneInputModule.GetAxis))]
    private static void RewiredStandaloneInputModule_GetAxis(int actionId, ref float __result)
    {
        if (__result != 0) return;
        __result = actionId switch
        {
            UIHorizontal => Actions.UIHorizontal_UIVertical.axis.x,
            UIVertical => Actions.UIHorizontal_UIVertical.axis.y,
            _ => 0f,
        };
    }
    
    // this is even more jank lol
    #region prompts

    /// <summary>
    /// rewired action to icon name in the xbox ControllerMap.
    /// matches the default touch bindings. used when steamvr cant get us actual binding
    /// actions that arent here keep their normal icon
    /// </summary>
    private static readonly Dictionary<string, string> ActionIcons = new()
    {
        ["Jump"] = "A",
        ["Submit"] = "A",
        ["UISubmit"] = "A",
        ["SlowDown"] = "B",
        ["UICancel"] = "B",
        ["Cancel"] = "B", // actually double press
        ["Interact"] = "X",
        ["Scan"] = "X",
        ["UIScanClose"] = "X",
        ["Hints"] = "Y",
        ["TryAgain"] = "Start", // looks like the touch menu button

        ["Grapple"] = "Left Trigger",
        ["Cling"] = "Right Trigger",
        // no grip icons, so use bumpers
        ["Dash"] = "Left Shoulder",
        ["Flare"] = "Right Shoulder",
        ["UseBattery"] = "Left Stick Button",
        ["DropCheckpoint"] = "Right Stick Button",

        ["Horizontal"] = "Left Stick X",
        ["HorizontalNonAssignable"] = "Left Stick X",
        ["UIHorizontal"] = "Left Stick X",
        ["Vertical"] = "Left Stick Y",
        ["VerticalNonAssignable"] = "Left Stick Y",
        ["UIVertical"] = "Left Stick Y",
        ["Mouse X"] = "Right Stick X",
        ["Mouse Y"] = "Right Stick Y",
        // Y- icon is the up arrow and Y+ is the down arrow
        ["ScrollTerminalUp"] = "Left Stick Y-",
        ["ScrollTerminalDown"] = "Left Stick Y+",
    };

    /// <summary>
    /// makes icons change to match steamvr
    ///
    /// TODO: unbound stuff return blank icon
    /// </summary>
    [HarmonyPrefix, HarmonyPatch(typeof(ReIconed), nameof(ReIconed.GetActionHardwareInput),
         typeof(Player), typeof(int), typeof(ReIconedModifiers), typeof(ReIconedUpdateType), typeof(bool))]
    private static bool ReIconed_GetActionHardwareInput(int actionId, ReIconedModifiers modifiers, ref InputMap __result)
    {
        var action = ReInput.mapping.GetAction(actionId);
        if (action == null || !ActionIcons.TryGetValue(action.name, out var icon)) return false; // uses a "not found sprite". jank but better than showing a button probably

        // got run this repeatedly in case bindings change
        RefreshBoundIcons();
        if (BoundIcons.TryGetValue(action.name, out var boundIcon)) icon = boundIcon;

        if (ReIconed.Instance == null) return false;
        var xboxMap = ReIconed.Instance.controllerMaps.Find(x => x.name == "XBOX");
        if (xboxMap == null) return false;

        // only plain stick axes have directional versions
        var isX = icon.EndsWith("Stick X");
        var isY = icon.EndsWith("Stick Y");
        if (isX || isY)
        {
            icon += modifiers switch
            {
                ReIconedModifiers.Positive => isY ? "-" : "+", // y is backwards, see above
                ReIconedModifiers.Negative => isY ? "+" : "-",
                ReIconedModifiers.Dual => "/",
                ReIconedModifiers.All => "*",
                _ => "",
            };
        }

        var inputMap = ReIconed.Instance.GetActionInput(xboxMap, icon, false);
        if (inputMap == null) return false; 

        __result = inputMap;
        return false;
    }
    
    
    private static readonly Dictionary<string, string> BoundIcons = new();

    private static readonly InputBindingInfo_t[] BindingBuffer = new InputBindingInfo_t[16];
    private static float _nextIconRefresh;

    private static SteamVR_Action? GetSteamVrAction(string rewiredAction) => rewiredAction switch
    {
        "Horizontal" or "HorizontalNonAssignable" or "Vertical" or "VerticalNonAssignable" => Actions.Horizontal_Vertical,
        "UIHorizontal" or "UIVertical" => Actions.UIHorizontal_UIVertical,
        "Mouse X" or "Mouse Y" => Actions.MouseX_MouseY,

        "Jump" => Actions.Jump,
        "SlowDown" => Actions.SlowDown,
        "Interact" => Actions.Interact,
        "Dash" => Actions.Dash,
        "TryAgain" => Actions.TryAgain,
        "Hints" => Actions.Hints,
        "Cling" => Actions.Cling,
        "Grapple" => Actions.Grapple,
        "Scan" => Actions.Scan,
        "Flare" => Actions.Flare,
        "DropCheckpoint" => Actions.DropCheckpoint,
        "UseBattery" => Actions.UseBattery,
        "Submit" => Actions.Submit,
        "Cancel" => Actions.Cancel,
        "UIScanClose" => Actions.UIScanClose,
        "ScrollTerminalUp" => Actions.ScrollTerminalUp,
        "ScrollTerminalDown" => Actions.ScrollTerminalDown,
        "UISubmit" => Actions.UISubmit,
        "UICancel" => Actions.UICancel,
        _ => null,
    };

    /// <summary>
    /// gets steamvr bindings
    /// </summary>
    private static void RefreshBoundIcons()
    {
        if (!SteamVR_Input.initialized || OpenVR.Input == null) return;
        // this is very dumb but prompts call this every frame so just put a timer lol
        if (UnityEngine.Time.unscaledTime < _nextIconRefresh) return;
        _nextIconRefresh = UnityEngine.Time.unscaledTime + 1;

        var bindingSize = (uint)Marshal.SizeOf(typeof(InputBindingInfo_t));
        BoundIcons.Clear();
        foreach (var pair in ActionIcons)
        {
            var action = GetSteamVrAction(pair.Key);
            if (action is null) continue;

            uint count = 0;
            var error = OpenVR.Input.GetActionBindingInfo(action.handle, ref BindingBuffer[0], bindingSize, (uint)BindingBuffer.Length, ref count);
            if (error != EVRInputError.None) count = 0;

            string? icon = null;
            for (var i = 0; i < count && i < BindingBuffer.Length; i++)
            {
                var device = CleanString(BindingBuffer[i].rchDevicePathName);
                var input = CleanString(BindingBuffer[i].rchInputPathName);
                var slot = CleanString(BindingBuffer[i].rchSlotName);

                // just return first one we find
                icon = GetIconForBinding(device, input, slot, pair.Value);
                if (icon != null) break;
            }
            if (icon != null) BoundIcons[pair.Key] = icon;
        }
    }

    // these are fixed size c strings, so there could be junk after the terminator
    private static string CleanString(string s) => s.Split('\0')[0];

    /// <summary>
    /// from steamvr binding, get icon name. using the bindings_oculus_touch paths for reference
    /// </summary>
    private static string? GetIconForBinding(string device, string input, string slot, string defaultIcon)
    {
        string side;
        if (device.Contains("left")) side = "Left";
        else if (device.Contains("right")) side = "Right";
        else return null;

        switch (input.Substring(input.LastIndexOf('/') + 1))
        {
            case "a": return "A";
            case "b": return "B";
            case "x": return "X";
            case "y": return "Y";
            case "application_menu":
            case "menu":
            case "system":
                return "Start"; // looks like the touch menu button
            case "trigger": return $"{side} Trigger";
            case "grip": return $"{side} Shoulder"; // no grip icons, so use bumpers

            case "joystick":
            case "thumbstick":
            case "trackpad":
                // axis actions need the whole stick. the steamvr action has both axes, so get which one from the default
                if (defaultIcon.EndsWith("Stick X")) return $"{side} Stick X";
                if (defaultIcon.EndsWith("Stick Y")) return $"{side} Stick Y";
                // otherwise we get modifier
                return slot switch
                {
                    "north" => $"{side} Stick Y-", // y is backwards, see above
                    "south" => $"{side} Stick Y+",
                    "east" => $"{side} Stick X+",
                    "west" => $"{side} Stick X-",
                    _ => $"{side} Stick Button",
                };

            default: return null;
        }
    }
    
    #endregion

    #endregion
}