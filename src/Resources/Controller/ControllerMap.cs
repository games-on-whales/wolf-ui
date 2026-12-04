using Godot;
using Godot.Collections;

namespace WolfUI;

[GlobalClass]
[Tool]
public partial class ControllerMap : Resource
{
    public enum ControllerType { Switch, XBox, PS, None };
    public enum ControllerButton { Accept, Cancel, Up, Down, Left, Right, Back };
    private static readonly ILogger<ControllerMap> Logger = WolfUI.Main.GetLogger<ControllerMap>();
    [Export]
    Dictionary<ControllerType, Texture2D> Accept;
    [Export]
    Dictionary<ControllerType, Texture2D> Cancel;
    [Export]
    Dictionary<ControllerType, Texture2D> Up;
    [Export]
    Dictionary<ControllerType, Texture2D> Down;
    [Export]
    Dictionary<ControllerType, Texture2D> Left;
    [Export]
    Dictionary<ControllerType, Texture2D> Right;
    [Export]
    Dictionary<ControllerType, Texture2D> Back;
    private ControllerType _controller = ControllerType.None;
    private ControllerType UsedController
    {
        get => _controller;
        set
        {
            if (value != _controller)
                EmitSignalUsedControllerChanged(value);
            _controller = value;
        }
    }
    public ControllerType Controller => UsedController;

#nullable disable // Export Variables are Godots Job
    public ControllerMap()
    {
        Input.JoyConnectionChanged += JoyConnectionChanged;
    }
#nullable enable

    private void JoyConnectionChanged(long deviceId, bool connected)
    {
        // A pad leaving changes nothing: the glyphs follow the input used last. When an app starts,
        // Wolf moves every pad to the app's lobby while the UI is still on screen.
        if (!connected || ControllerTypeOf((int)deviceId) is not { } type || type == UsedController)
            return;

        UsedController = type;
        Logger.LogInformation("{0} detected", Input.GetJoyName((int)deviceId));
        EmitSignalIconSetChanged();
    }

    // Picks the glyph set by the pad's USB vendor rather than its name: Godot's own Linux driver
    // reports the kernel's device name, SDL (Godot 4.5+) its own ("DualSense Wireless Controller"),
    // while the vendor stays the same.
    // Null when Godot has no information on the device, as once the pad has been removed.
    private static ControllerType? ControllerTypeOf(int deviceId)
    {
        // Godot 4.4 stores the ids as integers and Godot 4.5+ as strings, so read them as text.
        var info = Input.GetJoyInfo(deviceId);
        if (!info.TryGetValue("vendor_id", out var vendor) || !int.TryParse(vendor.ToString(), out var vendorId))
            return null;

        return vendorId switch
        {
            0x054C => ControllerType.PS, // Sony
            0x057E => ControllerType.Switch, // Nintendo
            _ => ControllerType.XBox,
        };
    }

    public Texture2D GetIcon(ControllerButton button)
    {
        return button switch
        {
            ControllerButton.Accept => Accept[UsedController],
            ControllerButton.Cancel => Cancel[UsedController],
            ControllerButton.Up => Up[UsedController],
            ControllerButton.Down => Down[UsedController],
            ControllerButton.Left => Left[UsedController],
            ControllerButton.Right => Right[UsedController],
            ControllerButton.Back => Back[UsedController],
            // Should never be callable but VSCode won't be fine without it
            _ => new Texture2D(),
        };
    }

    public void SetController(InputEvent @event)
    {
        var oldController = UsedController;
        switch (@event)
        {
            case InputEventMouseMotion or InputEventMouseButton or InputEventKey:
            {
                UsedController = ControllerType.None;
                break;
            }
            case InputEventJoypadButton or InputEventJoypadMotion:
            {
                var connectedController = Input.GetConnectedJoypads();
                JoyConnectionChanged(connectedController[@event.Device], true);
                return;
            }
        }

        if (UsedController != oldController)
            EmitSignalIconSetChanged();
    }

    [Signal]
    public delegate void IconSetChangedEventHandler();
    [Signal]
    public delegate void UsedControllerChangedEventHandler(ControllerType controller);
}
